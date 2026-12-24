using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NavajaSuiza.Core.Interfaces;

namespace NavajaSuiza.Core.ViewModels;

/// <summary>Configuración de seguridad: PIN y acceso biométrico.</summary>
public partial class PinSetupViewModel : BaseViewModel
{
    private const int MinLength = 4;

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
    public partial bool IsBiometricAvailable { get; set; }

    /// <summary>Se muestra si el dispositivo ofrece biometría o si estaba activada.</summary>
    public bool ShowBiometricOption => IsBiometricAvailable || IsBiometricEnabled;

    partial void OnIsBiometricAvailableChanged(bool value) => OnPropertyChanged(nameof(ShowBiometricOption));

    partial void OnIsBiometricEnabledChanged(bool value) => OnPropertyChanged(nameof(ShowBiometricOption));

    public PinSetupViewModel(
        IAppLockService lockService,
        IBiometricService biometricService,
        INavigationService navigationService,
        ILanguageService languageService,
        ITotpAccountRepository repository)
    {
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
        IsBiometricAvailable = await _biometricService.IsVaultAvailableAsync();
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
            && await _biometricService.IsVaultAvailableAsync();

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

        var dataKey = await _lockService.SetPinAsync(Pin);
        await _repository.EncryptIfNeededAsync(dataKey);
        Pin = string.Empty;
        ConfirmPin = string.Empty;
        HasPin = true;
        await _navigationService.PopAsync();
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

        var dataKey = await _lockService.RemovePinAsync();
        await _repository.DecryptIfNeededAsync(dataKey);
        HasPin = false;
        await _navigationService.PopAsync();
    }

    /// <summary>Activar la biometría exige demostrar primero la huella enrolada.</summary>
    public async Task SetBiometricAsync(bool enable)
    {
        if (!await CanEditAsync())
        {
            IsBiometricEnabled = await _lockService.IsBiometricEnabledAsync();
            return;
        }

        if (enable)
        {
            if (!await _biometricService.IsVaultAvailableAsync())
            {
                IsBiometricEnabled = false;
                return;
            }

            var authenticated = await _biometricService.AuthenticateForVaultAsync(
                _languageService.GetString("BiometricEnableTitle"),
                _languageService.GetString("CancelText"));

            if (!authenticated)
            {
                IsBiometricEnabled = false;
                return;
            }
        }

        var dataKey = await _lockService.SetBiometricEnabledAsync(enable);
        // Si dataKey es null, significa que el keystore no pudo envolver la clave
        // (dispositivo sin biometría fuerte, huella re-registrada, etc.).
        // En ese caso no activamos la flag de biometría persistente para no borrar
        // la configuración existente; el usuario seguirá usando PIN o deberá re-intentar.
        if (enable && dataKey is null)
        {
            // Biometría no pudo ser activada con keystore: mantener estado anterior.
            // IsBiometricEnabled conservará su valor previo (leído en CanEditAsync o InitializeAsync).
            return;
        }

        if (enable)
            await _repository.EncryptIfNeededAsync(dataKey);
        else
            await _repository.DecryptIfNeededAsync(dataKey);

        IsBiometricEnabled = enable;
    }
}
