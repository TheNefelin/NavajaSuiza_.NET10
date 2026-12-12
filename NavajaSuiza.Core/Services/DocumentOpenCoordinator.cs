using Microsoft.Extensions.Logging;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.Services;

/// <summary>Documento local listo para abrir; <see cref="IsTemporary"/> marca una copia que se puede borrar.</summary>
public sealed record MaterializedDocument(string Path, bool IsTemporary = false);

/// <summary>
/// Único responsable de abrir un documento: consulta caché, convierte si hace falta,
/// navega al visor y mantiene la <see cref="DocumentSession"/> informada.
/// </summary>
public sealed class DocumentOpenCoordinator : IDocumentOpenCoordinator
{
    private readonly IDocumentCache _cache;
    private readonly IDocumentPdfConverter _converter;
    private readonly DocumentSession _session;
    private readonly INavigationService _navigation;
    private readonly ILanguageService _languageService;
    private readonly ILogger<DocumentOpenCoordinator> _logger;

    public DocumentOpenCoordinator(
        IDocumentCache cache,
        IDocumentPdfConverter converter,
        DocumentSession session,
        INavigationService navigation,
        ILanguageService languageService,
        ILogger<DocumentOpenCoordinator> logger)
    {
        _cache = cache;
        _converter = converter;
        _session = session;
        _navigation = navigation;
        _languageService = languageService;
        _logger = logger;
    }

    /// <summary>
    /// Abre el documento. <paramref name="materializeAsync"/> solo se invoca si no hay
    /// caché y debe devolver el archivo local (o null si no se pudo obtener).
    /// </summary>
    public async Task OpenAsync(string cacheKey, string fileName, Func<Task<MaterializedDocument?>> materializeAsync)
    {
        var cached = _cache.TryGet(cacheKey);
        if (cached is not null)
        {
            await ShowPdfAsync(cached, fileName);
            return;
        }

        MaterializedDocument? materialized;
        try
        {
            materialized = await materializeAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo obtener el archivo {FileName}", fileName);
            materialized = null;
        }

        if (materialized is null)
        {
            await ShowOpenErrorAsync();
            return;
        }

        try
        {
            var documentType = DocumentTypeDetector.Detect(materialized.Path);
            switch (documentType)
            {
                case DocumentType.Text:
                    await _navigation.PushAsync("TextReaderPage", materialized.Path);
                    break;

                case DocumentType.Pdf:
                    await ShowPdfAsync(File.OpenRead(materialized.Path), fileName);
                    break;

                case DocumentType.Docx:
                case DocumentType.Doc:
                case DocumentType.Xlsx:
                case DocumentType.Xls:
                case DocumentType.Csv:
                    await ConvertAndShowAsync(materialized, fileName, documentType, cacheKey);
                    break;

                default:
                    await ShowOpenErrorAsync();
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al abrir el documento {FileName}", fileName);
            await ShowOpenErrorAsync();
        }
    }

    private async Task ConvertAndShowAsync(MaterializedDocument document, string fileName, DocumentType documentType, string cacheKey)
    {
        _session.BeginLoading(fileName, _languageService.GetString("PdfReaderConvertingText"));
        await _navigation.PushAsync("PdfReaderPage");

        try
        {
            var stream = await _converter.ConvertToPdfAsync(documentType, document.Path);

            // Se copia al caché sin consumir el stream que recibe el visor.
            var position = stream.Position;
            using (var buffer = new MemoryStream())
            {
                await stream.CopyToAsync(buffer);
                stream.Position = position;
                _cache.Store(cacheKey, buffer.ToArray());
            }

            _session.Complete(stream, fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al convertir {Type} a PDF: {Path}", documentType, document.Path);
            _session.Fail(fileName);
        }
        finally
        {
            // El PDF ya vive en memoria cuando se convirtió: la copia temporal no se necesita.
            if (document.IsTemporary)
                TryDelete(document.Path);
        }
    }

    private async Task ShowPdfAsync(Stream stream, string fileName)
    {
        _session.Complete(stream, fileName);
        await _navigation.PushAsync("PdfReaderPage");
    }

    private Task ShowOpenErrorAsync() =>
        _navigation.DisplayAlertAsync(
            string.Empty,
            _languageService.GetString("PdfReaderOpenErrorText"),
            _languageService.GetString("CommonOkText"));

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // La copia temporal la puede limpiar el sistema de caché.
        }
    }
}
