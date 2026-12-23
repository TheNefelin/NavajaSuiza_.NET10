using System.Diagnostics;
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
public partial class ViewerViewModel : BaseViewModel
{
    private const int MaxTextBytes = 2 * 1024 * 1024;

    private readonly IFilePickerService _filePickerService;
    private readonly IDocumentPdfConverter _converter;
    private readonly ILanguageService _languageService;
    private readonly ILogger<ViewerViewModel> _logger;
    private readonly IDocumentCache _cache;
    private int _openGeneration;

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
    [NotifyPropertyChangedFor(nameof(IsBusyView))]
    [NotifyPropertyChangedFor(nameof(BusyText))]
    [NotifyPropertyChangedFor(nameof(ShowEmptyOpen))]
    [NotifyPropertyChangedFor(nameof(ShowFloatingOpen))]
    public partial bool IsConverting { get; set; }

    public bool IsBusyView => IsConverting || IsRendering;

    public string BusyText => IsConverting ? _languageService.GetString("PdfReaderConvertingText") : string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowEmptyOpen))]
    [NotifyPropertyChangedFor(nameof(ShowFloatingOpen))]
    public partial bool IsPreparing { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBusyView))]
    [NotifyPropertyChangedFor(nameof(ShowFloatingOpen))]
    public partial bool IsRendering { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string ErrorMessage { get; set; } = string.Empty;

    public bool IsPdfMode => HasDocument && !IsTextMode;

    public bool ShowEmptyOpen => !HasDocument && !IsConverting && !IsPreparing;

    public bool ShowFloatingOpen => HasDocument && !IsConverting && !IsPreparing && !IsRendering;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    public ViewerViewModel(
        IFilePickerService filePickerService,
        IDocumentPdfConverter converter,
        ILanguageService languageService,
        IncomingDocumentService incomingDocumentService,
        IDocumentCache cache,
        ILogger<ViewerViewModel> logger)
    {
        _filePickerService = filePickerService;
        _converter = converter;
        _languageService = languageService;
        _logger = logger;
        _cache = cache;

        incomingDocumentService.DocumentReceived += path => _ = OpenAsync(path);
        incomingDocumentService.DocumentPreparing += fileName =>
        {
            IsPreparing = !string.IsNullOrEmpty(fileName);
        };

        // Si el aviso llegó antes de que existiera este ViewModel, se toma el estado actual.
        if (incomingDocumentService.PreparingFileName is not null)
            IsPreparing = true;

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
        var generation = ++_openGeneration;
        var stopwatch = Stopwatch.StartNew();

        try
        {
            _logger.LogInformation("Visor: preparando {FileName}", Path.GetFileName(path));

            ErrorMessage = string.Empty;
            IsPreparing = false;
            IsConverting = false;
            UnloadDocument();

            var documentType = DocumentTypeDetector.Detect(path);
            _logger.LogInformation("Visor: tipo {DocumentType} ({Ms} ms)", documentType, stopwatch.ElapsedMilliseconds);

            switch (documentType)
            {
                case DocumentType.Text:
                    await LoadTextAsync(path);
                    break;

                case DocumentType.Pdf:
                    IsRendering = true;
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
                        var cacheKey = DocumentCacheKey.ForFile(path);
                        var cached = _cache.TryGet(cacheKey);

                        if (cached is not null)
                        {
                            _logger.LogInformation("Visor: cache reutilizado ({Ms} ms)", stopwatch.ElapsedMilliseconds);
                            DocumentStream = cached;
                            IsTextMode = false;
                            IsRendering = true;
                            HasDocument = true;
                        }
                        else
                        {
                            var stream = await _converter.ConvertToPdfAsync(documentType, path);
                            _logger.LogInformation("Visor: conversion lista ({Ms} ms)", stopwatch.ElapsedMilliseconds);

                            // Si mientras convertíamos se abrió otro documento, este resultado se descarta.
                            if (generation != _openGeneration)
                            {
                                _logger.LogInformation("Visor: resultado descartado (se abrió otro documento)");
                                stream.Dispose();
                                return;
                            }

                            // Se guarda para que reabrir el mismo documento sea instantáneo.
                            var position = stream.Position;
                            using (var buffer = new MemoryStream())
                            {
                                await stream.CopyToAsync(buffer);
                                stream.Position = position;
                                _cache.Store(cacheKey, buffer.ToArray());
                            }

                            DocumentStream = stream;
                            IsTextMode = false;
                            IsRendering = true;
                            HasDocument = true;
                        }
                    }
                    finally
                    {
                        if (generation == _openGeneration)
                            IsConverting = false;
                    }

                    break;

                default:
                    _logger.LogWarning("Formato no soportado: {Path}", path);
                    ErrorMessage = _languageService.GetString("PdfReaderOpenErrorText");
                    break;
            }

            _logger.LogInformation("Visor: documento listo ({Ms} ms)", stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al abrir el documento {Path}", path);
            ErrorMessage = _languageService.GetString("PdfReaderOpenErrorText");
        }
    }

    partial void OnIsPreparingChanged(bool value) =>
        _logger.LogInformation("Visor: preparando={Value}", value);

    partial void OnIsConvertingChanged(bool value) =>
        _logger.LogInformation("Visor: convirtiendo={Value}", value);

    public void MarkDocumentRendered()
    {
        _logger.LogInformation("Visor: render completo");
        IsRendering = false;
    }

    public void MarkDocumentLoadFailed()
    {
        _logger.LogWarning("Visor: render fallido");
        IsRendering = false;
        ErrorMessage = _languageService.GetString("PdfReaderOpenErrorText");
    }

    public void UnloadDocument()
    {
        DocumentStream?.Dispose();
        DocumentStream = null;
        TextContent = string.Empty;
        HasDocument = false;
        IsTextMode = false;
        IsRendering = false;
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
