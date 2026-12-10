using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;
using NavajaSuiza.Core.Services;

namespace NavajaSuiza.Core.ViewModels;

public partial class MicTunerViewModel : BaseViewModel
{
    private const int SampleRate = 44100;
    private const int WindowSize = 8192;
    private const int HopSize = 2048;
    private const double SilenceRms = 0.01;
    private const double MinClarity = 0.5;

    private readonly IPitchDetector _pitchDetector;
    private readonly IAudioCaptureService _audioCapture;
    private readonly ILogger<MicTunerViewModel> _logger;
    private readonly float[] _ring = new float[WindowSize];
    private readonly float[] _window = new float[WindowSize];
    private readonly PitchSmoother _smoother = new();
    private readonly object _sync = new();

    private SynchronizationContext? _uiContext;
    private int _writeIndex;
    private int _samplesSinceAnalysis;

    [ObservableProperty]
    public partial string Note { get; set; } = "--";

    [ObservableProperty]
    public partial int Cents { get; set; }

    [ObservableProperty]
    public partial double Frequency { get; set; }

    [ObservableProperty]
    public partial bool IsListening { get; set; }

    [ObservableProperty]
    public partial TuningState State { get; set; }

    public MicTunerViewModel(
        IPitchDetector pitchDetector,
        IAudioCaptureService audioCapture,
        ILogger<MicTunerViewModel> logger)
    {
        _pitchDetector = pitchDetector;
        _audioCapture = audioCapture;
        _logger = logger;
    }

    [RelayCommand]
    private async Task StartListeningAsync()
    {
        if (IsListening)
            return;

        _uiContext = SynchronizationContext.Current;
        _smoother.Reset();

        lock (_sync)
        {
            Array.Clear(_ring, 0, _ring.Length);
            _writeIndex = 0;
            _samplesSinceAnalysis = 0;
        }

        var started = await _audioCapture.StartAsync(SampleRate, OnBuffer);
        IsListening = started;

        if (started)
            return;

        _logger.LogWarning("No se pudo iniciar la captura de micrófono");
        Publish("--", 0, 0);
    }

    [RelayCommand]
    private async Task StopListeningAsync()
    {
        await _audioCapture.StopAsync();
        IsListening = false;
        _smoother.Reset();
        Publish("--", 0, 0);
    }

    public override void Cleanup()
    {
        _ = _audioCapture.StopAsync();
        IsListening = false;
        base.Cleanup();
    }

    private void OnBuffer(short[] buffer, int count)
    {
        lock (_sync)
        {
            for (var i = 0; i < count; i++)
            {
                _ring[_writeIndex] = buffer[i] / 32768f;
                _writeIndex = (_writeIndex + 1) % WindowSize;

                if (++_samplesSinceAnalysis < HopSize)
                    continue;

                _samplesSinceAnalysis = 0;
                Analyze();
            }
        }
    }

    private void Analyze()
    {
        var start = _writeIndex;
        double energy = 0;

        for (var i = 0; i < WindowSize; i++)
        {
            var value = _ring[(start + i) % WindowSize];
            _window[i] = value;
            energy += value * value;
        }

        var rms = Math.Sqrt(energy / WindowSize);
        if (rms < SilenceRms)
        {
            Publish("--", 0, 0);
            return;
        }

        var result = _pitchDetector.Detect(_window, SampleRate);
        if (!result.HasPitch || result.Clarity < MinClarity)
        {
            Publish("--", 0, 0);
            return;
        }

        var smoothed = _smoother.Add(result.FrequencyHz);
        var note = NoteMapper.Map(smoothed);
        Publish(note.Display, note.Cents, smoothed);
    }

    private void Publish(string note, double cents, double frequency)
    {
        void Apply()
        {
            Note = note;
            Cents = (int)Math.Round(cents);
            Frequency = frequency;
            State = frequency <= 0
                ? TuningState.Silent
                : Math.Abs(cents) <= 5 ? TuningState.InTune
                : Math.Abs(cents) <= 15 ? TuningState.Close
                : TuningState.Off;
        }

        var context = _uiContext;
        if (context is null || SynchronizationContext.Current == context)
            Apply();
        else
            context.Post(_ => Apply(), null);
    }
}
