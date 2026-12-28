using CommunityToolkit.Maui.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NavajaSuiza_.NET10.Extensions;
using NavajaSuiza_.NET10.Pages.Components;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza_.NET10.Pages;

public partial class TotpListPage : ContentPage
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IAppLockService _lockService;
    private readonly IBiometricService _biometricService;
    private readonly ILogger<TotpListPage> _logger;

    private TotpViewModel? _viewModel;
    private bool _timerRunning;
    private bool _startInProgress;
    private bool _securityCheckStartedForVisit;
    private bool _isReturningToHub;
    private TaskCompletionSource<string?>? _passwordTcs;

    public TotpListPage(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;
        _lockService = serviceProvider.GetRequiredService<IAppLockService>();
        _biometricService = serviceProvider.GetRequiredService<IBiometricService>();
        _logger = serviceProvider.GetRequiredService<ILogger<TotpListPage>>();

        LockView.Logger = serviceProvider.GetRequiredService<ILogger<PinLockView>>();
        LockView.LockService = _lockService;
        LockView.BiometricService = _biometricService;
        LockView.Unlocked += (_, _) => Start();
        LockView.NavigateToSecurityRequested += async (_, _) =>
            await _serviceProvider.GetRequiredService<INavigationService>().PushAsync("PinSetupPage");
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);

        if (_viewModel is not null)
            return;

        _viewModel = _serviceProvider.GetRequiredService<TotpViewModel>();
        BindingContext = _viewModel;
        Start();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Start();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _timerRunning = false;
        _securityCheckStartedForVisit = false;

        _ = LockIfLeavingListAsync();
        _ = ReturnToHubIfStillTopAsync();
    }

    protected override bool OnBackButtonPressed()
    {
        if (_isReturningToHub)
            return true;

        _isReturningToHub = true;
        _timerRunning = false;
        _ = ReturnToTotpHubAsync();
        return true;
    }

    private async Task LockIfLeavingListAsync()
    {
        await Task.Yield();
        if (Navigation.NavigationStack.LastOrDefault() is TotpEditorPage)
            return;

        _viewModel?.ClearSensitiveData();
        _lockService.Lock();
    }

    private async Task ReturnToHubIfStillTopAsync()
    {
        await Task.Yield();
        var selectedContentRoute = Shell.Current?.CurrentItem?.CurrentItem?.CurrentItem?.Route;
        if (selectedContentRoute == "MenuPage"
            || _isReturningToHub
            || Navigation.NavigationStack.LastOrDefault() != this)
        {
            return;
        }

        _isReturningToHub = true;
        await ReturnToTotpHubAsync();
    }

    private async Task ReturnToTotpHubAsync()
    {
        try
        {
            _viewModel?.ClearSensitiveData();
            _lockService.Lock();

            var navigation = Navigation;
            var hubIndex = navigation.NavigationStack.ToList().FindLastIndex(page => page is TotpPage);
            if (hubIndex >= 0)
            {
                while (navigation.NavigationStack.Count - 1 > hubIndex)
                    await navigation.PopAsync();
                return;
            }

            if (navigation.NavigationStack.LastOrDefault() == this && navigation.NavigationStack.Count > 1)
                await navigation.PopAsync();

            await _serviceProvider.GetRequiredService<INavigationService>().PushAsync("TotpPage");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo volver al inicio de la función TOTP.");
        }
        finally
        {
            _isReturningToHub = false;
        }
    }

    private void Start() => _ = StartAsync();

    /// <summary>
    /// La página carga secretos solo después de superar la advertencia o autenticación
    /// de esta visita; al salir, OnDisappearing invalida la autorización anterior.
    /// </summary>
    private async Task StartAsync()
    {
        if (_viewModel is null || _startInProgress)
            return;

        _startInProgress = true;
        try
        {
            if (!_securityCheckStartedForVisit)
            {
                _securityCheckStartedForVisit = true;
                _viewModel.ClearSensitiveData();
                _lockService.Lock();
                LockView.IsVisible = true;
            }

            if (await LockView.CheckAsync())
                return;

            await _viewModel.OnAppearingAsync();

            if (_timerRunning)
                return;

            _timerRunning = true;
            Dispatcher.StartTimer(TimeSpan.FromSeconds(1), () =>
            {
                if (!_timerRunning)
                    return false;

                _viewModel.Refresh();
                return true;
            });
        }
        finally
        {
            _startInProgress = false;
        }
    }

    /// <summary>Las acciones de la barra quedan tapadas por el bloqueo: se comprueba antes.</summary>
    private async Task<bool> EnsureUnlockedAsync() => !await LockView.CheckAsync();

    private async void OnExportClicked(object? sender, EventArgs e)
    {
        if (_viewModel is null || !await EnsureUnlockedAsync())
            return;

        var local = LocalizationResourceManager.Instance;

        var password = await PromptPasswordAsync(local["TotpBackupPasswordText"]?.ToString() ?? string.Empty);
        if (string.IsNullOrEmpty(password))
            return;

        var confirm = await PromptPasswordAsync(local["TotpBackupPasswordConfirmText"]?.ToString() ?? string.Empty);
        if (password != confirm)
        {
            await DisplayAlertAsync(
                string.Empty,
                local["TotpBackupPasswordMismatchText"]?.ToString(),
                local["CommonOkText"]?.ToString());
            return;
        }

        var data = _viewModel.CreateBackup(password);
        if (data is null)
        {
            await DisplayAlertAsync(
                string.Empty,
                local["TotpBackupEmptyText"]?.ToString(),
                local["CommonOkText"]?.ToString());
            return;
        }

        using var stream = new MemoryStream(data);
        var result = await FileSaver.Default.SaveAsync(
            $"navaja-2fa-backup-{DateTime.Now:yyyyMMdd-HHmm}.json", stream, CancellationToken.None);

        await DisplayAlertAsync(
            string.Empty,
            result.IsSuccessful
                ? local["TotpBackupSavedText"]?.ToString()
                : local["TotpBackupErrorText"]?.ToString(),
            local["CommonOkText"]?.ToString());
    }

    private async void OnImportClicked(object? sender, EventArgs e)
    {
        if (_viewModel is null || !await EnsureUnlockedAsync())
            return;

        var local = LocalizationResourceManager.Instance;

        try
        {
            var file = await FilePicker.Default.PickAsync();
            if (file is null)
                return;

            var password = await PromptPasswordAsync(local["TotpBackupPasswordText"]?.ToString() ?? string.Empty);
            if (string.IsNullOrEmpty(password))
                return;

            byte[] data;
            using (var stream = await file.OpenReadAsync())
            using (var memory = new MemoryStream())
            {
                await stream.CopyToAsync(memory);
                data = memory.ToArray();
            }

            var added = await _viewModel.ImportAsync(data, password);
            var message = added < 0
                ? local["TotpImportFailedText"]?.ToString()
                : string.Format(local["TotpImportDoneText"]?.ToString() ?? string.Empty, added);

            await DisplayAlertAsync(string.Empty, message, local["CommonOkText"]?.ToString());
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                string.Empty,
                local["TotpImportFailedText"]?.ToString(),
                local["CommonOkText"]?.ToString());
            System.Diagnostics.Debug.WriteLine($"No se pudo importar el respaldo: {ex.Message}");
        }
    }

    private Task<string?> PromptPasswordAsync(string message)
    {
        _passwordTcs = new TaskCompletionSource<string?>();
        PasswordPromptMessage.Text = message;
        PasswordPromptEntry.Text = string.Empty;
        PasswordPromptOverlay.IsVisible = true;
        PasswordPromptEntry.Focus();
        return _passwordTcs.Task;
    }

    private void OnPasswordAccepted(object? sender, EventArgs e)
    {
        PasswordPromptOverlay.IsVisible = false;
        _passwordTcs?.TrySetResult(PasswordPromptEntry.Text);
    }

    private void OnPasswordCancelled(object? sender, EventArgs e)
    {
        PasswordPromptOverlay.IsVisible = false;
        _passwordTcs?.TrySetResult(null);
    }
}
