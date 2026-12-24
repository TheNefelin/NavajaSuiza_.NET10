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

        _suppressToggle = true;
        _ = viewModel.InitializeAsync().ContinueWith(
            _ => _suppressToggle = false,
            TaskScheduler.FromCurrentSynchronizationContext());

        _ = LockView.CheckAsync();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        // Al volver a entrar a la página, refrescar el estado de biometría
        // para que el toggle refleje si está activa o no persistida en storage.
        _suppressToggle = true;
        if (BindingContext is PinSetupViewModel viewModel)
        {
            try
            {
                // Lectura sincrónica de SecureStorage (operación rápida, < 100 ms).
                // Usamos GetAwaiter().GetResult() para evitar hacer OnAppearing async.
                viewModel.IsBiometricEnabled = _lockService.IsBiometricEnabledAsync().GetAwaiter().GetResult();
                viewModel.IsBiometricAvailable = _biometricService.IsVaultAvailableAsync().GetAwaiter().GetResult();
            }
            catch
            {
                // Si falla la lectura (por ejemplo, sin permisos), se mantiene el estado actual.
            }
        }

        _ = LockView.CheckAsync();

        // Volver a permitir cambios del toggle después de que el estado se haya cargado.
        _suppressToggle = false;
    }

    private void OnBiometricToggled(object? sender, ToggledEventArgs e)
    {
        if (_suppressToggle || BindingContext is not PinSetupViewModel viewModel)
            return;

        _ = viewModel.SetBiometricAsync(e.Value);
    }
}
