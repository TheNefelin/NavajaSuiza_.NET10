using Microsoft.Extensions.DependencyInjection;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza_.NET10.Pages;

public partial class TotpEditorPage : ContentPage
{
    private readonly IServiceProvider _serviceProvider;
    private TotpEditorViewModel? _viewModel;

    public TotpEditorPage(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);

        // OnNavigatedTo puede repetirse: no se debe reiniciar el formulario ya abierto.
        if (_viewModel is not null)
            return;

        _viewModel = _serviceProvider.GetRequiredService<TotpEditorViewModel>();
        BindingContext = _viewModel;
        _viewModel.Initialize();
        StartPreview();
    }

    private bool _timerRunning;

    protected override void OnAppearing()
    {
        base.OnAppearing();
        StartPreview();
    }

    /// <summary>
    /// Refresca la vista previa y arranca el temporizador. Se llama desde OnNavigatedTo
    /// y OnAppearing porque el orden entre ambos no está garantizado en el primer push.
    /// </summary>
    private void StartPreview()
    {
        if (_viewModel is null)
            return;

        _viewModel.RefreshPreview();

        if (_timerRunning)
            return;

        _timerRunning = true;
        Dispatcher.StartTimer(TimeSpan.FromSeconds(1), () =>
        {
            if (!_timerRunning)
                return false;

            _viewModel?.RefreshPreview();
            return true;
        });
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _timerRunning = false;
    }
}
