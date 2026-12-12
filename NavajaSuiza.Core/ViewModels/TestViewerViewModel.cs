using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;
using NavajaSuiza.Core.Services;

namespace NavajaSuiza.Core.ViewModels;

/// <summary>
/// Visor nuevo e independiente del existente: todo ocurre en la misma página (elegir, convertir
/// y mostrar), sin navegación push/pop y sin mostrar el nombre del documento.
/// </summary>
public partial class TestViewerViewModel : BaseViewModel
{
    private const int MaxTextBytes = 2 * 1024 * 1024;

    private readonly IFilePickerService _filePickerService;
    private readonly IDocumentPdfConverter _converter;
    private readonly ILanguageService _languageService;
    private readonly ILogger<TestViewerViewModel> _logger;

    [ObservableProperty]
    public partial Stream? DocumentStream { get; set; }

    [ObservableProperty]
    public partial string TextContent { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPdfMode))]
    [NotifyPropertyChangedFor(nameof(ShowEmptyOpen))]
    [NotifyPropertyChangedFor(nameof(ShowFloatingOpen))]
    public partial bool HasDocument { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPdfMode))]
    public partial bool IsTextMode { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowEmptyOpen))]
    [NotifyPropertyChangedFor(nameof(ShowFloatingOpen))]
    public partial bool IsConverting { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string ErrorMessage { get; set; } = string.Empty;

    public bool IsPdfMode => HasDocument && !IsTextMode;

    public bool ShowEmptyOpen => !HasDocument && !IsConverting;

    public bool ShowFloatingOpen => HasDocument && !IsConverting;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    public TestViewerViewModel(
        IFilePickerService filePickerService,
        IDocumentPdfConverter converter,
        ILanguageService languageService,
        TestIncomingDocumentService incomingDocumentService,
        ILogger<TestViewerViewModel> logger)
    {
        _filePickerService = filePickerService;
        _converter = converter;
        _languageService = languageService;
        _logger = logger;

        incomingDocumentService.DocumentReceived += path => _ = OpenAsync(path);

        // Documento recibido antes de que existiera esta página ("Abrir con").
        if (incomingDocumentService.Take() is string pending)
            _ = OpenAsync(pending);
    }

    [RelayCommand]
    private async Task PickFile()
    {
        try
        {
            var path = await _filePickerService.PickDocumentAsync(
                _languageService.GetString("PdfReaderPickerTitleText"));

            if (!string.IsNullOrEmpty(path))
                await OpenAsync(path);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al elegir el archivo del visor");
            ErrorMessage = _languageService.GetString("PdfReaderOpenErrorText");
        }
    }

    public async Task OpenAsync(string path)
    {
        try
        {
            ErrorMessage = string.Empty;
            UnloadDocument();

            switch (DocumentTypeDetector.Detect(path))
            {
                case DocumentType.Text:
                    await LoadTextAsync(path);
                    break;

                case DocumentType.Pdf:
                    DocumentStream = File.OpenRead(path);
                    IsTextMode = false;
                    HasDocument = true;
                    break;

                case DocumentType.Docx:
                case DocumentType.Doc:
                case DocumentType.Xlsx:
                case DocumentType.Xls:
                case DocumentType.Csv:
                    IsConverting = true;
                    try
                    {
                        DocumentStream = await _converter.ConvertToPdfAsync(
                            DocumentTypeDetector.Detect(path), path);
                        IsTextMode = false;
                        HasDocument = true;
                    }
                    finally
                    {
                        IsConverting = false;
                    }

                    break;

                default:
                    _logger.LogWarning("Formato no soportado: {Path}", path);
                    ErrorMessage = _languageService.GetString("PdfReaderOpenErrorText");
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al abrir el documento {Path}", path);
            ErrorMessage = _languageService.GetString("PdfReaderOpenErrorText");
        }
    }

    public void UnloadDocument()
    {
        DocumentStream?.Dispose();
        DocumentStream = null;
        TextContent = string.Empty;
        HasDocument = false;
        IsTextMode = false;
    }

    private async Task LoadTextAsync(string path)
    {
        if (new FileInfo(path).Length > MaxTextBytes)
        {
            ErrorMessage = _languageService.GetString("TextReaderTooLargeText");
            return;
        }

        TextContent = await File.ReadAllTextAsync(path);
        IsTextMode = true;
        HasDocument = true;
    }
}
