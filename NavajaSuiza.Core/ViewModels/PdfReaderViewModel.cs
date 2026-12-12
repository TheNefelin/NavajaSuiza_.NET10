using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;
using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.ViewModels;

/// <summary>Refleja la <see cref="DocumentSession"/> en el visor y avisa si la apertura falla.</summary>
public partial class PdfReaderViewModel : BaseViewModel
{
    private readonly ILogger<PdfReaderViewModel> _logger;
    private readonly DocumentSession _session;

    [ObservableProperty]
    public partial Stream? PdfDocumentStream { get; set; }

    [ObservableProperty]
    public partial string FileName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsFileLoaded { get; set; }

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    public partial string StatusText { get; set; } = string.Empty;

    /// <summary>Se dispara cuando la sesión queda en error (la página avisa y vuelve atrás).</summary>
    public event Action? OpenFailed;

    public PdfReaderViewModel(ILogger<PdfReaderViewModel> logger, DocumentSession session)
    {
        _logger = logger;
        _session = session;
    }

    public void Attach()
    {
        _session.PropertyChanged -= OnSessionChanged;
        _session.PropertyChanged += OnSessionChanged;
        Apply();
    }

    public void Detach()
    {
        _session.PropertyChanged -= OnSessionChanged;
        PdfDocumentStream = null;
        IsFileLoaded = false;
    }

    private void OnSessionChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DocumentSession.State))
            Apply();
    }

    private void Apply()
    {
        FileName = _session.FileName;
        StatusText = _session.StatusText;

        switch (_session.State)
        {
            case DocumentSessionState.Loading:
                IsLoading = true;
                IsFileLoaded = false;
                break;

            case DocumentSessionState.Ready:
                IsLoading = false;
                if (!ReferenceEquals(PdfDocumentStream, _session.PdfStream))
                {
                    if (_session.PdfStream is { CanSeek: true } stream)
                        stream.Position = 0;

                    PdfDocumentStream = _session.PdfStream;
                }

                IsFileLoaded = _session.PdfStream is not null;
                break;

            case DocumentSessionState.Failed:
                IsLoading = false;
                IsFileLoaded = false;
                _logger.LogWarning("No se pudo abrir el documento {FileName}", _session.FileName);
                OpenFailed?.Invoke();
                break;

            default:
                IsLoading = false;
                IsFileLoaded = false;
                break;
        }
    }
}
