using System.IO.Compression;
using Microsoft.Extensions.Logging;
using Moq;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;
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

    private MenuViewModel CreateSut()
    {
        _languageServiceMock.Setup(s => s.GetString(It.IsAny<string>())).Returns(TestString);
        return new MenuViewModel(
            _navigationServiceMock.Object,
            _deviceStatusServiceMock.Object);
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

}