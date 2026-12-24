using Microsoft.Extensions.DependencyInjection;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza_.NET10.Pages;

public partial class TotpPage : ContentPage
{
    private readonly IAppLockService _lockService;
    private readonly IBiometricService _biometricService;

    public TotpPage(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        BindingContext = serviceProvider.GetRequiredService<TotpHubViewModel>();
        _lockService = serviceProvider.GetRequiredService<IAppLockService>();
        _biometricService = serviceProvider.GetRequiredService<IBiometricService>();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _ = RefreshSecurityWarningAsync();
    }

    private async Task RefreshSecurityWarningAsync()
    {
        var hasPin = await _lockService.IsPinSetAsync();
        var hasBiometric = await _lockService.IsBiometricEnabledAsync()
            && await _biometricService.IsVaultAvailableAsync();
        SecurityWarningLabel.IsVisible = !hasPin && !hasBiometric;
    }
}
