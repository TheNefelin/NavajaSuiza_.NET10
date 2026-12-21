using System.Buffers.Binary;
using System.Security.Cryptography;
using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.Services;

/// <summary>TOTP (RFC 6238) sobre HOTP (RFC 4226): HMAC-SHA1/256/512 y truncado dinámico.</summary>
public static class TotpService
{
    public static string GenerateCode(TotpAccount account, DateTimeOffset timestamp) =>
        GenerateCode(
            Base32.Decode(account.Secret),
            account.Algorithm,
            account.Digits,
            account.Period,
            timestamp);

    public static string GenerateCode(
        byte[] secret,
        TotpAlgorithm algorithm,
        int digits,
        int period,
        DateTimeOffset timestamp)
    {
        ArgumentNullException.ThrowIfNull(secret);
        if (secret.Length == 0)
            throw new ArgumentException("El secreto no puede estar vacío.", nameof(secret));
        if (digits is < 6 or > 10)
            throw new ArgumentOutOfRangeException(nameof(digits));
        if (period <= 0)
            throw new ArgumentOutOfRangeException(nameof(period));

        var counter = timestamp.ToUnixTimeSeconds() / period;

        Span<byte> counterBytes = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counterBytes, counter);

        using HMAC hmac = algorithm switch
        {
            TotpAlgorithm.Sha256 => new HMACSHA256(secret),
            TotpAlgorithm.Sha512 => new HMACSHA512(secret),
            _ => new HMACSHA1(secret)
        };

        var hash = hmac.ComputeHash(counterBytes.ToArray());

        // Truncado dinámico (RFC 4226 §5.3).
        var offset = hash[^1] & 0x0F;
        var binary =
            ((hash[offset] & 0x7F) << 24) |
            (hash[offset + 1] << 16) |
            (hash[offset + 2] << 8) |
            hash[offset + 3];

        var modulus = (int)Math.Pow(10, digits);
        return (binary % modulus).ToString(new string('0', digits));
    }

    /// <summary>Segundos que le quedan al código actual.</summary>
    public static int SecondsRemaining(DateTimeOffset timestamp, int period = 30)
    {
        if (period <= 0)
            throw new ArgumentOutOfRangeException(nameof(period));

        return period - (int)(timestamp.ToUnixTimeSeconds() % period);
    }
}
