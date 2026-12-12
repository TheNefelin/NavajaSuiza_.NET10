using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.ViewModels;

public partial class MenuViewModel : BaseViewModel
{
    private const string NotAvailable = "N/A";
    private const int BatteryDangerMax = 30;
    private const int BatteryWarningMax = 59;
    private const long StorageDangerBytes = 2L * 1024 * 1024 * 1024;
    private const long StorageWarningBytes = 5L * 1024 * 1024 * 1024;

    private readonly INavigationService _navigationService;
    private readonly IDeviceStatusService _deviceStatusService;

    [ObservableProperty]
    public partial string AvailableStorage { get; set; } = NotAvailable;

    [ObservableProperty]
    public partial StatusLevel StorageStatus { get; set; } = StatusLevel.Unknown;

    [ObservableProperty]
    public partial string BatteryLevel { get; set; } = NotAvailable;

    [ObservableProperty]
    public partial StatusLevel BatteryStatus { get; set; } = StatusLevel.Unknown;

    [ObservableProperty]
    public partial bool IsDevelopment { get; set; }

    public MenuViewModel(
        INavigationService navigationService,
        IDeviceStatusService deviceStatusService)
    {
        _navigationService = navigationService;
        _deviceStatusService = deviceStatusService;

#if DEBUG
        // El botón "Manual" del menú solo se muestra en builds de desarrollo.
        IsDevelopment = true;
#endif
    }

    public void OnPageAppearing()
    {
        UpdateBattery();
        UpdateStorage();
    }

    private void UpdateBattery()
    {
        int capacity = _deviceStatusService.GetBatteryCapacity();

        if (capacity is < 0 or > 100)
        {
            BatteryLevel = NotAvailable;
            BatteryStatus = StatusLevel.Unknown;
            return;
        }

        BatteryLevel = $"{capacity}%";
        BatteryStatus = capacity switch
        {
            <= BatteryDangerMax => StatusLevel.Danger,
            <= BatteryWarningMax => StatusLevel.Warning,
            _ => StatusLevel.Ok
        };
    }

    private void UpdateStorage()
    {
        long available = _deviceStatusService.GetAvailableStorageBytes();

        if (available < 0)
        {
            AvailableStorage = NotAvailable;
            StorageStatus = StatusLevel.Unknown;
            return;
        }

        AvailableStorage = FormatBytes(available);

        // El almacenamiento se evalua por espacio absoluto, no por porcentaje:
        // 20% libre puede ser correcto en un disco de 128 GB y critico en uno de 16 GB.
        StorageStatus = available switch
        {
            < StorageDangerBytes => StatusLevel.Danger,
            < StorageWarningBytes => StatusLevel.Warning,
            _ => StatusLevel.Ok
        };
    }

    private static string FormatBytes(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB", "TB" };
        double len = bytes;
        int order = 0;

        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len /= 1024;
        }

        return $"{len:0.##} {sizes[order]}";
    }

    [RelayCommand]
    private async Task NavigateToFlashlight() => await _navigationService.PushAsync("FlashlightPage");

    [RelayCommand]
    private async Task NavigateToManual() => await _navigationService.PushAsync("ManualPage");

    [RelayCommand]
    private async Task NavigateToNotes() => await _navigationService.PushAsync("NotesPage");

    [RelayCommand]
    private async Task NavigateToBoard() => await _navigationService.PushAsync("BoardPage");

    [RelayCommand]
    private async Task NavigateToTuner() => await _navigationService.PushAsync("TunerPage");

    [RelayCommand]
    private async Task NavigateToMicTuner() => await _navigationService.PushAsync("MicTunerPage");

    [RelayCommand]
    private async Task NavigateToMetronome() => await _navigationService.PushAsync("MetronomePage");

    [RelayCommand]
    private async Task NavigateToStopwatch() => await _navigationService.PushAsync("StopwatchPage");

    [RelayCommand]
    private async Task NavigateToCompass() => await _navigationService.PushAsync("CompassPage");
}
