using Microsoft.Extensions.DependencyInjection;
using NavajaSuiza_.NET10.Extensions;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza_.NET10.Pages;

public partial class PdfReaderPage : ContentPage
{
    private readonly IServiceProvider _serviceProvider;

    public PdfReaderPage(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);

        var navigation = _serviceProvider.GetRequiredService<INavigationService>();
        var parameter = navigation.TakeNavigationParameter();
        if (parameter is not PdfReaderPayload payload || string.IsNullOrEmpty(payload.FileName))
        {
            _ = navigation.DisplayAlertAsync(
                string.Empty,
                LocalizationResourceManager.Instance["PdfReaderOpenErrorText"]?.ToString() ?? string.Empty,
                LocalizationResourceManager.Instance["CommonOkText"]?.ToString() ?? string.Empty);
            return;
        }

        var viewModel = _serviceProvider.GetRequiredService<PdfReaderViewModel>();
        BindingContext = viewModel;

        if (!string.IsNullOrEmpty(payload.Path))
            viewModel.Load(payload.Path);
        else if (payload.Stream is not null)
            viewModel.Load(payload.Stream, payload.FileName);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        PdfViewer.UnloadDocument();
        if (BindingContext is PdfReaderViewModel viewModel)
            viewModel.Unload();
    }
}