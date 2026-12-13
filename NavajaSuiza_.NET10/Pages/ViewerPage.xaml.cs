using System.ComponentModel;
using NavajaSuiza.Core.ViewModels;
using Syncfusion.Maui.PdfViewer;

namespace NavajaSuiza_.NET10.Pages;

public partial class ViewerPage : ContentPage
{
    private readonly ViewerViewModel _viewModel;
    private SfPdfViewer? _pdfViewer;

    public ViewerPage(IServiceProvider serviceProvider)
    {
        InitializeComponent();

        _viewModel = serviceProvider.GetRequiredService<ViewerViewModel>();
        BindingContext = _viewModel;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        // Se difiere: la pestaña debe pintarse antes de crear el control pesado.
        if (_viewModel.IsPdfMode)
            Dispatcher.Dispatch(EnsurePdfViewer);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ViewerViewModel.IsPdfMode))
            return;

        if (!_viewModel.IsPdfMode)
        {
            _pdfViewer?.UnloadDocument();
            return;
        }

        EnsurePdfViewer();
    }

    /// <summary>
    /// Crea el visor de Syncfusion solo cuando hace falta: es el control pesado y así
    /// la pestaña vacía abre tan rápido como una página simple.
    /// </summary>
    private void EnsurePdfViewer()
    {
        if (_pdfViewer is not null)
            return;

        _pdfViewer = new SfPdfViewer { BindingContext = _viewModel };
        _pdfViewer.SetBinding(SfPdfViewer.DocumentSourceProperty, nameof(ViewerViewModel.DocumentStream));
        _pdfViewer.DocumentLoaded += (_, _) => _viewModel.MarkDocumentRendered();
        _pdfViewer.DocumentLoadFailed += (_, _) => _viewModel.MarkDocumentLoadFailed();
        PdfHost.Content = _pdfViewer;
    }
}
