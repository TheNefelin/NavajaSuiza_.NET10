using Microsoft.Extensions.Logging;
using Moq;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;
using NavajaSuiza.Core.Services;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza.Test;

public class TotpViewModelTests
{
    private sealed class FakeRepository : ITotpAccountRepository
    {
        public List<TotpAccount> Accounts { get; } = [];

        public Task<List<TotpAccount>> GetAllAsync() => Task.FromResult(Accounts.ToList());

        public Task<bool> ContainsSecretAsync(string secret) =>
            Task.FromResult(Accounts.Any(a => a.Secret == secret));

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

        public Task MigrateLegacyEncryptionAsync(byte[]? dataKey) => Task.CompletedTask;
    }

    private readonly FakeRepository _repository = new();
    private readonly Mock<INavigationService> _navigationMock = new();
    private readonly Mock<ILanguageService> _languageMock = new();
    private readonly Mock<ILogger<TotpViewModel>> _loggerMock = new();

    private TotpViewModel CreateSut()
    {
        _languageMock.Setup(s => s.GetString(It.IsAny<string>())).Returns("msg");
        return new TotpViewModel(_repository, _navigationMock.Object, _languageMock.Object, _loggerMock.Object);
    }

    private static TotpAccount Account(string issuer = "GitHub") => new()
    {
        Issuer = issuer,
        AccountName = "dev@example.com",
        Secret = "JBSWY3DPEHPK3PXP"
    };

    [Fact]
    public async Task AddAsync_SecretThatDecodesToNothing_AlertsAndDoesNotSave()
    {
        var sut = CreateSut();
        try
        {
            await sut.OnAppearingAsync();

            await sut.AddAsync("Zoho", "yo@example.com", "A");

            Assert.Empty(_repository.Accounts);
            _navigationMock.Verify(
                n => n.DisplayAlertAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
                Times.Once);
        }
        finally
        {
            sut.Refresh();
        }
    }

    [Fact]
    public async Task OnAppearing_WithBrokenAccount_StillLoadsTheValidOnes()
    {
        _repository.Accounts.Add(new TotpAccount { Issuer = "Roto", Secret = "A" });
        _repository.Accounts.Add(Account());
        var sut = CreateSut();
        try
        {
            await sut.OnAppearingAsync();

            Assert.Equal(2, sut.Accounts.Count);
            Assert.Equal("------", sut.Accounts[0].Code);
            Assert.Equal(6, sut.Accounts[1].Code.Length);
            Assert.InRange(sut.Accounts[1].Progress, 0, 1);
        }
        finally
        {
            sut.Refresh();
        }
    }

    [Fact]
    public async Task OnAppearing_LoadsAccountsAndGeneratesCodes()
    {
        _repository.Accounts.Add(Account());
        var sut = CreateSut();
        try
        {
            await sut.OnAppearingAsync();

            var item = Assert.Single(sut.Accounts);
            Assert.True(sut.HasAccounts);
            Assert.Equal(6, item.Code.Length);
            Assert.InRange(item.SecondsRemaining, 1, 30);
        }
        finally
        {
            sut.Refresh();
        }
    }

    [Fact]
    public async Task ClearSensitiveData_RemovesVisibleCodesAndAccounts()
    {
        _repository.Accounts.Add(Account());
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        sut.ClearSensitiveData();

        Assert.Empty(sut.Accounts);
        Assert.False(sut.HasAccounts);
        Assert.Null(sut.CreateBackup("clave-segura"));
    }

    [Fact]
    public async Task CreateBackup_WithAccounts_CanBeRestored()
    {
        _repository.Accounts.Add(Account());
        var sut = CreateSut();
        await sut.OnAppearingAsync();

        var backup = sut.CreateBackup("clave-segura");

        Assert.NotNull(backup);
        Assert.True(TotpBackup.TryDecrypt(backup!, "clave-segura", out var restored));
        Assert.Single(restored);
    }

    [Fact]
    public void CreateBackup_WithoutAccounts_ReturnsNull()
    {
        Assert.Null(CreateSut().CreateBackup("clave-segura"));
    }

    [Fact]
    public async Task ImportAsync_RestoresAccounts()
    {
        var backup = TotpBackup.Encrypt(
            new[] { Account(), new TotpAccount { Issuer = "Zoho", Secret = "MZXW6YTBOI======" } },
            "clave-segura");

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

    [Fact]
    public async Task AddAsync_Duplicate_AlertsAndDoesNotDuplicate()
    {
        _repository.Accounts.Add(Account());
        var sut = CreateSut();
        try
        {
            await sut.OnAppearingAsync();

            await sut.AddAsync(Account());

            Assert.Single(_repository.Accounts);
            Assert.Single(sut.Accounts);
            _navigationMock.Verify(
                n => n.DisplayAlertAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
                Times.Once);
        }
        finally
        {
            sut.Refresh();
        }
    }

    [Fact]
    public async Task AddAsync_ValidSecret_SavesAndReloads()
    {
        var sut = CreateSut();
        try
        {
            await sut.OnAppearingAsync();

            await sut.AddAsync("Zoho", "yo@example.com", "JBSWY3DPEHPK3PXP");

            Assert.Single(_repository.Accounts);
            Assert.Single(sut.Accounts);
            Assert.Equal("Zoho", _repository.Accounts[0].Issuer);
        }
        finally
        {
            sut.Refresh();
        }
    }

    [Fact]
    public async Task AddAsync_InvalidSecret_AlertsAndDoesNotSave()
    {
        var sut = CreateSut();
        try
        {
            await sut.OnAppearingAsync();

            await sut.AddAsync("Zoho", "yo@example.com", "MZXW6$TB");

            Assert.Empty(_repository.Accounts);
            _navigationMock.Verify(
                n => n.DisplayAlertAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
                Times.Once);
        }
        finally
        {
            sut.Refresh();
        }
    }

    [Fact]
    public async Task Edit_NavigatesToEditorWithRequest()
    {
        var sut = CreateSut();
        var item = new TotpAccountItem(Account());

        await sut.EditCommand.ExecuteAsync(item);

        _navigationMock.Verify(
            n => n.PushAsync("TotpEditorPage", It.Is<TotpEditorRequest>(r => r.IsEdit && r.Account.Issuer == "GitHub")),
            Times.Once);
    }

    [Fact]
    public async Task Delete_WhenConfirmed_RemovesAccount()
    {
        _repository.Accounts.Add(Account());
        _navigationMock
            .Setup(n => n.DisplayAlertConfirmAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(true);

        var sut = CreateSut();
        try
        {
            await sut.OnAppearingAsync();
            var item = sut.Accounts[0];

            await sut.DeleteCommand.ExecuteAsync(item);

            Assert.Empty(_repository.Accounts);
            Assert.Empty(sut.Accounts);
            Assert.False(sut.HasAccounts);
        }
        finally
        {
            sut.Refresh();
        }
    }

    [Fact]
    public async Task Delete_WhenCancelled_KeepsAccount()
    {
        _repository.Accounts.Add(Account());
        _navigationMock
            .Setup(n => n.DisplayAlertConfirmAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(false);

        var sut = CreateSut();
        try
        {
            await sut.OnAppearingAsync();

            await sut.DeleteCommand.ExecuteAsync(sut.Accounts[0]);

            Assert.Single(_repository.Accounts);
        }
        finally
        {
            sut.Refresh();
        }
    }
}
