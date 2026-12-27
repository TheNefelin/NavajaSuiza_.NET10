using NavajaSuiza.Core.Models;
using NavajaSuiza.Core.Services;

namespace NavajaSuiza.Test;

public class TotpBackupTests
{
    private static TotpAccount Account(string issuer) => new()
    {
        Issuer = issuer,
        AccountName = "dev@example.com",
        Secret = "JBSWY3DPEHPK3PXP",
        Digits = 6,
        Period = 30,
        Algorithm = TotpAlgorithm.Sha1
    };

    [Fact]
    public void EncryptThenDecrypt_RestoresAccounts()
    {
        var accounts = new[] { Account("GitHub"), Account("Zoho") };

        var encrypted = TotpBackup.Encrypt(accounts, "clave-segura");

        Assert.True(TotpBackup.TryDecrypt(encrypted, "clave-segura", out var restored));
        Assert.Equal(2, restored.Count);
        Assert.Equal("GitHub", restored[0].Issuer);
        Assert.Equal("JBSWY3DPEHPK3PXP", restored[0].Secret);
        Assert.Equal("Zoho", restored[1].Issuer);
    }

    [Fact]
    public void Decrypt_WithWrongPassword_Fails()
    {
        var encrypted = TotpBackup.Encrypt(new[] { Account("GitHub") }, "clave-segura");

        Assert.False(TotpBackup.TryDecrypt(encrypted, "otra-clave", out _));
    }

    [Fact]
    public void Decrypt_TamperedData_Fails()
    {
        var encrypted = TotpBackup.Encrypt(new[] { Account("GitHub") }, "clave-segura");
        encrypted[^1] ^= 0xFF;

        Assert.False(TotpBackup.TryDecrypt(encrypted, "clave-segura", out _));
    }

    [Fact]
    public void Decrypt_NotABackupFile_Fails()
    {
        Assert.False(TotpBackup.TryDecrypt("no es un respaldo"u8, "clave-segura", out _));
    }

    [Fact]
    public void Encrypt_UsesCurrentBackupVersion()
    {
        var encrypted = TotpBackup.Encrypt([Account("GitHub")], "clave-segura");

        Assert.Equal((byte)2, encrypted[4]);
    }

    [Fact]
    public void EncryptThenDecrypt_EmptyList_RestoresEmpty()
    {
        var encrypted = TotpBackup.Encrypt([], "clave-segura");

        Assert.True(TotpBackup.TryDecrypt(encrypted, "clave-segura", out var restored));
        Assert.Empty(restored);
    }

    [Fact]
    public void Encrypt_WithEmptyPassword_Throws()
    {
        Assert.Throws<ArgumentException>(() => TotpBackup.Encrypt([Account("GitHub")], string.Empty));
    }

    [Fact]
    public void Encrypt_Twice_ProducesDifferentBytes()
    {
        var accounts = new[] { Account("GitHub") };

        var first = TotpBackup.Encrypt(accounts, "clave-segura");
        var second = TotpBackup.Encrypt(accounts, "clave-segura");

        Assert.NotEqual(first, second);   // sal y nonce aleatorios
    }
}
