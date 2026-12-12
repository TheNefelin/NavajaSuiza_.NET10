using Microsoft.Extensions.DependencyInjection;
using NavajaSuiza_.NET10.Extensions;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza_.NET10.Pages;

public partial class PdfReaderPage : ContentPage
{
    private readonly IServiceProvider _serviceProvider;
    private PdfReaderViewModel? _viewModel;

    public PdfReaderPage(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);

        _viewModel = _serviceProvider.GetRequiredService<PdfReaderViewModel>();
        BindingContext = _viewModel;
        _viewModel.OpenFailed += OnOpenFailed;
        _viewModel.Attach();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        // Al volver del segundo plano la página puede reaparecer sin documento:
        // se reengancha a la sesión y, si no hay nada que mostrar, se vuelve al menú.
        if (_viewModel is null)
            return;

        _viewModel.Attach();
        if (!_viewModel.IsLoading && !_viewModel.IsFileLoaded)
            _ = GoBackAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        PdfViewer.UnloadDocument();

        if (_viewModel is not null)
        {
            _viewModel.OpenFailed -= OnOpenFailed;
            _viewModel.Detach();
        }
    }

    private async void OnOpenFailed()
    {
        var local = LocalizationResourceManager.Instance;
        await DisplayAlertAsync(
            string.Empty,
            local["PdfReaderOpenErrorText"]?.ToString() ?? string.Empty,
            local["CommonOkText"]?.ToString() ?? string.Empty);

        await GoBackAsync();
    }

    private async Task GoBackAsync()
    {
        try
        {
            await Shell.Current.Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"No se pudo volver desde el visor: {ex.Message}");
        }
    }
}
