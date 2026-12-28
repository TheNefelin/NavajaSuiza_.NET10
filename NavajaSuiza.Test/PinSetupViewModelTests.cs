using Microsoft.Extensions.Logging;
using Moq;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;
using NavajaSuiza.Core.Services;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza.Test;

public class PinSetupViewModelTests
{
    private sealed class FakeSecureStorage : ISecureStorageService
    {
        public Dictionary<string, string> Values { get; } = [];

        public Task<string?> GetAsync(string key) =>
            Task.FromResult(Values.TryGetValue(key, out var value) ? value : null);

        public Task SetAsync(string key, string value)
        {
            Values[key] = value;
            return Task.CompletedTask;
        }

        public bool Remove(string key) => Values.Remove(key);
    }

    private readonly FakeSecureStorage _storage = new();
    private readonly AppLockService _lockService;
    private readonly FakeKeystoreKeyCipher _keystore = new();
    private readonly Mock<IBiometricService> _biometricMock = new();
    private readonly Mock<INavigationService> _navigationMock = new();
    private readonly Mock<ILanguageService> _languageMock = new();
    private readonly Mock<ILogger<PinSetupViewModel>> _loggerMock = new();

    public PinSetupViewModelTests()
    {
        _lockService = new AppLockService(_storage, null, _keystore);
        _languageMock.Setup(x => x.GetString(It.IsAny<string>())).Returns((string key) => key);
        _biometricMock.Setup(x => x.IsBiometricHardwarePresentAsync()).ReturnsAsync(true);
        _biometricMock.Setup(x => x.IsBiometricAvailableAsync()).ReturnsAsync(true);
        _navigationMock.Setup(x => x.DisplayAlertConfirmAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(true);
    }

    private PinSetupViewModel CreateSut() =>
        new(_loggerMock.Object, _lockService, _biometricMock.Object, _navigationMock.Object, _languageMock.Object, new NullTotpRepository());

    [Fact]
    public async Task SaveCommand_AcceptsFourDigitPinWithLeadingZero()
    {
        var sut = CreateSut();
        sut.Pin = "0123";
        sut.ConfirmPin = "0123";

        await sut.SaveCommand.ExecuteAsync(null);

        Assert.Equal(PinVerifyResult.Success, await _lockService.VerifyPinAsync("0123"));
    }

    [Fact]
    public async Task SaveCommand_WhenSessionLocked_DoesNotReplacePin()
    {
        await _lockService.SetPinAsync("1234");
        _lockService.Lock();
        var sut = CreateSut();
        sut.Pin = "9999";
        sut.ConfirmPin = "9999";

        await sut.SaveCommand.ExecuteAsync(null);

        Assert.Equal(PinVerifyResult.Failed, await _lockService.VerifyPinAsync("9999"));
        Assert.True(await _lockService.IsPinSetAsync());
    }

    [Fact]
    public async Task RemoveCommand_WhenSessionLocked_DoesNotRemovePin()
    {
        await _lockService.SetPinAsync("1234");
        _lockService.Lock();
        var sut = CreateSut();

        await sut.RemoveCommand.ExecuteAsync(null);

        Assert.True(await _lockService.IsPinSetAsync());
    }

    [Fact]
    public async Task Initialize_WhenBiometricHardwareIsAbsent_HidesAndDisablesToggle()
    {
        _biometricMock.Setup(x => x.IsBiometricHardwarePresentAsync()).ReturnsAsync(false);
        var sut = CreateSut();

        await sut.InitializeAsync();

        Assert.False(sut.ShowBiometricOption);
        Assert.False(sut.CanToggleBiometric);
        Assert.False(sut.IsBiometricEnabled);
    }

    [Fact]
    public async Task Initialize_WhenHardwareExistsButNothingIsEnrolled_ShowsDisabledToggle()
    {
        _biometricMock.Setup(x => x.IsBiometricAvailableAsync()).ReturnsAsync(false);
        var sut = CreateSut();

        await sut.InitializeAsync();

        Assert.True(sut.HasBiometricHardware);
        Assert.True(sut.ShowBiometricOption);
        Assert.False(sut.CanToggleBiometric);
    }

    [Fact]
    public async Task Initialize_WhenBiometricIsAvailable_EnablesToggleIndependentlyOfPin()
    {
        await _lockService.SetPinAsync("1234");
        Assert.Equal(PinVerifyResult.Success, await _lockService.VerifyPinAsync("1234"));
        var sut = CreateSut();

        await sut.InitializeAsync();

        Assert.True(sut.HasPin);
        Assert.True(sut.ShowBiometricOption);
        Assert.True(sut.CanToggleBiometric);
    }

    [Fact]
    public async Task SetBiometricAsync_WhenPinExistsAndSessionAuthenticated_EnablesBiometricToo()
    {
        await _lockService.SetPinAsync("1234");
        await _lockService.VerifyPinAsync("1234");
        var sut = CreateSut();

        await sut.SetBiometricAsync(true);

        Assert.True(await _lockService.IsPinSetAsync());
        Assert.True(await _lockService.IsBiometricEnabledAsync());
        Assert.Null(_keystore.LastPromptTitle);
    }

    [Fact]
    public async Task SetBiometricAsync_WhenNoFactors_PersistsAccessFactorWithoutKeystorePrompt()
    {
        var sut = CreateSut();

        await sut.SetBiometricAsync(true);

        Assert.True(await _lockService.IsBiometricEnabledAsync());
        Assert.True(sut.IsBiometricEnabled);
        Assert.Null(_keystore.LastPromptTitle);
    }

    [Fact]
    public async Task SetBiometricAsync_WhenHardwareExists_PersistsBiometricIndependentlyOfPin()
    {
        var sut = CreateSut();
        await sut.InitializeAsync();

        Assert.True(sut.CanToggleBiometric);
        await sut.SetBiometricAsync(true);

        Assert.True(await _lockService.IsBiometricEnabledAsync());
        Assert.True(sut.IsBiometricEnabled);
        Assert.Null(_keystore.LastPromptTitle);
    }



    [Fact]
    public async Task SetBiometricAsync_WhenSessionLockedByPin_DoesNotAuthenticate()
    {
        await _lockService.SetPinAsync("1234");
        _lockService.Lock();
        var sut = CreateSut();

        await sut.SetBiometricAsync(true);

        Assert.False(await _lockService.IsBiometricEnabledAsync());
        Assert.Null(_keystore.LastPromptTitle);
    }

    [Fact]
    public async Task SetBiometricAsync_CanDisableWhenEnrollmentWasRemoved()
    {
        await _lockService.SetBiometricEnabledAsync(true);
        _biometricMock.Setup(x => x.IsBiometricAvailableAsync()).ReturnsAsync(false);
        var sut = CreateSut();

        await sut.SetBiometricAsync(false);

        Assert.False(await _lockService.IsBiometricEnabledAsync());
    }
}
