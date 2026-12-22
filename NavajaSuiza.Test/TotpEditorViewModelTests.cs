using Microsoft.Extensions.Logging;
using Moq;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza.Test;

public class TotpEditorViewModelTests
{
    private readonly Mock<ITotpAccountRepository> _repositoryMock = new();
    private readonly Mock<INavigationService> _navigationMock = new();
    private readonly Mock<ILanguageService> _languageMock = new();
    private readonly Mock<ILogger<TotpEditorViewModel>> _loggerMock = new();

    private TotpEditorViewModel CreateSut()
    {
        _languageMock.Setup(s => s.GetString(It.IsAny<string>())).Returns("msg");
        _navigationMock.Setup(n => n.PopAsync()).Returns(Task.CompletedTask);
        return new TotpEditorViewModel(
            _repositoryMock.Object,
            _navigationMock.Object,
            _languageMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Save_ValidSecret_AddsAndPops()
    {
        _repositoryMock.Setup(r => r.AddAsync(It.IsAny<TotpAccount>())).ReturnsAsync(true);
        var sut = CreateSut();
        sut.Issuer = "GitHub";
        sut.AccountName = "dev@example.com";
        sut.Secret = "JBSWY3DPEHPK3PXP";

        await sut.SaveCommand.ExecuteAsync(null);

        _repositoryMock.Verify(r => r.AddAsync(It.Is<TotpAccount>(a =>
            a.Issuer == "GitHub" && a.AccountName == "dev@example.com" && a.Secret == "JBSWY3DPEHPK3PXP")), Times.Once);
        _navigationMock.Verify(n => n.PopAsync(), Times.Once);
    }

    [Fact]
    public async Task Save_InvalidSecret_AlertsAndDoesNotSave()
    {
        var sut = CreateSut();
        sut.Secret = "MZXW6$TB";

        await sut.SaveCommand.ExecuteAsync(null);

        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<TotpAccount>()), Times.Never);
        _navigationMock.Verify(
            n => n.DisplayAlertAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task Save_Duplicate_AlertsAndDoesNotPop()
    {
        _repositoryMock.Setup(r => r.AddAsync(It.IsAny<TotpAccount>())).ReturnsAsync(false);
        var sut = CreateSut();
        sut.Secret = "JBSWY3DPEHPK3PXP";

        await sut.SaveCommand.ExecuteAsync(null);

        _navigationMock.Verify(
            n => n.DisplayAlertAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Once);
        _navigationMock.Verify(n => n.PopAsync(), Times.Never);
    }

    [Fact]
    public async Task Cancel_Pops()
    {
        var sut = CreateSut();

        await sut.CancelCommand.ExecuteAsync(null);

        _navigationMock.Verify(n => n.PopAsync(), Times.Once);
    }

    [Fact]
    public void OnAppearing_WithValidSecret_ShowsPreview()
    {
        var sut = CreateSut();
        sut.Secret = "JBSWY3DPEHPK3PXP";
        try
        {
            sut.OnAppearing();

            Assert.Equal(6, sut.PreviewCode.Length);
            Assert.InRange(sut.SecondsRemaining, 1, 30);
            Assert.InRange(sut.PreviewProgress, 0, 1);
        }
        finally
        {
            sut.OnDisappearing();
        }
    }
}
