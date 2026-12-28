using Microsoft.Extensions.DependencyInjection;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza_.NET10.Pages;

public partial class PinSetupPage : ContentPage
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IAppLockService _lockService;
    private readonly IBiometricService _biometricService;
    private bool _suppressToggle;
    private bool _refreshingSecurityState;

    public PinSetupPage(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;

        _lockService = serviceProvider.GetRequiredService<IAppLockService>();
        _biometricService = serviceProvider.GetRequiredService<IBiometricService>();
        LockView.LockService = _lockService;
        LockView.BiometricService = _biometricService;
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);

        var viewModel = _serviceProvider.GetRequiredService<PinSetupViewModel>();
        BindingContext = viewModel;

        RefreshSecurityState();
        _ = LockView.CheckAsync();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        RefreshSecurityState();
        _ = LockView.CheckAsync();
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
            await viewModel.InitializeAsync();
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
