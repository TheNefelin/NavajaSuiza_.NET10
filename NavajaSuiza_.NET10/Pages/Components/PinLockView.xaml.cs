using Microsoft.Extensions.Logging;
using NavajaSuiza_.NET10.Extensions;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;

namespace NavajaSuiza_.NET10.Pages.Components;

public partial class PinLockView : ContentView
{
    private readonly SemaphoreSlim _checkGate = new(1, 1);
    private bool _isBusy;

    public ILogger<PinLockView>? Logger { get; set; }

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

        await _checkGate.WaitAsync();
        try
        {
            if (LockService.IsUnlocked)
            {
                IsVisible = false;
                return false;
            }

            IsVisible = true;
            LockPanel.IsVisible = false;
            SetupPanel.IsVisible = false;
            LockMessage.IsVisible = false;
            SetBusy(true);

            try
            {
                var remainingLockout = await LockService.GetRemainingLockoutAsync();
                if (remainingLockout > TimeSpan.Zero)
                {
                    LockPanel.IsVisible = true;
                    LockMessage.Text = string.Format(
                        LocalizationResourceManager.Instance["LockedOutText"]?.ToString() ?? "{0}",
                        $"{(int)remainingLockout.TotalMinutes:00}:{remainingLockout.Seconds:00}");
                    LockMessage.IsVisible = true;
                    GoToSecurityButton.IsVisible = false;
                    return true;
                }

                var hasPin = await LockService.IsPinSetAsync();
                var biometricEnabled = await LockService.IsBiometricEnabledAsync();
                var biometricAvailable = biometricEnabled
                    && BiometricService is not null
                    && await BiometricService.IsBiometricAvailableAsync();

                if (!hasPin && !biometricEnabled)
                {
                    if (!ShowSetupPrompt)
                    {
                        IsVisible = false;
                        return false;
                    }

                    SetupPanel.IsVisible = true;
                    SetupMessageLabel.Text = LocalizationResourceManager.Instance["AppSecurityNeededText"]?.ToString();
                    ContinueButton.IsVisible = true;
                    GoToSecurityButton.IsVisible = false;
                    return true;
                }

                if (!hasPin && !biometricAvailable && !ShowSetupPrompt)
                {
                    IsVisible = false;
                    return false;
                }

                LockPanel.IsVisible = true;
                PinEntry.IsVisible = hasPin;
                UnlockButton.IsVisible = hasPin;
                LockedTitleLabel.Text = hasPin
                    ? LocalizationResourceManager.Instance["AppLockedText"]?.ToString()
                    : LocalizationResourceManager.Instance["BiometricLockedText"]?.ToString();
                FingerprintButton.IsVisible = biometricEnabled;
                GoToSecurityButton.IsVisible = !hasPin && biometricEnabled && !biometricAvailable;
                PinEntry.Text = string.Empty;
                return true;
            }
            catch (Exception ex)
            {
                Logger?.LogError(ex, "No se pudo determinar el estado del bloqueo 2FA.");
                SetupPanel.IsVisible = false;
                LockPanel.IsVisible = true;
                PinEntry.IsVisible = false;
                UnlockButton.IsVisible = false;
                FingerprintButton.IsVisible = false;
                GoToSecurityButton.IsVisible = false;
                ShowMessage(LocalizationResourceManager.Instance["SecurityCheckFailedText"]?.ToString());
                return true;
            }
            finally
            {
                SetBusy(false);
            }
        }
        finally
        {
            _checkGate.Release();
        }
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

        await _checkGate.WaitAsync();
        if (_isBusy)
        {
            _checkGate.Release();
            return;
        }

        var local = LocalizationResourceManager.Instance;
        SetBusy(true);
        try
        {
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
        catch (Exception ex)
        {
            Logger?.LogError(ex, "No se pudo verificar el PIN 2FA.");
            ShowMessage(local["SecurityCheckFailedText"]?.ToString());
        }
        finally
        {
            SetBusy(false);
            _checkGate.Release();
        }
    }

    private async void OnFingerprintClicked(object? sender, EventArgs e)
    {
        if (LockService is null || BiometricService is null)
            return;

        await _checkGate.WaitAsync();
        if (_isBusy)
        {
            _checkGate.Release();
            return;
        }

        var local = LocalizationResourceManager.Instance;
        SetBusy(true);
        try
        {
            if (!await LockService.UnlockWithBiometricAsync(
                local["BiometricLockedText"]?.ToString() ?? string.Empty,
                local["CancelText"]?.ToString() ?? string.Empty))
            {
                ShowMessage(local["BiometricUnavailableText"]?.ToString() ?? string.Empty);
                if (!await LockService.IsPinSetAsync() && await LockService.IsBiometricEnabledAsync())
                    GoToSecurityButton.IsVisible = true;
                return;
            }

            CompleteUnlock();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, "No se pudo completar la autenticación biométrica 2FA.");
            ShowMessage(local["SecurityCheckFailedText"]?.ToString());
        }
        finally
        {
            SetBusy(false);
            _checkGate.Release();
        }
    }

    private void CompleteUnlock()
    {
        PinEntry.Text = string.Empty;
        LockMessage.IsVisible = false;
        IsVisible = false;
        Unlocked?.Invoke(this, EventArgs.Empty);
    }

    private void SetBusy(bool isBusy)
    {
        _isBusy = isBusy;
        BusyIndicator.IsVisible = isBusy;
        BusyIndicator.IsRunning = isBusy;
        PinEntry.IsEnabled = !isBusy;
        UnlockButton.IsEnabled = !isBusy;
        FingerprintButton.IsEnabled = !isBusy;
        ContinueButton.IsEnabled = !isBusy;
        GoToSecurityButton.IsEnabled = !isBusy;
    }

    private void ShowMessage(string? message)
    {
        LockMessage.Text = message;
        LockMessage.IsVisible = true;
    }
}
