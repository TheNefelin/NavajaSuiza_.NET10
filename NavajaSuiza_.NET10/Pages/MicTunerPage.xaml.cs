using Microsoft.Extensions.Logging;
using NavajaSuiza_.NET10.Extensions;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza_.NET10.Pages;

public partial class MicTunerPage : ContentPage
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<MicTunerPage> _logger;
    private MicTunerViewModel? _viewModel;
    private bool _isActive;

    public MicTunerPage(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;
        _logger = serviceProvider.GetRequiredService<ILogger<MicTunerPage>>();
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);

        _isActive = true;
        _viewModel = _serviceProvider.GetRequiredService<MicTunerViewModel>();
        _viewModel.CaptureFailed += OnCaptureFailed;
        BindingContext = _viewModel;

        _ = StartSafeAsync();
    }

    private async Task StartSafeAsync()
    {
        var viewModel = _viewModel;
        if (viewModel is null)
            return;

        var startupFailed = false;
        try
        {
            await viewModel.StartListeningAsync();
        }
        catch (Exception ex)
        {
            startupFailed = true;
            _logger.LogError(ex, "No se pudo iniciar la captura del afinador.");
        }

        if (viewModel.IsListening || !_isActive || _viewModel != viewModel)
            return;

        try
        {
            var local = LocalizationResourceManager.Instance;
            await DisplayAlertAsync(
                local["TunerPermissionDeniedTitleText"]?.ToString() ?? string.Empty,
                local[startupFailed ? "TunerCaptureFailedText" : "TunerPermissionDeniedText"]?.ToString() ?? string.Empty,
                local["CommonOkText"]?.ToString() ?? string.Empty);

            if (_isActive)
                await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo informar el fallo de inicio del afinador.");
        }
    }

    private async void OnCaptureFailed(object? sender, EventArgs e)
    {
        if (!_isActive)
            return;

        try
        {
            var local = LocalizationResourceManager.Instance;
            await DisplayAlertAsync(
                local["TunerPermissionDeniedTitleText"]?.ToString() ?? string.Empty,
                local["TunerCaptureFailedText"]?.ToString() ?? string.Empty,
                local["CommonOkText"]?.ToString() ?? string.Empty);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo informar el fallo de captura del afinador.");
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _isActive = false;
        if (_viewModel is null)
            return;

        _viewModel.CaptureFailed -= OnCaptureFailed;
        _viewModel.Cleanup();
        _viewModel = null;
    }
}
