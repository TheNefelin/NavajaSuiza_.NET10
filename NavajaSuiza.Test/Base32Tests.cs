using System.Text;
using NavajaSuiza.Core.Services;

namespace NavajaSuiza.Test;

public class Base32Tests
{
    // Vectores del RFC 4648 §10.
    [Theory]
    [InlineData("", "")]
    [InlineData("f", "MY======")]
    [InlineData("fo", "MZXQ====")]
    [InlineData("foo", "MZXW6===")]
    [InlineData("foob", "MZXW6YQ=")]
    [InlineData("fooba", "MZXW6YTB")]
    [InlineData("foobar", "MZXW6YTBOI======")]
    public void Encode_MatchesRfcVectors(string text, string expected)
    {
        Assert.Equal(expected.TrimEnd('='), Base32.Encode(Encoding.ASCII.GetBytes(text)));
    }

    [Theory]
    [InlineData("MY======", "f")]
    [InlineData("MZXQ====", "fo")]
    [InlineData("MZXW6===", "foo")]
    [InlineData("MZXW6YQ=", "foob")]
    [InlineData("MZXW6YTB", "fooba")]
    [InlineData("MZXW6YTBOI======", "foobar")]
    public void Decode_MatchesRfcVectors(string encoded, string expected)
    {
        Assert.Equal(expected, Encoding.ASCII.GetString(Base32.Decode(encoded)));
    }

    [Fact]
    public void Decode_IgnoresSpacesAndCase()
    {
        Assert.Equal("foobar", Encoding.ASCII.GetString(Base32.Decode("mz xw6 ytb oi")));
    }

    [Fact]
    public void Decode_InvalidCharacter_Throws()
    {
        Assert.Throws<FormatException>(() => Base32.Decode("MZXW6$TB"));
    }

    [Fact]
    public void RoundTrip_RestoresBytes()
    {
        var data = new byte[] { 0x00, 0x11, 0x22, 0x33, 0x44, 0x55, 0x66, 0x77, 0x88, 0x99 };

        Assert.Equal(data, Base32.Decode(Base32.Encode(data)));
    }
}
