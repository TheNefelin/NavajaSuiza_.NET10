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

    /// <summary>Respaldo cifrado de todas las cuentas, o null si no hay ninguna.</summary>
    public async Task<byte[]?> CreateBackupAsync(string password)
    {
        var accounts = await _repository.GetAllAsync();
        return accounts.Count == 0 ? null : TotpBackup.Encrypt(accounts, password);
    }

    /// <summary>Restaura un respaldo. Devuelve cuántas cuentas se agregaron, o -1 si no se pudo descifrar.</summary>
    public async Task<int> ImportAsync(byte[] data, string password)
    {
        if (!TotpBackup.TryDecrypt(data, password, out var restored))
            return -1;

        var added = 0;
        foreach (var account in restored)
        {
            if (await _repository.AddAsync(account))
                added++;
        }

        return added;
    }
}
