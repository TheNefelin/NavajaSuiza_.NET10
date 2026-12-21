using NavajaSuiza.Core.Models;
using NavajaSuiza.Core.Services;

namespace NavajaSuiza.Test;

public class OtpauthUriTests
{
    [Fact]
    public void TryParse_StandardUri_ReadsIssuerFromQuery()
    {
        var ok = OtpauthUri.TryParse(
            "otpauth://totp/Example:alice@google.com?secret=JBSWY3DPEHPK3PXP&issuer=Example",
            out var account);

        Assert.True(ok);
        Assert.Equal("Example", account.Issuer);
        Assert.Equal("alice@google.com", account.AccountName);
        Assert.Equal("JBSWY3DPEHPK3PXP", account.Secret);
        Assert.Equal(TotpAlgorithm.Sha1, account.Algorithm);
        Assert.Equal(6, account.Digits);
        Assert.Equal(30, account.Period);
    }

    [Fact]
    public void TryParse_IssuerOnlyInLabel_UsesLabel()
    {
        Assert.True(OtpauthUri.TryParse("otpauth://totp/GitHub:dev?secret=JBSWY3DPEHPK3PXP", out var account));
        Assert.Equal("GitHub", account.Issuer);
        Assert.Equal("dev", account.AccountName);
    }

    [Fact]
    public void TryParse_IssuerInQuery_OverridesLabel()
    {
        Assert.True(OtpauthUri.TryParse(
            "otpauth://totp/Viejo:dev?secret=JBSWY3DPEHPK3PXP&issuer=Nuevo", out var account));
        Assert.Equal("Nuevo", account.Issuer);
    }

    [Fact]
    public void TryParse_WithAlgorithmDigitsAndPeriod_ReadsThem()
    {
        Assert.True(OtpauthUri.TryParse(
            "otpauth://totp/App:dev?secret=JBSWY3DPEHPK3PXP&algorithm=SHA256&digits=8&period=60",
            out var account));

        Assert.Equal(TotpAlgorithm.Sha256, account.Algorithm);
        Assert.Equal(8, account.Digits);
        Assert.Equal(60, account.Period);
    }

    [Fact]
    public void TryParse_UrlEncodedLabel_DecodesIt()
    {
        Assert.True(OtpauthUri.TryParse(
            "otpauth://totp/My%20App:user%40mail.com?secret=JBSWY3DPEHPK3PXP", out var account));

        Assert.Equal("My App", account.Issuer);
        Assert.Equal("user@mail.com", account.AccountName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("no es una uri")]
    [InlineData("https://example.com?secret=JBSWY3DPEHPK3PXP")]
    [InlineData("otpauth://hotp/App:dev?secret=JBSWY3DPEHPK3PXP")]
    [InlineData("otpauth://totp/App:dev")]
    [InlineData("otpauth://totp/App:dev?secret=MZXW6$TB")]
    [InlineData("otpauth://totp/App:dev?secret=A")]
    [InlineData("otpauth://totp/App:dev?secret=JBSWY3DPEHPK3PXP&digits=3")]
    [InlineData("otpauth://totp/App:dev?secret=JBSWY3DPEHPK3PXP&period=0")]
    public void TryParse_InvalidInput_ReturnsFalse(string input)
    {
        Assert.False(OtpauthUri.TryParse(input, out _));
    }
}
