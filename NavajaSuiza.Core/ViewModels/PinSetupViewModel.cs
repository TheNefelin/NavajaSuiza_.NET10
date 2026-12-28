using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using NavajaSuiza.Core.Interfaces;

namespace NavajaSuiza.Core.ViewModels;

/// <summary>Configuración de seguridad: PIN y acceso biométrico.</summary>
public partial class PinSetupViewModel : BaseViewModel
{
    private const int MinLength = 4;

    private readonly ILogger<PinSetupViewModel> _logger;
    private readonly IAppLockService _lockService;
    private readonly IBiometricService _biometricService;
    private readonly INavigationService _navigationService;
    private readonly ILanguageService _languageService;
    private readonly ITotpAccountRepository _repository;

    [ObservableProperty]
    public partial string Pin { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ConfirmPin { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool HasPin { get; set; }

    [ObservableProperty]
    public partial bool IsBiometricEnabled { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowBiometricOption))]
    [NotifyPropertyChangedFor(nameof(CanToggleBiometric))]
    public partial bool HasBiometricHardware { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanToggleBiometric))]
    private bool _isBiometricAvailable;

    /// <summary>Se muestra si el dispositivo tiene sensor o si la opción estaba activada.</summary>
    public bool ShowBiometricOption => HasBiometricHardware || IsBiometricEnabled;

    /// <summary>Solo se permite activar si hay hardware y biometría enrolada; si ya está activa, se puede desactivar.</summary>
    public bool CanToggleBiometric => (HasBiometricHardware && IsBiometricAvailable) || IsBiometricEnabled;

    partial void OnIsBiometricEnabledChanged(bool value) => OnPropertyChanged(nameof(CanToggleBiometric));

    public PinSetupViewModel(
        ILogger<PinSetupViewModel> logger,
        IAppLockService lockService,
        IBiometricService biometricService,
        INavigationService navigationService,
        ILanguageService languageService,
        ITotpAccountRepository repository)
    {
        _logger = logger;
        _lockService = lockService;
        _biometricService = biometricService;
        _navigationService = navigationService;
        _languageService = languageService;
        _repository = repository;
    }

    public async Task InitializeAsync()
    {
        HasPin = await _lockService.IsPinSetAsync();
        IsBiometricEnabled = await _lockService.IsBiometricEnabledAsync();
        HasBiometricHardware = await _biometricService.IsBiometricHardwarePresentAsync();
        IsBiometricAvailable = await _biometricService.IsBiometricAvailableAsync();
    }

    /// <summary>
    /// Solo se pueden modificar los factores si no hay ninguno activo (configuración inicial)
    /// o si la sesión fue autenticada en la pantalla de bloqueo de esta misma página.
    /// </summary>
    private async Task<bool> CanEditAsync()
    {
        if (_lockService.IsUnlocked)
            return true;

        // Sin factores utilizables no hay nada que proteger: se permite configurarlos.
        var hasPin = await _lockService.IsPinSetAsync();
        var hasUsableBiometric = await _lockService.IsBiometricEnabledAsync()
            && await _biometricService.IsBiometricAvailableAsync();

        return !hasPin && !hasUsableBiometric;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (!await CanEditAsync())
            return;

        if (Pin.Length < MinLength || Pin != ConfirmPin)
        {
            await _navigationService.DisplayAlertAsync(
                _languageService.GetString("SecurityText"),
                _languageService.GetString("PinMismatchText"),
                _languageService.GetString("CommonOkText"));
            return;
        }

        IsBusy = true;
        try
        {
            await _repository.MigrateLegacyEncryptionAsync(_lockService.DataKey);
            await _lockService.SetPinAsync(Pin);
            Pin = string.Empty;
            ConfirmPin = string.Empty;
            HasPin = true;
            await _navigationService.PopAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo guardar la configuración del PIN.");
            await _navigationService.DisplayAlertAsync(
                _languageService.GetString("SecurityText"),
                _languageService.GetString("SecuritySaveFailedText"),
                _languageService.GetString("CommonOkText"));
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RemoveAsync()
    {
        if (!await CanEditAsync())
            return;

        var confirmed = await _navigationService.DisplayAlertConfirmAsync(
            _languageService.GetString("SecurityText"),
            _languageService.GetString("PinRemoveConfirmText"),
            _languageService.GetString("CommonYesText"),
            _languageService.GetString("CommonNoText"));

        if (!confirmed)
            return;

        await _repository.MigrateLegacyEncryptionAsync(_lockService.DataKey);
        await _lockService.RemovePinAsync();
        HasPin = false;
        await _navigationService.PopAsync();
    }

    /// <summary>Activa o desactiva la biometría como control de acceso, no como clave de cifrado.</summary>
    public async Task SetBiometricAsync(bool enable)
    {
        _logger.LogInformation("Solicitud para {Action} el acceso biométrico.", enable ? "activar" : "desactivar");

        if (!await CanEditAsync())
        {
            IsBiometricEnabled = await _lockService.IsBiometricEnabledAsync();
            _logger.LogWarning("No se cambió el acceso biométrico porque la sesión no está autorizada.");
            return;
        }

        try
        {
            await _repository.MigrateLegacyEncryptionAsync(_lockService.DataKey);
            await _lockService.SetBiometricEnabledAsync(enable);
            IsBiometricEnabled = await _lockService.IsBiometricEnabledAsync();
            _logger.LogInformation("Estado biométrico persistido y verificado: {Enabled}.", IsBiometricEnabled);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo persistir el estado biométrico solicitado ({Enabled}).", enable);
            IsBiometricEnabled = await _lockService.IsBiometricEnabledAsync();
            await _navigationService.DisplayAlertAsync(
                _languageService.GetString("SecurityText"),
                _languageService.GetString("BiometricSaveFailedText"),
                _languageService.GetString("CommonOkText"));
        }
    }
}
