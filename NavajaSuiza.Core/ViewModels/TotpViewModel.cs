using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;
using NavajaSuiza.Core.Services;

namespace NavajaSuiza.Core.ViewModels;

/// <summary>Generador de códigos 2FA (TOTP) con actualización cada segundo.</summary>
public partial class TotpViewModel : BaseViewModel
{
    private readonly ITotpAccountRepository _repository;
    private readonly INavigationService _navigationService;
    private readonly ILanguageService _languageService;
    private readonly ILogger<TotpViewModel> _logger;

    private readonly SemaphoreSlim _reloadGate = new(1, 1);
    private int _reloadGeneration;

    public ObservableCollection<TotpAccountItem> Accounts { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial bool HasAccounts { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasListError))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial string ListError { get; set; } = string.Empty;

    public bool HasListError => !string.IsNullOrEmpty(ListError);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial bool IsLoadingList { get; set; }

    public bool IsEmpty => !IsLoadingList && !HasAccounts && !HasListError;

    public TotpViewModel(
        ITotpAccountRepository repository,
        INavigationService navigationService,
        ILanguageService languageService,
        ILogger<TotpViewModel> logger)
    {
        _repository = repository;
        _navigationService = navigationService;
        _languageService = languageService;
        _logger = logger;
    }

    public async Task OnAppearingAsync()
    {
        await ReloadAsync();
    }

    public void ClearSensitiveData()
    {
        _reloadGeneration++;
        Accounts.Clear();
        HasAccounts = false;
        ListError = string.Empty;
        IsLoadingList = false;
    }

    public Task AddAsync(string issuer, string accountName, string secret) =>
        AddAsync(new TotpAccount
        {
            Issuer = issuer?.Trim() ?? string.Empty,
            AccountName = accountName?.Trim() ?? string.Empty,
            Secret = secret?.Trim() ?? string.Empty
        });

    public async Task AddAsync(TotpAccount account)
    {
        byte[] secretBytes;
        try
        {
            secretBytes = Base32.Decode(account.Secret);   // valida el secreto antes de guardarlo
        }
        catch (FormatException)
        {
            await ShowInvalidSecretAsync();
            return;
        }

        if (secretBytes.Length == 0)
        {
            await ShowInvalidSecretAsync();
            return;
        }

        if (!await _repository.AddAsync(account with { Secret = account.Secret.ToUpperInvariant() }))
        {
            await _navigationService.DisplayAlertAsync(
                _languageService.GetString("TotpErrorTitleText"),
                _languageService.GetString("TotpDuplicateText"),
                _languageService.GetString("CommonOkText"));
            return;
        }

        await ReloadAsync();
    }

    [RelayCommand]
    private async Task EditAsync(TotpAccountItem item)
    {
        if (item is null)
            return;

        await _navigationService.PushAsync(
            "TotpEditorPage", new TotpEditorRequest(item.Account, IsEdit: true));
    }

    [RelayCommand]
    private async Task DeleteAsync(TotpAccountItem item)
    {
        if (item is null)
            return;

        var confirmed = await _navigationService.DisplayAlertConfirmAsync(
            _languageService.GetString("TotpDeleteTitleText"),
            _languageService.GetString("TotpDeleteConfirmationText"),
            _languageService.GetString("CommonYesText"),
            _languageService.GetString("CommonNoText"));

        if (!confirmed)
            return;

        await _repository.DeleteAsync(item.Account);
        await ReloadAsync();
    }

    [RelayCommand]
    private async Task AddAccountAsync() => await _navigationService.PushAsync("TotpEditorPage");

    /// <summary>Respaldo cifrado de las cuentas visibles, o null si no hay ninguna.</summary>
    public byte[]? CreateBackup(string password)
    {
        var accounts = Accounts.Select(a => a.Account).ToList();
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

        await ReloadAsync();
        return added;
    }

    private async Task ReloadAsync()
    {
        // OnAppearing puede repetirse (p. ej. al cerrar cada diálogo): sin serializar,
        // dos Clear/Add intercalados duplican los ítems en la lista.
        var generation = _reloadGeneration;
        await _reloadGate.WaitAsync();
        try
        {
            if (generation != _reloadGeneration)
                return;

            IsLoadingList = true;
            ListError = string.Empty;

            var accounts = await _repository.GetAllAsync();
            if (generation != _reloadGeneration)
                return;

            _logger.LogInformation("2FA: {Count} cuentas cargadas", accounts.Count);

            Accounts.Clear();
            foreach (var account in accounts)
                Accounts.Add(new TotpAccountItem(account));

            Refresh();
            HasAccounts = Accounts.Count > 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cargar las cuentas 2FA");
            ListError = _languageService.GetString("TotpErrorLoadText");
        }
        finally
        {
            IsLoadingList = false;
            _reloadGate.Release();
        }
    }

    public void Refresh()
    {
        var now = DateTimeOffset.Now;

        foreach (var item in Accounts)
        {
            try
            {
                item.Code = TotpService.GenerateCode(item.Account, now);

                var remaining = TotpService.SecondsRemaining(now, item.Account.Period);
                item.SecondsRemaining = remaining;
                item.Progress = 1 - remaining / (double)item.Account.Period;
            }
            catch (Exception ex)
            {
                // Una cuenta con datos inválidos no debe romper el refresco de las demás.
                _logger.LogWarning(ex, "No se pudo generar el código 2FA");
                item.Code = "------";
            }
        }
    }

    private Task ShowInvalidSecretAsync() =>
        _navigationService.DisplayAlertAsync(
            _languageService.GetString("TotpErrorTitleText"),
            _languageService.GetString("TotpInvalidSecretText"),
            _languageService.GetString("CommonOkText"));
}
