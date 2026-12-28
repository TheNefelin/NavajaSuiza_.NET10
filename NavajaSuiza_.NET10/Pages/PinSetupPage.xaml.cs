using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.ViewModels;
using NavajaSuiza_.NET10.Pages.Components;

namespace NavajaSuiza_.NET10.Pages;

public partial class PinSetupPage : ContentPage
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IAppLockService _lockService;
    private readonly IBiometricService _biometricService;
    private readonly ILogger<PinSetupPage> _logger;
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

        var viewModel = _serviceProvider.GetRequiredService<PinSetupViewModel>();
        BindingContext = viewModel;

        RefreshSecurityState();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        RefreshSecurityState();
    }

    private void RefreshSecurityState()
    {
        if (_refreshingSecurityState || BindingContext is not PinSetupViewModel viewModel)
            return;

        _ = RefreshSecurityStateAsync(viewModel);
    }

    private async Task RefreshSecurityStateAsync(PinSetupViewModel viewModel)
    {
        _refreshingSecurityState = true;
        _suppressToggle = true;
        try
        {
            await LockView.CheckAsync();
            await viewModel.InitializeAsync();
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
        if (_suppressToggle || BindingContext is not PinSetupViewModel viewModel)
            return;

        await viewModel.SetBiometricAsync(e.Value);
        if (!_lockService.IsUnlocked)
            await LockView.CheckAsync();
    }
}
