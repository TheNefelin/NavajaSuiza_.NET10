using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;
using NavajaSuiza.Core.Services;

namespace NavajaSuiza.Test;

public class AppLockServiceTests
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
    private DateTimeOffset _now = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);

    private AppLockService CreateSut(IKeystoreKeyCipher? keystore = null) =>
        new(_storage, () => _now, keystore ?? new FakeKeystoreKeyCipher());

    private sealed class FailingKeystoreKeyCipher : IKeystoreKeyCipher
    {
        public Task<bool> IsAvailableAsync() => Task.FromResult(false);
        public Task<string?> WrapAsync(byte[] key) => Task.FromResult<string?>(null);
        public Task<byte[]?> UnwrapAsync(string payload) => Task.FromResult<byte[]?>(null);
    }

    [Fact]
    public async Task Verify_WithoutPin_Fails()
    {
        var sut = CreateSut();

        Assert.False(await sut.IsPinSetAsync());
        Assert.Equal(PinVerifyResult.Failed, await sut.VerifyPinAsync("1234"));
    }

    [Fact]
    public async Task SetPin_ThenCorrectPin_Succeeds()
    {
        var sut = CreateSut();
        await sut.SetPinAsync("1234");

        Assert.True(await sut.IsPinSetAsync());
        Assert.Equal(PinVerifyResult.Success, await sut.VerifyPinAsync("1234"));
        Assert.True(sut.IsUnlocked);
    }

    [Fact]
    public async Task SetPinThenVerify_LoadsDataKey()
    {
        var sut = CreateSut();
        await sut.SetPinAsync("1234");

        Assert.True(await sut.VerifyPinAsync("1234") == PinVerifyResult.Success);
        Assert.NotNull(sut.DataKey);
        Assert.Equal(32, sut.DataKey!.Length);
    }

    [Fact]
    public async Task Lock_ClearsDataKey()
    {
        var sut = CreateSut();
        await sut.SetPinAsync("1234");
        await sut.VerifyPinAsync("1234");
        Assert.NotNull(sut.DataKey);

        sut.Lock();

        Assert.Null(sut.DataKey);
        Assert.False(sut.IsUnlocked);
    }

    [Fact]
    public async Task Verify_WrongPin_FailsAndKeepsLocked()
    {
        var sut = CreateSut();
        await sut.SetPinAsync("1234");
        sut.Lock();

        Assert.Equal(PinVerifyResult.Failed, await sut.VerifyPinAsync("0000"));
        Assert.False(sut.IsUnlocked);
    }

    [Fact]
    public async Task Verify_ThreeFailures_LocksOut()
    {
        var sut = CreateSut();
        await sut.SetPinAsync("1234");

        await sut.VerifyPinAsync("0000");   // sin retraso
        await sut.VerifyPinAsync("0000");   // 30 s
        await sut.VerifyPinAsync("0000");   // 5 min

        Assert.Equal(PinVerifyResult.LockedOut, await sut.VerifyPinAsync("1234"));
        Assert.True(await sut.GetRemainingLockoutAsync() > TimeSpan.Zero);
    }

    [Fact]
    public async Task Verify_AfterLockoutExpires_Succeeds()
    {
        var sut = CreateSut();
        await sut.SetPinAsync("1234");

        await sut.VerifyPinAsync("0000");
        await sut.VerifyPinAsync("0000");
        await sut.VerifyPinAsync("0000");

        _now = _now.AddHours(2);

        Assert.Equal(PinVerifyResult.Success, await sut.VerifyPinAsync("1234"));
    }

    [Fact]
    public async Task Lockout_IsPersistedAcrossInstances()
    {
        var first = CreateSut();
        await first.SetPinAsync("1234");
        await first.VerifyPinAsync("0000");
        await first.VerifyPinAsync("0000");
        await first.VerifyPinAsync("0000");

        // Nueva instancia (reinicio de app): el bloqueo sigue vigente.
        var second = CreateSut();

        Assert.Equal(PinVerifyResult.LockedOut, await second.VerifyPinAsync("1234"));
    }

    [Fact]
    public async Task RemovePin_ClearsState()
    {
        var sut = CreateSut();
        await sut.SetPinAsync("1234");

        await sut.RemovePinAsync();

        Assert.False(await sut.IsPinSetAsync());
        Assert.False(sut.IsUnlocked);
        Assert.Equal(TimeSpan.Zero, await sut.GetRemainingLockoutAsync());
    }

    [Fact]
    public async Task EnableBiometric_WhenKeystoreFails_DoesNotStorePlaintextKey()
    {
        var sut = CreateSut(new FailingKeystoreKeyCipher());

        var dataKey = await sut.SetBiometricEnabledAsync(true);

        Assert.Null(dataKey);
        Assert.False(await sut.IsBiometricEnabledAsync());
        Assert.False(_storage.Values.ContainsKey("totp_dek_bio"));
        Assert.False(_storage.Values.ContainsKey("app_lock_biometric_enabled"));
    }

    [Fact]
    public async Task Biometric_IsPersistedAndLocksSession()
    {
        var sut = CreateSut();
        Assert.False(await sut.IsBiometricEnabledAsync());

        await sut.SetBiometricEnabledAsync(true);
        Assert.True(await sut.IsBiometricEnabledAsync());
        Assert.False(sut.IsUnlocked);

        var reloaded = CreateSut();
        Assert.True(await reloaded.IsBiometricEnabledAsync());
    }

    [Fact]
    public async Task RemovePin_KeepsBiometricEnabled()
    {
        var sut = CreateSut();
        await sut.SetBiometricEnabledAsync(true);
        await sut.SetPinAsync("1234");

        await sut.RemovePinAsync();

        Assert.False(await sut.IsPinSetAsync());
        Assert.True(await sut.IsBiometricEnabledAsync());
    }

    [Fact]
    public async Task DisableBiometric_ClearsFlag()
    {
        var sut = CreateSut();
        await sut.SetBiometricEnabledAsync(true);
        sut.Unlock();

        await sut.SetBiometricEnabledAsync(false);

        Assert.False(await sut.IsBiometricEnabledAsync());
        Assert.False(sut.IsUnlocked);
    }
}
