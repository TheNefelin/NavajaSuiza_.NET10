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
}
