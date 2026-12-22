using Microsoft.Extensions.DependencyInjection;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza_.NET10.Pages;

public partial class TotpListPage : ContentPage
{
    private readonly IServiceProvider _serviceProvider;
    private TotpViewModel? _viewModel;
    private bool _timerRunning;

    public TotpListPage(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;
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
    }

    /// <summary>
    /// Carga la lista y arranca el refresco. Se llama desde OnNavigatedTo y OnAppearing
    /// porque el orden entre ambos no está garantizado en el primer push.
    /// </summary>
    private void Start()
    {
        if (_viewModel is null)
            return;

        _ = _viewModel.OnAppearingAsync();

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
}
