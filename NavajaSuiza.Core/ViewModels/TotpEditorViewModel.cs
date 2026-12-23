using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;
using NavajaSuiza.Core.Services;

namespace NavajaSuiza.Core.ViewModels;

/// <summary>Formulario de alta de una cuenta 2FA con vista previa del código.</summary>
public partial class TotpEditorViewModel : BaseViewModel
{
    private readonly ITotpAccountRepository _repository;
    private readonly INavigationService _navigationService;
    private readonly ILanguageService _languageService;
    private readonly ILogger<TotpEditorViewModel> _logger;
    private TotpAccount? _original;

    [ObservableProperty]
    public partial string Issuer { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string AccountName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Secret { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PreviewCode { get; set; } = "------";

    [ObservableProperty]
    public partial int SecondsRemaining { get; set; }

    [ObservableProperty]
    public partial double PreviewProgress { get; set; }

    /// <summary>Cuando el formulario viene de un QR/otpauth, los campos no se editan.</summary>
    [ObservableProperty]
    public partial bool IsLocked { get; set; }

    public TotpEditorViewModel(
        ITotpAccountRepository repository,
        INavigationService navigationService,
        ILanguageService languageService,
        ILogger<TotpEditorViewModel> logger)
    {
        _repository = repository;
        _navigationService = navigationService;
        _languageService = languageService;
        _logger = logger;
    }

    public void Initialize()
    {
        // Desde un QR/otpauth el formulario se prellena y se bloquea; al modificar, se edita.
        var parameter = _navigationService.TakeNavigationParameter();

        TotpAccount account;
        switch (parameter)
        {
            case TotpEditorRequest request:
                _original = request.Account;
                account = request.Account;
                IsLocked = true;   // el secreto ya existe (se escaneó al crearlo)
                break;

            case TotpAccount direct:
                account = direct;
                IsLocked = true;
                break;

            default:
                return;
        }

        Issuer = account.Issuer;
        AccountName = account.AccountName;
        Secret = account.Secret;
    }

    partial void OnSecretChanged(string value) => RefreshPreview();

    /// <summary>Actualiza la vista previa; la página la llama cada segundo en el hilo de UI.</summary>
    public void RefreshPreview()
    {
        var now = DateTimeOffset.Now;

        try
        {
            var account = new TotpAccount
            {
                Secret = Secret.Trim().ToUpperInvariant(),
                Digits = 6,
                Period = 30
            };

            PreviewCode = TotpService.GenerateCode(account, now);

            var remaining = TotpService.SecondsRemaining(now, account.Period);
            SecondsRemaining = remaining;
            PreviewProgress = 1 - remaining / (double)account.Period;
        }
        catch (Exception)
        {
            // Secreto incompleto o inválido: no hay vista previa.
            PreviewCode = "------";
            SecondsRemaining = 0;
            PreviewProgress = 0;
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        var account = new TotpAccount
        {
            Issuer = Issuer.Trim(),
            AccountName = AccountName.Trim(),
            Secret = Secret.Trim().ToUpperInvariant()
        };

        byte[] secretBytes;
        try
        {
            secretBytes = Base32.Decode(account.Secret);
        }
        catch (FormatException)
        {
            await ShowInvalidAsync();
            return;
        }

        if (secretBytes.Length == 0)
        {
            await ShowInvalidAsync();
            return;
        }

        try
        {
            var saved = _original is null
                ? await _repository.AddAsync(account)
                : await _repository.UpdateAsync(_original, account);

            if (!saved)
            {
                await ShowDuplicateAsync();
                return;
            }

            _logger.LogInformation("2FA: cuenta guardada {Issuer}", account.Issuer);
            await _navigationService.PopAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al guardar la cuenta 2FA");
            await _navigationService.DisplayAlertAsync(
                _languageService.GetString("TotpErrorTitleText"),
                _languageService.GetString("TotpErrorLoadText"),
                _languageService.GetString("CommonOkText"));
        }
    }

    [RelayCommand]
    private async Task CancelAsync() => await _navigationService.PopAsync();

    private Task ShowInvalidAsync() =>
        _navigationService.DisplayAlertAsync(
            _languageService.GetString("TotpErrorTitleText"),
            _languageService.GetString("TotpInvalidSecretText"),
            _languageService.GetString("CommonOkText"));

    private Task ShowDuplicateAsync() =>
        _navigationService.DisplayAlertAsync(
            _languageService.GetString("TotpErrorTitleText"),
            _languageService.GetString("TotpDuplicateText"),
            _languageService.GetString("CommonOkText"));
}
