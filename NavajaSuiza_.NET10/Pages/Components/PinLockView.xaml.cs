using NavajaSuiza_.NET10.Extensions;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;

namespace NavajaSuiza_.NET10.Pages.Components;

public partial class PinLockView : ContentView
{
    public static readonly BindableProperty LockServiceProperty = BindableProperty.Create(
        nameof(LockService), typeof(IAppLockService), typeof(PinLockView));

    public static readonly BindableProperty BiometricServiceProperty = BindableProperty.Create(
        nameof(BiometricService), typeof(IBiometricService), typeof(PinLockView));

    /// <summary>
    /// Si es true, sin factores activos muestra la advertencia con "Continuar sin seguridad".
    /// En Seguridad es false: ahí es donde se crean los factores.
    /// </summary>
    public static readonly BindableProperty ShowSetupPromptProperty = BindableProperty.Create(
        nameof(ShowSetupPrompt), typeof(bool), typeof(PinLockView), true);

    /// <summary>Se dispara cuando el usuario se autenticó; la página continúa su carga.</summary>
    public event EventHandler? Unlocked;

    /// <summary>Se dispara si la biometría está activa pero el dispositivo ya no la ofrece.</summary>
    public event EventHandler? NavigateToSecurityRequested;

    public PinLockView()
    {
        InitializeComponent();
    }

    public IAppLockService? LockService
    {
        get => (IAppLockService?)GetValue(LockServiceProperty);
        set => SetValue(LockServiceProperty, value);
    }

    public IBiometricService? BiometricService
    {
        get => (IBiometricService?)GetValue(BiometricServiceProperty);
        set => SetValue(BiometricServiceProperty, value);
    }

    public bool ShowSetupPrompt
    {
        get => (bool)GetValue(ShowSetupPromptProperty);
        set => SetValue(ShowSetupPromptProperty, value);
    }

    /// <summary>Muestra el bloqueo si corresponde. Devuelve true si la página debe esperar.</summary>
    public async Task<bool> CheckAsync()
    {
        if (LockService is null)
            return false;

        // La sesión autenticada dura mientras la app esté abierta; se cierra al segundo plano.
        if (LockService.IsUnlocked)
        {
            IsVisible = false;
            return false;
        }

        // NUEVO: Verificar si hay lockout activo por fallos consecutivos
        var remainingLockout = await LockService.GetRemainingLockoutAsync();
        if (remainingLockout > TimeSpan.Zero)
        {
            // Hay lockout activo: mostrar bloqueo con tiempo restante
            IsVisible = true;
            LockPanel.IsVisible = true;
            SetupPanel.IsVisible = false;

            LockMessage.Text = LocalizationResourceManager.Instance["LockedOutText"]?.ToString()
                + $" {(int)remainingLockout.TotalSeconds:00}s";
            LockMessage.IsVisible = true;

            return true; // Bloqueado: no cargar lista
        }

        var hasPin = await LockService.IsPinSetAsync();
        var biometricEnabled = await LockService.IsBiometricEnabledAsync();
        var biometricAvailable = biometricEnabled
            && BiometricService is not null
            && await BiometricService.IsVaultAvailableAsync();

        if (!hasPin && !biometricAvailable)
        {
            if (!ShowSetupPrompt)
            {
                IsVisible = false;
                return false;
            }

            IsVisible = true;
            LockPanel.IsVisible = false;
            SetupPanel.IsVisible = true;

            // Si la huella estaba activa pero ya no está enrolada, no se ofrece bypass:
            // se envía a Seguridad para que el usuario reconfigure sus factores.
            var misconfigured = biometricEnabled && !biometricAvailable;
            SetupMessageLabel.Text = misconfigured
                ? LocalizationResourceManager.Instance["BiometricUnavailableText"]?.ToString()
                : LocalizationResourceManager.Instance["AppSecurityNeededText"]?.ToString();
            ContinueButton.IsVisible = !misconfigured;
            GoToSecurityButton.IsVisible = misconfigured;
            return true;
        }

        IsVisible = true;
        SetupPanel.IsVisible = false;
        LockPanel.IsVisible = true;

        PinEntry.IsVisible = hasPin;
        UnlockButton.IsVisible = hasPin;
        LockedTitleLabel.Text = hasPin
            ? LocalizationResourceManager.Instance["AppLockedText"]?.ToString()
            : LocalizationResourceManager.Instance["BiometricLockedText"]?.ToString();
        FingerprintButton.IsVisible = biometricAvailable;

        PinEntry.Text = string.Empty;
        LockMessage.IsVisible = false;
        return true;
    }

    private void OnContinueClicked(object? sender, EventArgs e)
    {
        // El usuario acepta seguir sin PIN ni biometría por esta sesión.
        LockService?.Unlock();
        CompleteUnlock();
    }

    private void OnGoToSecurityClicked(object? sender, EventArgs e) =>
        NavigateToSecurityRequested?.Invoke(this, EventArgs.Empty);

    private async void OnUnlockClicked(object? sender, EventArgs e)
    {
        if (LockService is null)
            return;

        var local = LocalizationResourceManager.Instance;

        switch (await LockService.VerifyPinAsync(PinEntry.Text ?? string.Empty))
        {
            case PinVerifyResult.Success:
                CompleteUnlock();
                break;

            case PinVerifyResult.LockedOut:
                var remaining = await LockService.GetRemainingLockoutAsync();
                ShowMessage(string.Format(
                    local["LockedOutText"]?.ToString() ?? string.Empty,
                    $"{(int)remaining.TotalMinutes:00}:{remaining.Seconds:00}"));
                break;

            default:
                ShowMessage(local["PinWrongText"]?.ToString());
                break;
        }
    }

    private async void OnFingerprintClicked(object? sender, EventArgs e)
    {
        if (LockService is null || BiometricService is null)
            return;

        var local = LocalizationResourceManager.Instance;
        var authenticated = await BiometricService.AuthenticateForVaultAsync(
            local["BiometricLockedText"]?.ToString() ?? string.Empty,
            local["CancelText"]?.ToString() ?? string.Empty);

        if (!authenticated)
            return;

        // La autenticación puede ser válida y la clave del Keystore no estar disponible
        // (instalación anterior, clave invalidada por re-registro de huellas).
        if (!await LockService.UnlockWithBiometricAsync())
        {
            ShowMessage(local["BiometricUnavailableText"]?.ToString() ?? string.Empty);
            return;
        }

        // Desbloquear con biometría y cargar la clave de datos.
        CompleteUnlock();
    }

    private void CompleteUnlock()
    {
        PinEntry.Text = string.Empty;
        LockMessage.IsVisible = false;
        IsVisible = false;
        Unlocked?.Invoke(this, EventArgs.Empty);
    }

    private void ShowMessage(string? message)
    {
        LockMessage.Text = message;
        LockMessage.IsVisible = true;
    }
}