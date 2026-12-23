using CommunityToolkit.Mvvm.Input;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Services;

namespace NavajaSuiza.Core.ViewModels;

/// <summary>Pantalla principal del 2FA: reparte a agregar, escanear, ver códigos y exportar.</summary>
public partial class TotpHubViewModel : BaseViewModel
{
    private readonly ITotpAccountRepository _repository;
    private readonly INavigationService _navigationService;

    public TotpHubViewModel(ITotpAccountRepository repository, INavigationService navigationService)
    {
        _repository = repository;
        _navigationService = navigationService;
    }

    [RelayCommand]
    private async Task AddAccountAsync() => await _navigationService.PushAsync("TotpEditorPage");

    [RelayCommand]
    private async Task ShowCodesAsync() => await _navigationService.PushAsync("TotpListPage");

    [RelayCommand]
    private async Task ScanQrAsync() => await _navigationService.PushAsync("TotpScanPage");
}
