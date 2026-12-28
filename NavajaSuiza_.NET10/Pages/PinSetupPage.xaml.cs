using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.ViewModels;
using NavajaSuiza_.NET10.Extensions;
using NavajaSuiza_.NET10.Pages.Components;

namespace NavajaSuiza_.NET10.Pages;

public partial class PinSetupPage : ContentPage
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IAppLockService _lockService;
    private readonly IBiometricService _biometricService;
    private readonly ILogger<PinSetupPage> _logger;
    private PinSetupViewModel? _viewModel;
    private bool _suppressToggle;
    private bool _refreshingSecurityState;

    public PinSetupPage(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;

        _lockService = serviceProvider.GetRequiredService<IAppLockService>();
        _biometricService = serviceProvider.GetRequiredService<IBiometricService>();
        _logger = serviceProvider.GetRequiredService<ILogger<PinSetupPage>>();
        LockView.Logger = serviceProvider.GetRequiredService<ILogger<PinLockView>>();
        LockView.LockService = _lockService;
        LockView.BiometricService = _biometricService;
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);

        _viewModel ??= _serviceProvider.GetRequiredService<PinSetupViewModel>();
        BindingContext = _viewModel;

        RefreshSecurityState();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        RefreshSecurityState();
    }

    private void RefreshSecurityState()
    {
        if (_refreshingSecurityState || _viewModel is null)
            return;

        _ = RefreshSecurityStateAsync(_viewModel);
    }

    private async Task RefreshSecurityStateAsync(PinSetupViewModel viewModel)
    {
        _refreshingSecurityState = true;
        _suppressToggle = true;
        BiometricSwitch.IsEnabled = false;
        try
        {
            await LockView.CheckAsync();
            await viewModel.InitializeAsync();

            BiometricSwitch.IsToggled = viewModel.IsBiometricEnabled;
            BiometricSwitch.IsEnabled = viewModel.CanToggleBiometric;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo inicializar la pantalla de seguridad.");
        }
        finally
        {
            _suppressToggle = false;
            _refreshingSecurityState = false;
        }
    }

    private async void OnBiometricToggled(object? sender, ToggledEventArgs e)
    {
        if (_suppressToggle)
        {
            _logger.LogDebug("Se ignoró un evento del switch biométrico durante la sincronización de estado.");
            return;
        }

        if (sender is not Switch biometricSwitch || BindingContext is not PinSetupViewModel viewModel)
            return;

        _logger.LogInformation("Evento del switch biométrico recibido: {Enabled}.", e.Value);
        biometricSwitch.IsEnabled = false;
        try
        {
            await viewModel.SetBiometricAsync(e.Value);

            _suppressToggle = true;
            biometricSwitch.IsToggled = viewModel.IsBiometricEnabled;
            _suppressToggle = false;

            if (!_lockService.IsUnlocked)
                await LockView.CheckAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo actualizar la opción biométrica.");
            await DisplayAlertAsync(
                LocalizationResourceManager.Instance["SecurityText"]?.ToString(),
                LocalizationResourceManager.Instance["SecurityMigrationErrorText"]?.ToString(),
                LocalizationResourceManager.Instance["CommonOkText"]?.ToString());
        }
        finally
        {
            _suppressToggle = true;
            biometricSwitch.IsToggled = viewModel.IsBiometricEnabled;
            _suppressToggle = false;
            biometricSwitch.IsEnabled = viewModel.CanToggleBiometric;
        }
    }
}
