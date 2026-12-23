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
    public void Initialize_WithParameter_OnlyPrefillsSecret()
    {
        _navigationMock
            .Setup(n => n.TakeNavigationParameter())
            .Returns(new TotpAccount { Issuer = "GitHub", AccountName = "dev", Secret = "JBSWY3DPEHPK3PXP" });

        var sut = CreateSut();
        sut.Initialize();

        // Servicio y cuenta los escribe el usuario; solo llega el secreto, bloqueado.
        Assert.Equal(string.Empty, sut.Issuer);
        Assert.Equal(string.Empty, sut.AccountName);
        Assert.Equal("JBSWY3DPEHPK3PXP", sut.Secret);
        Assert.True(sut.IsLocked);
    }

    [Fact]
    public void Initialize_WithParameter_LocksFields()
    {
        _navigationMock
            .Setup(n => n.TakeNavigationParameter())
            .Returns(new TotpAccount { Secret = "JBSWY3DPEHPK3PXP" });
        var sut = CreateSut();

        sut.Initialize();

        Assert.True(sut.IsLocked);
    }

    [Fact]
    public async Task Save_AfterScan_PreservesAlgorithmFromQr()
    {
        _navigationMock
            .Setup(n => n.TakeNavigationParameter())
            .Returns(new TotpAccount
            {
                Secret = "JBSWY3DPEHPK3PXP",
                Algorithm = TotpAlgorithm.Sha256,
                Digits = 8,
                Period = 60
            });
        _repositoryMock.Setup(r => r.AddAsync(It.IsAny<TotpAccount>())).ReturnsAsync(true);
        var sut = CreateSut();
        sut.Initialize();

        await sut.SaveCommand.ExecuteAsync(null);

        _repositoryMock.Verify(r => r.AddAsync(It.Is<TotpAccount>(a =>
            a.Algorithm == TotpAlgorithm.Sha256 && a.Digits == 8 && a.Period == 60)), Times.Once);
    }

    [Fact]
    public async Task Save_WhenEditing_UpdatesInsteadOfAdding()
    {
        var original = new TotpAccount { Issuer = "GitHub", Secret = "JBSWY3DPEHPK3PXP" };
        _navigationMock
            .Setup(n => n.TakeNavigationParameter())
            .Returns(new TotpEditorRequest(original, IsEdit: true));
        _repositoryMock
            .Setup(r => r.UpdateAsync(It.IsAny<TotpAccount>(), It.IsAny<TotpAccount>()))
            .ReturnsAsync(true);
        var sut = CreateSut();
        sut.Initialize();
        sut.Issuer = "GitHub Editado";

        Assert.True(sut.IsLocked);   // el secreto no se edita

        await sut.SaveCommand.ExecuteAsync(null);

        _repositoryMock.Verify(
            r => r.UpdateAsync(original, It.Is<TotpAccount>(a => a.Issuer == "GitHub Editado")), Times.Once);
        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<TotpAccount>()), Times.Never);
        _navigationMock.Verify(n => n.PopAsync(), Times.Once);
    }

    [Fact]
    public void Initialize_WithoutParameter_LeavesEmpty()
    {
        _navigationMock.Setup(n => n.TakeNavigationParameter()).Returns((object?)null);
        var sut = CreateSut();

        sut.Initialize();

        Assert.Equal(string.Empty, sut.Issuer);
        Assert.Equal(string.Empty, sut.Secret);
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
    public void RefreshPreview_WithValidSecret_ShowsPreview()
    {
        var sut = CreateSut();
        sut.Secret = "JBSWY3DPEHPK3PXP";

        sut.RefreshPreview();

        Assert.Equal(6, sut.PreviewCode.Length);
        Assert.InRange(sut.SecondsRemaining, 1, 30);
        Assert.InRange(sut.PreviewProgress, 0, 1);
    }
}
