using System.IO.Compression;
using Microsoft.Extensions.Logging;
using Moq;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;
using NavajaSuiza.Core.Services;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza.Test;

public class MenuViewModelTests
{
    private const string TestString = "Test";
    private const string PdfBytes = "%PDF-";

    private readonly Mock<ILogger<MenuViewModel>> _loggerMock = new();
    private readonly Mock<INavigationService> _navigationServiceMock = new();
    private readonly Mock<IDeviceStatusService> _deviceStatusServiceMock = new();
    private readonly Mock<IFilePickerService> _filePickerServiceMock = new();
    private readonly Mock<ILanguageService> _languageServiceMock = new();
    private readonly Mock<IDocumentPdfConverter> _documentPdfConverterMock = new();
    private readonly Mock<IDocumentCache> _documentCacheMock = new();
    private readonly DocumentSession _documentSession = new();

    private MenuViewModel CreateSut()
    {
        _languageServiceMock.Setup(s => s.GetString(It.IsAny<string>())).Returns(TestString);
        _navigationServiceMock.Setup(n => n.PopAsync()).Returns(Task.CompletedTask);
        return new MenuViewModel(
            _loggerMock.Object,
            _navigationServiceMock.Object,
            _deviceStatusServiceMock.Object,
            _filePickerServiceMock.Object,
            _languageServiceMock.Object,
            new DocumentOpenCoordinator(
                _documentCacheMock.Object,
                _documentPdfConverterMock.Object,
                _documentSession,
                _navigationServiceMock.Object,
                _languageServiceMock.Object,
                new Mock<ILogger<DocumentOpenCoordinator>>().Object));
    }

    [Fact]
    public async Task NavigateToMicTuner_NavigatesToMicTunerPage()
    {
        var vm = CreateSut();

        await vm.NavigateToMicTunerCommand.ExecuteAsync(null);

        _navigationServiceMock.Verify(s => s.PushAsync("MicTunerPage", null), Times.Once);
    }

    private static string CreateTempFile(string baseName, byte[] content)
    {
        var name = Guid.NewGuid().ToString("N") + baseName;
        var path = Path.Combine(Path.GetTempPath(), name);
        File.WriteAllBytes(path, content);
        return path;
    }

    private static string CreateTempDocxPath()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".docx");
        using var file = File.Create(path);
        using (var archive = new ZipArchive(file, ZipArchiveMode.Create))
        {
            var entry = archive.CreateEntry("word/document.xml");
            using var writer = new StreamWriter(entry.Open());
            writer.Write("<document/>");
        }

        return path;
    }

    private static string CreateTempFileWithContent(string extension, string content)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + extension);
        File.WriteAllText(path, content);
        return path;
    }

    private static string CreateTempFileWithExtension(string extension, byte[] content)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + extension);
        File.WriteAllBytes(path, content);
        return path;
    }

    [Fact]
    public void BatteryLevel_DefaultsToNotAvailable()
    {
        var vm = CreateSut();
        Assert.Equal("N/A", vm.BatteryLevel);
        Assert.Equal(StatusLevel.Unknown, vm.BatteryStatus);
    }

    [Fact]
    public void AvailableStorage_DefaultsToNotAvailable()
    {
        var vm = CreateSut();
        Assert.Equal("N/A", vm.AvailableStorage);
        Assert.Equal(StatusLevel.Unknown, vm.StorageStatus);
    }

    [Fact]
    public void OnPageAppearing_UpdatesBatteryAndStorage()
    {
        _deviceStatusServiceMock.Setup(s => s.GetBatteryCapacity()).Returns(85);
        _deviceStatusServiceMock.Setup(s => s.GetAvailableStorageBytes()).Returns(32L * 1024 * 1024 * 1024);

        var vm = CreateSut();
        vm.OnPageAppearing();

        Assert.Equal("85%", vm.BatteryLevel);
        Assert.Equal("32 GB", vm.AvailableStorage);
        Assert.Equal(StatusLevel.Ok, vm.BatteryStatus);
        Assert.Equal(StatusLevel.Ok, vm.StorageStatus);
    }

    [Theory]
    [InlineData(60, StatusLevel.Ok)]
    [InlineData(59, StatusLevel.Warning)]
    [InlineData(30, StatusLevel.Danger)]
    [InlineData(29, StatusLevel.Danger)]
    [InlineData(0, StatusLevel.Danger)]
    public void OnPageAppearing_MapsBatteryCapacityToStatus(int capacity, StatusLevel expected)
    {
        _deviceStatusServiceMock.Setup(s => s.GetBatteryCapacity()).Returns(capacity);

        var vm = CreateSut();
        vm.OnPageAppearing();

        Assert.Equal(expected, vm.BatteryStatus);
        Assert.Equal($"{capacity}%", vm.BatteryLevel);
    }

    [Theory]
    [InlineData(10, StatusLevel.Ok)]
    [InlineData(3, StatusLevel.Warning)]
    [InlineData(1, StatusLevel.Danger)]
    public void OnPageAppearing_MapsStorageBytesToStatus(long gigabytes, StatusLevel expected)
    {
        _deviceStatusServiceMock.Setup(s => s.GetAvailableStorageBytes()).Returns(gigabytes * 1024L * 1024 * 1024);

        var vm = CreateSut();
        vm.OnPageAppearing();

        Assert.Equal(expected, vm.StorageStatus);
    }

    [Fact]
    public void OnPageAppearing_WhenDeviceReportsFailure_ShowsNotAvailable()
    {
        _deviceStatusServiceMock.Setup(s => s.GetBatteryCapacity()).Returns(-1);
        _deviceStatusServiceMock.Setup(s => s.GetAvailableStorageBytes()).Returns(-1);

        var vm = CreateSut();
        vm.OnPageAppearing();

        Assert.Equal("N/A", vm.BatteryLevel);
        Assert.Equal("N/A", vm.AvailableStorage);
        Assert.Equal(StatusLevel.Unknown, vm.BatteryStatus);
        Assert.Equal(StatusLevel.Unknown, vm.StorageStatus);
    }

    [Fact]
    public void NavigateToFlashlight_CallsNavigationService()
    {
        var vm = CreateSut();
        vm.NavigateToFlashlightCommand.Execute(null);

        _navigationServiceMock.Verify(s => s.PushAsync("FlashlightPage"), Times.Once);
    }

    [Fact]
    public async Task NavigateToPdfReader_PdfNavigatesWithPath()
    {
        var path = CreateTempFile(".pdf", System.Text.Encoding.ASCII.GetBytes(PdfBytes));
        try
        {
            _filePickerServiceMock.Setup(s => s.PickDocumentAsync(It.IsAny<string>())).ReturnsAsync(path);

            var vm = CreateSut();
            await vm.NavigateToPdfReaderCommand.ExecuteAsync(null);

            _filePickerServiceMock.Verify(s => s.PickDocumentAsync(TestString), Times.Once);
            _navigationServiceMock.Verify(
                s => s.PushAsync("PdfReaderPage", null),
                Times.Once);
        }
        finally
        {
            _documentSession.Clear();   // libera el FileStream antes de borrar
            File.Delete(path);
        }
    }

    [Fact]
    public async Task NavigateToPdfReader_Docx_WhenCached_UsesCacheWithoutConverting()
    {
        var path = CreateTempDocxPath();
        using var cached = new MemoryStream(new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D });
        try
        {
            _filePickerServiceMock.Setup(s => s.PickDocumentAsync(It.IsAny<string>())).ReturnsAsync(path);
            _documentCacheMock.Setup(c => c.TryGet(It.IsAny<string>())).Returns(cached);

            var vm = CreateSut();
            await vm.NavigateToPdfReaderCommand.ExecuteAsync(null);

            _documentPdfConverterMock.Verify(
                s => s.ConvertToPdfAsync(It.IsAny<DocumentType>(), It.IsAny<string>()), Times.Never);
            _navigationServiceMock.Verify(
                s => s.PushAsync("PdfReaderPage", null),
                Times.Once);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task NavigateToPdfReader_Docx_WhenNotCached_StoresConversion()
    {
        var path = CreateTempDocxPath();
        using var converted = new MemoryStream(new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D });
        try
        {
            _filePickerServiceMock.Setup(s => s.PickDocumentAsync(It.IsAny<string>())).ReturnsAsync(path);
            _documentPdfConverterMock
                .Setup(s => s.ConvertToPdfAsync(DocumentType.Docx, path))
                .ReturnsAsync(converted);

            var vm = CreateSut();
            await vm.NavigateToPdfReaderCommand.ExecuteAsync(null);

            _documentCacheMock.Verify(
                c => c.Store(It.IsAny<string>(), It.Is<byte[]>(b => b.Length == 5)), Times.Once);
            _navigationServiceMock.Verify(
                s => s.PushAsync("PdfReaderPage", null),
                Times.Once);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task NavigateToPdfReader_DocxConvertsAndNavigatesWithStream()
    {
        var path = CreateTempDocxPath();
        using var converted = new MemoryStream(new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D });
        try
        {
            _filePickerServiceMock.Setup(s => s.PickDocumentAsync(It.IsAny<string>())).ReturnsAsync(path);
            _documentPdfConverterMock
                .Setup(s => s.ConvertToPdfAsync(DocumentType.Docx, path))
                .ReturnsAsync(converted);

            var vm = CreateSut();
            await vm.NavigateToPdfReaderCommand.ExecuteAsync(null);

            _documentPdfConverterMock.Verify(s => s.ConvertToPdfAsync(DocumentType.Docx, path), Times.Once);
            _navigationServiceMock.Verify(
                s => s.PushAsync("PdfReaderPage", null),
                Times.Once);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task NavigateToPdfReader_Docx_ShowsLoadingWhileConverting()
    {
        var path = CreateTempDocxPath();
        var tcs = new TaskCompletionSource<Stream>();
        try
        {
            _filePickerServiceMock.Setup(s => s.PickDocumentAsync(It.IsAny<string>())).ReturnsAsync(path);
            _documentPdfConverterMock
                .Setup(s => s.ConvertToPdfAsync(DocumentType.Docx, path))
                .Returns(tcs.Task);

            var vm = CreateSut();
            var commandTask = vm.NavigateToPdfReaderCommand.ExecuteAsync(null);

            _navigationServiceMock.Verify(n => n.PushAsync("PdfReaderPage", null), Times.Once);
            Assert.Equal(DocumentSessionState.Loading, _documentSession.State);

            tcs.SetResult(new MemoryStream(new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D }));
            await commandTask;

            Assert.Equal(DocumentSessionState.Ready, _documentSession.State);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task NavigateToPdfReader_Docx_WhenConversionFails_SessionFails()
    {
        var path = CreateTempDocxPath();
        try
        {
            _filePickerServiceMock.Setup(s => s.PickDocumentAsync(It.IsAny<string>())).ReturnsAsync(path);
            _documentPdfConverterMock
                .Setup(s => s.ConvertToPdfAsync(DocumentType.Docx, path))
                .ThrowsAsync(new InvalidOperationException("boom"));

            var vm = CreateSut();
            await vm.NavigateToPdfReaderCommand.ExecuteAsync(null);

            Assert.Equal(DocumentSessionState.Failed, _documentSession.State);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task NavigateToPdfReader_WhenPickerCancelled_DoesNotNavigate()
    {
        _filePickerServiceMock.Setup(s => s.PickDocumentAsync(It.IsAny<string>())).ReturnsAsync((string?)null);

        var vm = CreateSut();
        await vm.NavigateToPdfReaderCommand.ExecuteAsync(null);

        _filePickerServiceMock.Verify(s => s.PickDocumentAsync(TestString), Times.Once);
        _navigationServiceMock.Verify(s => s.PushAsync(It.IsAny<string>(), It.IsAny<object>()), Times.Never);
    }

    [Fact]
    public async Task NavigateToPdfReader_CsvConvertsAndNavigatesWithStream()
    {
        var path = CreateTempFileWithContent(".csv", "nombre,edad,ciudad\nAna,30,Madrid\nLuis,25,Bogota\n");
        using var converted = new MemoryStream(new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D });
        try
        {
            _filePickerServiceMock.Setup(s => s.PickDocumentAsync(It.IsAny<string>())).ReturnsAsync(path);
            _documentPdfConverterMock
                .Setup(s => s.ConvertToPdfAsync(DocumentType.Csv, path))
                .ReturnsAsync(converted);

            var vm = CreateSut();
            await vm.NavigateToPdfReaderCommand.ExecuteAsync(null);

            _documentPdfConverterMock.Verify(s => s.ConvertToPdfAsync(DocumentType.Csv, path), Times.Once);
            _navigationServiceMock.Verify(
                s => s.PushAsync("PdfReaderPage", null),
                Times.Once);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task NavigateToPdfReader_TextNavigatesWithPath()
    {
        var path = CreateTempFileWithContent(".txt", "archivo de texto plano");
        try
        {
            _filePickerServiceMock.Setup(s => s.PickDocumentAsync(It.IsAny<string>())).ReturnsAsync(path);

            var vm = CreateSut();
            await vm.NavigateToPdfReaderCommand.ExecuteAsync(null);

            _navigationServiceMock.Verify(s => s.PushAsync("TextReaderPage", path), Times.Once);
            _documentPdfConverterMock.Verify(s => s.ConvertToPdfAsync(It.IsAny<DocumentType>(), It.IsAny<string>()), Times.Never);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData(DocumentType.Doc)]
    [InlineData(DocumentType.Xls)]
    public async Task NavigateToPdfReader_LegacyOfficeConvertsAndNavigatesWithStream(DocumentType documentType)
    {
        var extension = documentType == DocumentType.Doc ? ".doc" : ".xls";
        var path = CreateTempFileWithExtension(extension, new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0xC1, 0xD1 });
        using var converted = new MemoryStream(new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D });
        try
        {
            _filePickerServiceMock.Setup(s => s.PickDocumentAsync(It.IsAny<string>())).ReturnsAsync(path);
            _documentPdfConverterMock
                .Setup(s => s.ConvertToPdfAsync(documentType, path))
                .ReturnsAsync(converted);

            var vm = CreateSut();
            await vm.NavigateToPdfReaderCommand.ExecuteAsync(null);

            _documentPdfConverterMock.Verify(s => s.ConvertToPdfAsync(documentType, path), Times.Once);
            _navigationServiceMock.Verify(
                s => s.PushAsync("PdfReaderPage", null),
                Times.Once);
        }
        finally
        {
            File.Delete(path);
        }
    }
}