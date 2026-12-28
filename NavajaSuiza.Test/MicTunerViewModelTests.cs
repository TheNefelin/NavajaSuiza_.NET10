using Microsoft.Extensions.Logging;
using Moq;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Services;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza.Test;

public class MicTunerViewModelTests
{
    private const int SampleRate = 44100;
    private const int WindowSize = 8192;

    private readonly Mock<IAudioCaptureService> _captureMock = new();
    private readonly Mock<IPreferencesService> _preferencesMock = new();
    private readonly Mock<ILogger<MicTunerViewModel>> _loggerMock = new();

    private MicTunerViewModel CreateSut(Action<Action<short[], int>> onStarted, double sensitivityDb = -40)
    {
        _preferencesMock
            .Setup(p => p.GetDouble(MicTunerViewModel.SensitivityPreferenceKey, It.IsAny<double>()))
            .Returns(sensitivityDb);

        _captureMock.Setup(c => c.StopAsync()).Returns(Task.CompletedTask);
        _captureMock.SetupGet(c => c.IsCapturing).Returns(true);
        _captureMock
            .Setup(c => c.StartAsync(It.IsAny<int>(), It.IsAny<Action<short[], int>>()))
            .Callback<int, Action<short[], int>>((_, callback) => onStarted(callback))
            .ReturnsAsync(true);

        return new MicTunerViewModel(new YinPitchDetector(), _captureMock.Object, _preferencesMock.Object, _loggerMock.Object);
    }

    private static short[] Tone(double frequency, int count = WindowSize)
    {
        var samples = new short[count];
        for (var i = 0; i < count; i++)
            samples[i] = (short)(0.5 * short.MaxValue * Math.Sin(2 * Math.PI * frequency * i / SampleRate));

        return samples;
    }

    [Fact]
    public void Sensitivity_LoadsFromPreferences()
    {
        var sut = CreateSut(_ => { }, sensitivityDb: -55);

        Assert.Equal(-55, sut.SensitivityDb);
        Assert.Equal("-55 dBFS", sut.SensitivityText);
    }

    [Fact]
    public void Sensitivity_Change_Persists()
    {
        var sut = CreateSut(_ => { });

        sut.SensitivityDb = -30;

        _preferencesMock.Verify(
            p => p.SetDouble(MicTunerViewModel.SensitivityPreferenceKey, -30), Times.AtLeastOnce);
    }

    [Fact]
    public void Sensitivity_Increase_AddsOne()
    {
        var sut = CreateSut(_ => { });

        sut.IncreaseSensitivityCommand.Execute(null);

        Assert.Equal(-39, sut.SensitivityDb);
    }

    [Fact]
    public void Sensitivity_Decrease_ClampsAtMinimum()
    {
        var sut = CreateSut(_ => { }, sensitivityDb: -60);

        sut.DecreaseSensitivityCommand.Execute(null);

        Assert.Equal(-60, sut.SensitivityDb);
    }

    [Fact]
    public async Task StartAndFeedTone_UpdatesNoteAndFrequency()
    {
        Action<short[], int>? feed = null;
        var vm = CreateSut(callback => feed = callback);

        await vm.StartListeningAsync();

        Assert.True(vm.IsListening);
        Assert.NotNull(feed);

        var samples = Tone(440);
        feed!(samples, samples.Length);
        feed!(samples, samples.Length);   // ventana completa de tono puro

        Assert.Equal("A4", vm.Note);
        Assert.True(Math.Abs(1200 * Math.Log2(vm.Frequency / 440)) < 5, $"detectado {vm.Frequency:F2} Hz");
    }

    [Fact]
    public async Task CaptureFailure_StopsListeningAndClearsReading()
    {
        var vm = CreateSut(_ => { });
        await vm.StartListeningAsync();
        vm.Note = "A4";

        _captureMock.Raise(capture => capture.CaptureFailed += null, EventArgs.Empty);

        Assert.False(vm.IsListening);
        Assert.Equal("--", vm.Note);
    }

    [Fact]
    public async Task FeedSilenceAfterTone_ClearsAfterHold()
    {
        Action<short[], int>? feed = null;
        var vm = CreateSut(callback => feed = callback);

        await vm.StartListeningAsync();

        var tone = Tone(440);
        feed!(tone, tone.Length);
        feed!(tone, tone.Length);
        Assert.Equal("A4", vm.Note);

        var silence = new short[WindowSize];
        feed!(silence, silence.Length);
        await Task.Delay(150);
        feed!(silence, silence.Length);   // el hold ya expiró

        Assert.Equal("--", vm.Note);
    }
}
