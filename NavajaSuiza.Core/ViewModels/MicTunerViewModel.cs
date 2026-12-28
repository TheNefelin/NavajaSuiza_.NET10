using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;
using NavajaSuiza.Core.Services;

namespace NavajaSuiza.Core.ViewModels;

public partial class MicTunerViewModel : BaseViewModel
{
    private const int SampleRate = 44100;        // frecuencia de captura del micrófono (Hz)
    private const int WindowSize = 8192;         // muestras por ventana de análisis (~186 ms a 44.1 kHz)
    private const int HopSize = 2048;            // muestras entre análisis (~46 ms)
    public const string SensitivityPreferenceKey = "mic_tuner_sensitivity_db";
    public const double MinSensitivityDb = -60;
    public const double MaxSensitivityDb = -20;
    private const double DefaultSensitivityDb = -40;   // dBFS; RMS equivalente ≈ 0.01
    private const double MinClarity = 0.5;       // claridad mínima de YIN para aceptar la lectura (0..1)
    private const int CentsDeadZone = 3;         // desviación menor a esto se muestra centrada (0 cents)
    private const int HoldMilliseconds = 100;    // retención de la última lectura para evitar parpadeo

    private readonly IPitchDetector _pitchDetector;
    private readonly IAudioCaptureService _audioCapture;
    private readonly ILogger<MicTunerViewModel> _logger;
    private readonly IPreferencesService _preferences;
    private double _silenceRms;   // umbral de silencio derivado de SensitivityDb
    private readonly float[] _ring = new float[WindowSize];
    private readonly float[] _window = new float[WindowSize];
    private readonly PitchSmoother _smoother = new(3);
    private readonly object _sync = new();

    private SynchronizationContext? _uiContext;
    private int _writeIndex;
    private int _samplesSinceAnalysis;
    private int _lastRawMidi = int.MinValue;
    private long _lastDetectionMs;
    private bool _hasReading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SensitivityText))]
    public partial double SensitivityDb { get; set; }

    public string SensitivityText => $"{SensitivityDb:0} dBFS";

    partial void OnSensitivityDbChanged(double value)
    {
        _silenceRms = Math.Pow(10, value / 20);
        _preferences.SetDouble(SensitivityPreferenceKey, value);
    }

    [RelayCommand]
    private void DecreaseSensitivity() =>
        SensitivityDb = Math.Clamp(SensitivityDb - 1, MinSensitivityDb, MaxSensitivityDb);

    [RelayCommand]
    private void IncreaseSensitivity() =>
        SensitivityDb = Math.Clamp(SensitivityDb + 1, MinSensitivityDb, MaxSensitivityDb);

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

    public event EventHandler? CaptureFailed;

    public MicTunerViewModel(
        IPitchDetector pitchDetector,
        IAudioCaptureService audioCapture,
        IPreferencesService preferences,
        ILogger<MicTunerViewModel> logger)
    {
        _pitchDetector = pitchDetector;
        _audioCapture = audioCapture;
        _logger = logger;
        _preferences = preferences;
        _audioCapture.CaptureFailed += OnCaptureFailed;

        SensitivityDb = _preferences.GetDouble(SensitivityPreferenceKey, DefaultSensitivityDb);
    }

    public async Task StartListeningAsync()
    {
        if (IsListening)
            return;

        await _audioCapture.StopAsync();   // asegura que no quede una captura anterior

        _uiContext = SynchronizationContext.Current;
        _smoother.Reset();
        _lastRawMidi = int.MinValue;
        _hasReading = false;

        lock (_sync)
        {
            Array.Clear(_ring, 0, _ring.Length);
            _writeIndex = 0;
            _samplesSinceAnalysis = 0;
        }

        var started = await _audioCapture.StartAsync(SampleRate, OnBuffer);
        IsListening = started && _audioCapture.IsCapturing;

        if (IsListening)
            return;

        _logger.LogWarning("No se pudo iniciar la captura de micrófono");
        Publish("--", 0, 0);
    }

    public override void Cleanup()
    {
        _audioCapture.CaptureFailed -= OnCaptureFailed;
        _ = StopCaptureAsync();
        IsListening = false;
        base.Cleanup();
    }

    private async Task StopCaptureAsync()
    {
        try
        {
            await _audioCapture.StopAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo detener la captura del afinador.");
        }
    }

    private void OnCaptureFailed(object? sender, EventArgs e)
    {
        void HandleFailure()
        {
            IsListening = false;
            Publish("--", 0, 0);
            CaptureFailed?.Invoke(this, EventArgs.Empty);
        }

        var context = _uiContext;
        if (context is null || SynchronizationContext.Current == context)
            HandleFailure();
        else
            context.Post(_ => HandleFailure(), null);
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
        if (rms < _silenceRms)
        {
            HoldOrClear();
            return;
        }

        var result = _pitchDetector.Detect(_window, SampleRate);
        if (!result.HasPitch || result.Clarity < MinClarity)
        {
            HoldOrClear();
            return;
        }

        var raw = NoteMapper.Map(result.FrequencyHz);
        if (raw.MidiNote != _lastRawMidi)
        {
            _smoother.Reset();   // cambio de nota: respuesta inmediata, sin arrastrar la anterior
            _lastRawMidi = raw.MidiNote;
        }

        var smoothed = _smoother.Add(result.FrequencyHz);
        var note = NoteMapper.Map(smoothed);

        _lastDetectionMs = Environment.TickCount64;
        _hasReading = true;
        Publish(note.Display, note.Cents, smoothed);
    }

    /// <summary>Conserva la última lectura un instante para evitar el parpadeo; luego limpia.</summary>
    private void HoldOrClear()
    {
        if (_hasReading && Environment.TickCount64 - _lastDetectionMs < HoldMilliseconds)
            return;

        Clear();
    }

    private void Clear()
    {
        if (Note == "--")
            return;

        _smoother.Reset();
        _lastRawMidi = int.MinValue;
        _hasReading = false;
        Publish("--", 0, 0);
    }

    private void Publish(string note, double cents, double frequency)
    {
        void Apply()
        {
            Note = note;

            var rounded = (int)Math.Round(cents);
            Cents = Math.Abs(rounded) < CentsDeadZone ? 0 : rounded;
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
