using NavajaSuiza_.NET10.Extensions;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza_.NET10.Pages;

public partial class MicTunerPage : ContentPage
{
    private readonly IServiceProvider _serviceProvider;
    private MicTunerViewModel? _viewModel;

    public MicTunerPage(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);

        _viewModel = _serviceProvider.GetRequiredService<MicTunerViewModel>();
        BindingContext = _viewModel;

        _ = StartSafeAsync();
    }

    private async Task StartSafeAsync()
    {
        if (_viewModel is null)
            return;

        try
        {
            await _viewModel.StartListeningAsync();
        }
        catch
        {
            // Un fallo de captura se trata igual que un permiso no concedido.
        }

        if (_viewModel.IsListening)
            return;

        var local = LocalizationResourceManager.Instance;
        await DisplayAlertAsync(
            local["TunerPermissionDeniedTitleText"]?.ToString() ?? string.Empty,
            local["TunerPermissionDeniedText"]?.ToString() ?? string.Empty,
            local["CommonOkText"]?.ToString() ?? string.Empty);

        await Shell.Current.GoToAsync("..");
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _viewModel?.Cleanup();
    }
}
