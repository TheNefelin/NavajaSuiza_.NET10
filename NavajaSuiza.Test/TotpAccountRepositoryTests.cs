using System.Security.Cryptography;
using JsonException = System.Text.Json.JsonException;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;
using NavajaSuiza.Core.Services;

namespace NavajaSuiza.Test;

public class TotpAccountRepositoryTests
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

    private TotpAccountRepository CreateSut() => new(_storage);

    private static TotpAccount Account(string issuer = "GitHub", string account = "dev@example.com", string secret = "JBSWY3DPEHPK3PXP") => new()
    {
        Issuer = issuer,
        AccountName = account,
        Secret = secret
    };

    private async Task StoreAsLegacyEncryptedAsync(byte[] key)
    {
        var json = await _storage.GetAsync(TotpAccountRepository.StorageKey)
            ?? throw new InvalidOperationException("No hay JSON para cifrar en la prueba.");
        var plain = System.Text.Encoding.UTF8.GetBytes(json);
        var nonce = RandomNumberGenerator.GetBytes(12);
        var encrypted = new byte[plain.Length + 16];
        using var aes = new AesGcm(key, 16);
        aes.Encrypt(nonce, plain, encrypted.AsSpan(0, plain.Length), encrypted.AsSpan(plain.Length));

        var payload = new byte[nonce.Length + encrypted.Length];
        Buffer.BlockCopy(nonce, 0, payload, 0, nonce.Length);
        Buffer.BlockCopy(encrypted, 0, payload, nonce.Length, encrypted.Length);
        await _storage.SetAsync(TotpAccountRepository.StorageKey,
            TotpAccountRepository.EncryptedPrefix + Convert.ToBase64String(payload));
    }

    [Fact]
    public async Task GetAll_WhenEmpty_ReturnsEmpty()
    {
        var sut = CreateSut();

        Assert.Empty(await sut.GetAllAsync());
    }

    [Fact]
    public async Task Add_ThenGetAll_ReturnsAccount()
    {
        var sut = CreateSut();

        await sut.AddAsync(Account());

        var saved = Assert.Single(await sut.GetAllAsync());
        Assert.Equal("GitHub", saved.Issuer);
        Assert.Equal("dev@example.com", saved.AccountName);
        Assert.Equal("JBSWY3DPEHPK3PXP", saved.Secret);
    }

    [Fact]
    public async Task Add_WhenSessionIsLocked_AllowsNewAccountWithoutUnlocking()
    {
        await CreateSut().AddAsync(Account());
        var lockService = new FakeAppLockService();
        var sut = new TotpAccountRepository(_storage, lockService);

        Assert.True(await sut.AddAsync(Account("Zoho", "otro@example.com", "MZXW6YTBOI======")));
        Assert.False(lockService.IsUnlocked);

        lockService.Unlock();
        Assert.Equal(2, (await sut.GetAllAsync()).Count);
    }

    [Fact]
    public async Task Add_Twice_KeepsBoth()
    {
        var sut = CreateSut();

        await sut.AddAsync(Account());
        await sut.AddAsync(Account("Zoho", "otro@example.com", "MZXW6YTBOI======"));

        Assert.Equal(2, (await sut.GetAllAsync()).Count);
    }

    [Fact]
    public async Task Delete_RemovesOnlyThatAccount()
    {
        var sut = CreateSut();
        var first = Account();
        await sut.AddAsync(first);
        await sut.AddAsync(Account("Zoho", "otro@example.com", "MZXW6YTBOI======"));

        await sut.DeleteAsync(first);

        var remaining = Assert.Single(await sut.GetAllAsync());
        Assert.Equal("Zoho", remaining.Issuer);
    }

    [Fact]
    public async Task Add_SameSecretTwice_KeepsOne()
    {
        var sut = CreateSut();

        Assert.True(await sut.AddAsync(Account()));
        Assert.False(await sut.AddAsync(Account("Otro", "otro@example.com")));

        Assert.Single(await sut.GetAllAsync());
    }

    [Fact]
    public async Task Add_SameSecretInDifferentCase_KeepsOne()
    {
        var sut = CreateSut();

        Assert.True(await sut.AddAsync(Account(secret: "jbswy3dpehpk3pxp")));
        Assert.False(await sut.AddAsync(Account("Otro", "otro@example.com", "JBSWY3DPEHPK3PXP")));

        Assert.Single(await sut.GetAllAsync());
    }

    [Fact]
    public async Task ContainsSecret_WithoutUnlockedSession_DetectsExistingSecret()
    {
        var sut = CreateSut();
        await sut.AddAsync(Account());
        var lockedSut = new TotpAccountRepository(_storage, new FakeAppLockService());

        Assert.True(await lockedSut.ContainsSecretAsync("jbswy3dpehpk3pxp"));
        Assert.False(await lockedSut.ContainsSecretAsync("MZXW6YTBOI======"));
    }

    [Fact]
    public async Task ContainsSecret_WithLegacyEncryptedPayload_ReturnsFalse()
    {
        var sut = CreateSut();
        await sut.AddAsync(Account());
        await StoreAsLegacyEncryptedAsync(RandomNumberGenerator.GetBytes(32));

        Assert.False(await sut.ContainsSecretAsync("JBSWY3DPEHPK3PXP"));
    }

    [Fact]
    public async Task ContainsSecret_WithCorruptedJson_ReturnsFalse()
    {
        await _storage.SetAsync(TotpAccountRepository.StorageKey, "{esto no es json");

        Assert.False(await CreateSut().ContainsSecretAsync("JBSWY3DPEHPK3PXP"));
    }

    [Fact]
    public async Task Update_WhenSecretBelongsToAnotherAccountInDifferentCase_ReturnsFalse()
    {
        var sut = CreateSut();
        var original = Account();
        var other = Account("Zoho", "otro@example.com", "MZXW6YTBOI======");
        await sut.AddAsync(original);
        await sut.AddAsync(other);

        Assert.False(await sut.UpdateAsync(original, original with { Secret = "mzxw6ytboi======" }));
    }

    [Fact]
    public async Task Delete_WithDifferentCase_RemovesAccount()
    {
        var sut = CreateSut();
        await sut.AddAsync(Account());

        await sut.DeleteAsync(Account(secret: "jbswy3dpehpk3pxp"));

        Assert.Empty(await sut.GetAllAsync());
    }

    [Fact]
    public async Task Accounts_AreStoredUnderTheSecureKey()
    {
        var sut = CreateSut();

        await sut.AddAsync(Account());

        Assert.True(_storage.Values.ContainsKey(TotpAccountRepository.StorageKey));
    }

    [Fact]
    public async Task Add_WhenStorageDoesNotPersist_Throws()
    {
        var sut = new TotpAccountRepository(new SilentFailSecureStorage());

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.AddAsync(Account()));
    }

    private sealed class SilentFailSecureStorage : ISecureStorageService
    {
        public Task<string?> GetAsync(string key) => Task.FromResult<string?>(null);

        public Task SetAsync(string key, string value) => Task.CompletedTask;

        public bool Remove(string key) => true;
    }

    [Fact]
    public async Task Update_ReplacesAccount()
    {
        var sut = CreateSut();
        var original = Account();
        await sut.AddAsync(original);

        Assert.True(await sut.UpdateAsync(original, original with { Issuer = "GitHub Editado" }));

        var stored = Assert.Single(await sut.GetAllAsync());
        Assert.Equal("GitHub Editado", stored.Issuer);
    }

    [Fact]
    public async Task Update_WhenMissing_ReturnsFalse()
    {
        var sut = CreateSut();

        Assert.False(await sut.UpdateAsync(Account(), Account()));
    }

    [Fact]
    public async Task GetAll_WithCorruptedJson_Throws()
    {
        await _storage.SetAsync(TotpAccountRepository.StorageKey, "{esto no es json");
        var sut = CreateSut();

        await Assert.ThrowsAsync<JsonException>(() => sut.GetAllAsync());
    }

    [Fact]
    public async Task Add_WithAuthenticatedSession_StoresInSecureStorageWithoutFactorEncryption()
    {
        var lockService = new FakeAppLockService { DataKey = RandomNumberGenerator.GetBytes(32) };
        var sut = new TotpAccountRepository(_storage, lockService);

        await sut.AddAsync(Account());

        var raw = await _storage.GetAsync(TotpAccountRepository.StorageKey);
        Assert.NotNull(raw);
        Assert.False(raw.StartsWith(TotpAccountRepository.EncryptedPrefix, StringComparison.Ordinal));

        var stored = Assert.Single(await sut.GetAllAsync());
        Assert.Equal("GitHub", stored.Issuer);
    }

    [Fact]
    public async Task GetAll_WithLegacyEncryptedPayload_WithoutDataKey_Throws()
    {
        var key = RandomNumberGenerator.GetBytes(32);
        var sut = CreateSut();
        await sut.AddAsync(Account());
        await StoreAsLegacyEncryptedAsync(key);

        var sutBlocked = CreateSut();
        await Assert.ThrowsAsync<InvalidOperationException>(() => sutBlocked.GetAllAsync());
    }

    [Fact]
    public async Task GetAll_WithLegacyPlaintextAndConfiguredPinWithoutSession_Throws()
    {
        var sut = CreateSut();
        await sut.AddAsync(Account());

        // PIN configurado pero sesión bloqueada y repositorio aún en texto plano.
        var lockService = new FakeAppLockService();
        var sutBlocked = new TotpAccountRepository(_storage, lockService);
        await Assert.ThrowsAsync<InvalidOperationException>(() => sutBlocked.GetAllAsync());
    }

    [Fact]
    public async Task GetAll_WithLegacyEncryptedPayload_MigratesToSecureStorage()
    {
        var dataKey = RandomNumberGenerator.GetBytes(32);
        var lockService = new FakeAppLockService { DataKey = dataKey };
        var sut = new TotpAccountRepository(_storage, lockService);
        await sut.AddAsync(Account());
        await StoreAsLegacyEncryptedAsync(dataKey);

        var stored = Assert.Single(await sut.GetAllAsync());

        Assert.Equal("GitHub", stored.Issuer);
        Assert.Null(lockService.DataKey);
        var raw = await _storage.GetAsync(TotpAccountRepository.StorageKey);
        Assert.DoesNotContain(TotpAccountRepository.EncryptedPrefix, raw ?? string.Empty);
    }

    [Fact]
    public async Task MigrateLegacyEncryption_WithoutDataKey_DoesNotOverwriteLegacyPayload()
    {
        var sut = CreateSut();
        await sut.AddAsync(Account());
        await StoreAsLegacyEncryptedAsync(RandomNumberGenerator.GetBytes(32));
        var original = await _storage.GetAsync(TotpAccountRepository.StorageKey);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.MigrateLegacyEncryptionAsync(null));

        Assert.Equal(original, await _storage.GetAsync(TotpAccountRepository.StorageKey));
    }
}
