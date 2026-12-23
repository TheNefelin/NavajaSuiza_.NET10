using Moq;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;
using NavajaSuiza.Core.Services;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza.Test;

public class TotpHubViewModelTests
{
    private sealed class FakeRepository : ITotpAccountRepository
    {
        public List<TotpAccount> Accounts { get; } = [];

        public Task<List<TotpAccount>> GetAllAsync() => Task.FromResult(Accounts.ToList());

        public Task<bool> AddAsync(TotpAccount account)
        {
            if (Accounts.Any(a => a.Secret == account.Secret))
                return Task.FromResult(false);

            Accounts.Add(account);
            return Task.FromResult(true);
        }

        public Task<bool> UpdateAsync(TotpAccount original, TotpAccount updated)
        {
            var index = Accounts.FindIndex(a => a.Secret == original.Secret);
            if (index < 0)
                return Task.FromResult(false);

            Accounts[index] = updated;
            return Task.FromResult(true);
        }

        public Task DeleteAsync(TotpAccount account)
        {
            Accounts.Remove(account);
            return Task.CompletedTask;
        }
    }

    private readonly FakeRepository _repository = new();
    private readonly Mock<INavigationService> _navigationMock = new();

    private TotpHubViewModel CreateSut() => new(_repository, _navigationMock.Object);

    private static TotpAccount Account(string issuer = "GitHub", string secret = "JBSWY3DPEHPK3PXP") => new()
    {
        Issuer = issuer,
        AccountName = "dev@example.com",
        Secret = secret
    };

    [Fact]
    public async Task AddAccount_NavigatesToEditor()
    {
        await CreateSut().AddAccountCommand.ExecuteAsync(null);

        _navigationMock.Verify(n => n.PushAsync("TotpEditorPage", null), Times.Once);
    }

    [Fact]
    public async Task ShowCodes_NavigatesToList()
    {
        await CreateSut().ShowCodesCommand.ExecuteAsync(null);

        _navigationMock.Verify(n => n.PushAsync("TotpListPage", null), Times.Once);
    }

    [Fact]
    public async Task CreateBackup_WithAccounts_CanBeRestored()
    {
        _repository.Accounts.Add(Account());

        var backup = await CreateSut().CreateBackupAsync("clave-segura");

        Assert.NotNull(backup);
        Assert.True(TotpBackup.TryDecrypt(backup!, "clave-segura", out var restored));
        Assert.Single(restored);
    }

    [Fact]
    public async Task CreateBackup_WithoutAccounts_ReturnsNull()
    {
        Assert.Null(await CreateSut().CreateBackupAsync("clave-segura"));
    }

    [Fact]
    public async Task ImportAsync_RestoresAccounts()
    {
        var backup = TotpBackup.Encrypt(new[] { Account(), Account("Zoho", "MZXW6YTBOI======") }, "clave-segura");

        var added = await CreateSut().ImportAsync(backup, "clave-segura");

        Assert.Equal(2, added);
        Assert.Equal(2, _repository.Accounts.Count);
    }

    [Fact]
    public async Task ImportAsync_WithWrongPassword_ReturnsMinusOne()
    {
        var backup = TotpBackup.Encrypt(new[] { Account() }, "clave-segura");

        Assert.Equal(-1, await CreateSut().ImportAsync(backup, "otra"));
        Assert.Empty(_repository.Accounts);
    }
}
