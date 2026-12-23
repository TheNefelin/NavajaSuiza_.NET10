using Microsoft.Extensions.DependencyInjection;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza_.NET10.Pages;

public partial class PinSetupPage : ContentPage
{
    private readonly IServiceProvider _serviceProvider;
    private bool _suppressToggle;

    public PinSetupPage(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;

        LockView.LockService = serviceProvider.GetRequiredService<IAppLockService>();
        LockView.BiometricService = serviceProvider.GetRequiredService<IBiometricService>();
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);

        var viewModel = _serviceProvider.GetRequiredService<PinSetupViewModel>();
        BindingContext = viewModel;

        _suppressToggle = true;
        _ = viewModel.InitializeAsync().ContinueWith(
            _ => _suppressToggle = false,
            TaskScheduler.FromCurrentSynchronizationContext());

        _ = LockView.CheckAsync();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _ = LockView.CheckAsync();
    }

    private void OnBiometricToggled(object? sender, ToggledEventArgs e)
    {
        if (_suppressToggle || BindingContext is not PinSetupViewModel viewModel)
            return;

        _ = viewModel.SetBiometricAsync(e.Value);
    }
}
