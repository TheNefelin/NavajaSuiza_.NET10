using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Services;

namespace NavajaSuiza.Core.ViewModels;

public partial class MetronomeViewModel : BaseViewModel
{
    private readonly ILogger<MetronomeViewModel> _logger;
    private readonly IMetronomeService _metronomeService;

    [ObservableProperty]
    public partial int CurrentBPM { get; set; } = AppConstants.Metronome.DEFAULT_BPM;

    private static readonly string[] TimeSignatureOptions = ["2/4", "3/4", "4/4", "5/4", "6/8", "7/8", "9/8", "11/8", "12/8"];

    public IReadOnlyList<string> TimeSignatures => TimeSignatureOptions;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviousTimeSignature))]
    [NotifyPropertyChangedFor(nameof(NextTimeSignature))]
    [NotifyPropertyChangedFor(nameof(SelectedFraction))]
    public partial string SelectedTimeSignature { get; set; } = AppConstants.Metronome.DEFAULT_TIME_SIGNATURE;

    public string PreviousTimeSignature => TimeSignatureAt(-1);

    public string NextTimeSignature => TimeSignatureAt(1);

    public readonly record struct TimeSignatureFraction(string Numerator, string Denominator);

    public TimeSignatureFraction SelectedFraction => SplitFraction(SelectedTimeSignature);

    private static TimeSignatureFraction SplitFraction(string signature)
    {
        var parts = signature.Split('/');
        return parts.Length == 2 ? new(parts[0], parts[1]) : new(signature, string.Empty);
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PlayMetronomeCommand))]
    public partial bool IsEnabled { get; set; } = true;

    public MetronomeViewModel(
        ILogger<MetronomeViewModel> logger,
        IMetronomeService metronomeService)
    {
        _logger = logger;
        _metronomeService = metronomeService;

        CurrentBPM = metronomeService.SavedBpm;
        SelectedTimeSignature = Array.IndexOf(TimeSignatureOptions, metronomeService.SavedTimeSignature) >= 0
            ? metronomeService.SavedTimeSignature
            : AppConstants.Metronome.DEFAULT_TIME_SIGNATURE;
    }

    public void RegisterMediaElement(object accentMediaElement, object normalMediaElement)
    {
        _metronomeService.SetMediaElement(accentMediaElement, normalMediaElement);
    }

    public void SetBpm(int bpm)
    {
        CurrentBPM = MetronomeTempo.Clamp(bpm);
    }

    [RelayCommand]
    private void DecreaseBpm() => SetBpm(CurrentBPM - 1);

    [RelayCommand]
    private void IncreaseBpm() => SetBpm(CurrentBPM + 1);

    partial void OnCurrentBPMChanged(int value)
    {
        _metronomeService.SetTempo(value);
    }

    partial void OnSelectedTimeSignatureChanged(string value)
    {
        _metronomeService.SetTimeSignature(value);
    }

    [RelayCommand]
    private void SelectTimeSignature(string timeSignature)
    {
        _logger.LogInformation("Time signature changed to {TimeSignature}", timeSignature);
        SelectedTimeSignature = timeSignature;
    }

    [RelayCommand]
    private void SelectPreviousTimeSignature() => SelectTimeSignature(TimeSignatureAt(-1));

    [RelayCommand]
    private void SelectNextTimeSignature() => SelectTimeSignature(TimeSignatureAt(1));

    private string TimeSignatureAt(int offset)
    {
        var index = Array.IndexOf(TimeSignatureOptions, SelectedTimeSignature);
        if (index < 0)
            index = 0;

        var next = (index + offset + TimeSignatureOptions.Length) % TimeSignatureOptions.Length;
        return TimeSignatureOptions[next];
    }

    [RelayCommand(CanExecute = nameof(CanStart))]
    private async Task PlayMetronome()
    {
        IsEnabled = false;

        try
        {
            await _metronomeService.StartAsync(CurrentBPM, SelectedTimeSignature);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al iniciar el metrónomo");
            IsEnabled = true;
        }
    }

    [RelayCommand]
    public async Task StopMetronome()
    {
        await _metronomeService.StopAsync();
        IsEnabled = true;
    }

    private bool CanStart() => IsEnabled;
}
