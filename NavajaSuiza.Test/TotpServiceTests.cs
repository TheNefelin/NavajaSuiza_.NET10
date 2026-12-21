using System.Text;
using NavajaSuiza.Core.Models;
using NavajaSuiza.Core.Services;

namespace NavajaSuiza.Test;

public class TotpServiceTests
{
    // Vectores de prueba del RFC 6238 (Apéndice B): 8 dígitos.
    private const int Digits = 8;
    private const int Period = 30;

    private static readonly byte[] Sha1Seed = Encoding.ASCII.GetBytes("12345678901234567890");
    private static readonly byte[] Sha256Seed = Encoding.ASCII.GetBytes("12345678901234567890123456789012");
    private static readonly byte[] Sha512Seed = Encoding.ASCII.GetBytes(
        "1234567890123456789012345678901234567890123456789012345678901234");

    private static DateTimeOffset At(long unixTime) => DateTimeOffset.FromUnixTimeSeconds(unixTime);

    [Theory]
    [InlineData(59L, "94287082")]
    [InlineData(1111111109L, "07081804")]
    [InlineData(1111111111L, "14050471")]
    [InlineData(1234567890L, "89005924")]
    [InlineData(2000000000L, "69279037")]
    [InlineData(20000000000L, "65353130")]
    public void GenerateCode_Sha1_MatchesRfcVectors(long unixTime, string expected)
    {
        var code = TotpService.GenerateCode(Sha1Seed, TotpAlgorithm.Sha1, Digits, Period, At(unixTime));
        Assert.Equal(expected, code);
    }

    [Theory]
    [InlineData(59L, "46119246")]
    [InlineData(1111111109L, "68084774")]
    [InlineData(1111111111L, "67062674")]
    [InlineData(1234567890L, "91819424")]
    [InlineData(2000000000L, "90698825")]
    [InlineData(20000000000L, "77737706")]
    public void GenerateCode_Sha256_MatchesRfcVectors(long unixTime, string expected)
    {
        var code = TotpService.GenerateCode(Sha256Seed, TotpAlgorithm.Sha256, Digits, Period, At(unixTime));
        Assert.Equal(expected, code);
    }

    [Theory]
    [InlineData(59L, "90693936")]
    [InlineData(1111111109L, "25091201")]
    [InlineData(1111111111L, "99943326")]
    [InlineData(1234567890L, "93441116")]
    [InlineData(2000000000L, "38618901")]
    [InlineData(20000000000L, "47863826")]
    public void GenerateCode_Sha512_MatchesRfcVectors(long unixTime, string expected)
    {
        var code = TotpService.GenerateCode(Sha512Seed, TotpAlgorithm.Sha512, Digits, Period, At(unixTime));
        Assert.Equal(expected, code);
    }

    [Fact]
    public void GenerateCode_FromAccount_DecodesBase32Secret()
    {
        var account = new TotpAccount
        {
            Issuer = "GitHub",
            AccountName = "francisco@example.com",
            Secret = Base32.Encode(Sha1Seed),
            Digits = Digits
        };

        Assert.Equal("94287082", TotpService.GenerateCode(account, At(59)));
    }

    [Fact]
    public void GenerateCode_SixDigits_HasLeadingZeros()
    {
        var code = TotpService.GenerateCode(Sha1Seed, TotpAlgorithm.Sha1, 6, Period, At(59));

        Assert.Equal(6, code.Length);
        Assert.Equal("287082", code);
    }

    [Theory]
    [InlineData(0L, 30)]
    [InlineData(29L, 1)]
    [InlineData(30L, 30)]
    [InlineData(59L, 1)]
    public void SecondsRemaining_CountsDownWithinPeriod(long unixTime, int expected)
    {
        Assert.Equal(expected, TotpService.SecondsRemaining(At(unixTime)));
    }
}
