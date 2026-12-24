using System.IO.Compression;
using Microsoft.Extensions.Logging;
using Moq;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;
using NavajaSuiza.Core.Services;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza.Test;

public class ViewerViewModelTests
{
    private readonly Mock<IFilePickerService> _filePickerMock = new();
    private readonly Mock<IDocumentPdfConverter> _converterMock = new();
    private readonly Mock<ILanguageService> _languageMock = new();
    private readonly Mock<ILogger<ViewerViewModel>> _loggerMock = new();
    private readonly Mock<IDocumentCache> _cacheMock = new();
    private readonly IncomingDocumentService _incoming = new();

    private ViewerViewModel CreateSut()
    {
        _languageMock.Setup(s => s.GetString(It.IsAny<string>())).Returns("msg");
        return new ViewerViewModel(
            _filePickerMock.Object,
            _converterMock.Object,
            _languageMock.Object,
            _incoming,
            _cacheMock.Object,
            _loggerMock.Object);
    }

    private static string CreateTempFile(string extension, string content)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + extension);
        File.WriteAllText(path, content);
        return path;
    }

    private static string CreateTempDocx()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".docx");
        using var stream = File.Create(path);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Create);
        using var writer = new StreamWriter(archive.CreateEntry("word/document.xml").Open());
        writer.Write("<document/>");
        return path;
    }

    [Fact]
    public async Task OpenAsync_Pdf_SetsPdfMode()
    {
        var path = CreateTempFile(".pdf", "%PDF-1.7");
        var sut = CreateSut();
        try
        {
            await sut.OpenAsync(path);

            Assert.True(sut.HasDocument);
            Assert.True(sut.IsPdfMode);
            Assert.NotNull(sut.DocumentStream);
        }
        finally
        {
            sut.UnloadDocument();
            File.Delete(path);
        }
    }

    [Fact]
    public async Task OpenAsync_Office_WhenCached_UsesCachedPdfWithoutConverting()
    {
        var path = CreateTempDocx();
        using var cached = new MemoryStream(new byte[] { 0x25, 0x50, 0x44, 0x46 });
        var sut = CreateSut();
        _cacheMock.Setup(c => c.TryGet(It.IsAny<string>())).Returns(cached);

        try
        {
            await sut.OpenAsync(path);

            _converterMock.Verify(
                c => c.ConvertToPdfAsync(It.IsAny<DocumentType>(), It.IsAny<string>()), Times.Never);
            Assert.True(sut.HasDocument);
            Assert.Same(cached, sut.DocumentStream);
        }
        finally
        {
            sut.UnloadDocument();
            File.Delete(path);
        }
    }

    [Fact]
    public async Task OpenAsync_Office_WhenNotCached_StoresConversion()
    {
        var path = CreateTempDocx();
        var sut = CreateSut();
        _converterMock
            .Setup(c => c.ConvertToPdfAsync(DocumentType.Docx, path))
            .ReturnsAsync(new MemoryStream(new byte[] { 0x25, 0x50, 0x44, 0x46 }));

        try
        {
            await sut.OpenAsync(path);

            _cacheMock.Verify(c => c.Store(It.IsAny<string>(), It.Is<byte[]>(b => b.Length == 4)), Times.Once);
        }
        finally
        {
            sut.UnloadDocument();
            File.Delete(path);
        }
    }

    [Fact]
    public async Task OpenAsync_Office_ConvertsAndShows()
    {
        var path = CreateTempDocx();
        var sut = CreateSut();
        _converterMock
            .Setup(c => c.ConvertToPdfAsync(DocumentType.Docx, path))
            .ReturnsAsync(new MemoryStream(new byte[] { 0x25, 0x50, 0x44, 0x46 }));

        try
        {
            await sut.OpenAsync(path);

            Assert.True(sut.HasDocument);
            Assert.True(sut.IsPdfMode);
            Assert.False(sut.IsConverting);
            _converterMock.Verify(c => c.ConvertToPdfAsync(DocumentType.Docx, path), Times.Once);
        }
        finally
        {
            sut.UnloadDocument();
            File.Delete(path);
        }
    }

    [Fact]
    public async Task OpenAsync_Text_ShowsTextMode()
    {
        var path = CreateTempFile(".txt", "contenido de prueba");
        var sut = CreateSut();
        try
        {
            await sut.OpenAsync(path);

            Assert.True(sut.HasDocument);
            Assert.True(sut.IsTextMode);
            Assert.False(sut.IsPdfMode);
            Assert.Equal("contenido de prueba", sut.TextContent);
        }
        finally
        {
            sut.UnloadDocument();
            File.Delete(path);
        }
    }

    [Fact]
    public async Task OpenAsync_Unsupported_SetsError()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".bin");
        File.WriteAllBytes(path, new byte[] { 0x00, 0x01, 0x02, 0x03 });
        var sut = CreateSut();
        try
        {
            await sut.OpenAsync(path);

            Assert.True(sut.HasError);
            Assert.False(sut.HasDocument);
            Assert.Equal("msg", sut.ErrorMessage);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task OpenPdfWhileConverting_KeepsPdfAndClearsConverting()
    {
        var excel = CreateTempDocx();
        var pdf = CreateTempFile(".pdf", "%PDF-1.7");
        var tcs = new TaskCompletionSource<Stream>();
        var sut = CreateSut();
        _converterMock.Setup(c => c.ConvertToPdfAsync(DocumentType.Docx, excel)).Returns(tcs.Task);

        try
        {
            var converting = sut.OpenAsync(excel);
            Assert.True(sut.IsConverting);

            await sut.OpenAsync(pdf);
            Assert.False(sut.IsConverting);
            Assert.True(sut.IsPdfMode);
            var pdfStream = sut.DocumentStream;

            tcs.SetResult(new MemoryStream(new byte[] { 0x25, 0x50, 0x44, 0x46 }));
            await converting;

            // La conversión vieja no debe pisar el PDF abierto después.
            Assert.Same(pdfStream, sut.DocumentStream);
            Assert.False(sut.IsConverting);
        }
        finally
        {
            sut.UnloadDocument();
            File.Delete(excel);
            File.Delete(pdf);
        }
    }

    [Fact]
    public void Converting_RaisesShowEmptyOpenChanged()
    {
        var sut = CreateSut();
        var raised = new List<string?>();
        sut.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        sut.IsConverting = true;

        Assert.Contains(nameof(ViewerViewModel.ShowEmptyOpen), raised);
    }

    [Fact]
    public async Task OpenAsync_Pdf_HidesFloatingButtonUntilRendered()
    {
        var path = CreateTempFile(".pdf", "%PDF-1.7");
        var sut = CreateSut();
        try
        {
            await sut.OpenAsync(path);

            Assert.True(sut.HasDocument);
            Assert.True(sut.IsRendering);
            Assert.False(sut.ShowFloatingOpen);

            sut.MarkDocumentRendered();

            Assert.True(sut.ShowFloatingOpen);
        }
        finally
        {
            sut.UnloadDocument();
            File.Delete(path);
        }
    }

    [Fact]
    public async Task OpenAsync_Office_WhenCached_HidesFloatingButtonUntilRendered()
    {
        var path = CreateTempDocx();
        using var cached = new MemoryStream(new byte[] { 0x25, 0x50, 0x44, 0x46 });
        var sut = CreateSut();
        _cacheMock.Setup(c => c.TryGet(It.IsAny<string>())).Returns(cached);

        try
        {
            await sut.OpenAsync(path);

            Assert.True(sut.HasDocument);
            Assert.True(sut.IsRendering);
            Assert.False(sut.ShowFloatingOpen);

            sut.MarkDocumentRendered();

            Assert.True(sut.ShowFloatingOpen);
        }
        finally
        {
            sut.UnloadDocument();
            File.Delete(path);
        }
    }

    [Fact]
    public async Task OpenAsync_Office_WhenConverted_HidesFloatingButtonUntilRendered()
    {
        var path = CreateTempDocx();
        var sut = CreateSut();
        _converterMock
            .Setup(c => c.ConvertToPdfAsync(DocumentType.Docx, path))
            .ReturnsAsync(new MemoryStream(new byte[] { 0x25, 0x50, 0x44, 0x46 }));

        try
        {
            await sut.OpenAsync(path);

            Assert.True(sut.HasDocument);
            Assert.True(sut.IsRendering);
            Assert.False(sut.ShowFloatingOpen);

            sut.MarkDocumentRendered();

            Assert.True(sut.ShowFloatingOpen);
        }
        finally
        {
            sut.UnloadDocument();
            File.Delete(path);
        }
    }

    [Fact]
    public async Task OpenAsync_Pdf_WhenRenderCompletesDuringStreamAssignment_KeepsRenderedState()
    {
        var path = CreateTempFile(".pdf", "%PDF-1.7");
        var sut = CreateSut();
        sut.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ViewerViewModel.DocumentStream))
                sut.MarkDocumentRendered();
        };

        try
        {
            await sut.OpenAsync(path);

            Assert.False(sut.IsRendering);
            Assert.True(sut.ShowFloatingOpen);
        }
        finally
        {
            sut.UnloadDocument();
            File.Delete(path);
        }
    }

    [Fact]
    public void PreparingBeforeViewModel_KeepsPreparingState()
    {
        _incoming.BeginPreparing("archivo.pdf");

        var sut = CreateSut();

        Assert.True(sut.IsPreparing);
    }

    [Fact]
    public void Preparing_HidesBothButtons()
    {
        var sut = CreateSut();

        _incoming.BeginPreparing("archivo.pdf");

        Assert.True(sut.IsPreparing);
        Assert.False(sut.ShowEmptyOpen);
        Assert.False(sut.ShowFloatingOpen);

        _incoming.BeginPreparing(string.Empty);

        Assert.False(sut.IsPreparing);
        Assert.True(sut.ShowEmptyOpen);
    }

    [Fact]
    public async Task IncomingDocument_OpensAutomatically()
    {
        var path = CreateTempFile(".pdf", "%PDF-1.7");
        var sut = CreateSut();
        try
        {
            _incoming.Set(path);
            await Task.Delay(50);

            Assert.True(sut.HasDocument);
            Assert.True(sut.IsPdfMode);
        }
        finally
        {
            sut.UnloadDocument();
            File.Delete(path);
        }
    }

    [Fact]
    public async Task PickFile_WithSelection_OpensDocument()
    {
        var path = CreateTempFile(".pdf", "%PDF-1.7");
        var sut = CreateSut();
        _filePickerMock.Setup(f => f.PickDocumentAsync(It.IsAny<string>())).ReturnsAsync(path);
        try
        {
            await sut.PickFileCommand.ExecuteAsync(null);

            Assert.True(sut.HasDocument);
        }
        finally
        {
            sut.UnloadDocument();
            File.Delete(path);
        }
    }
}
