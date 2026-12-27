using System.Security.Cryptography;
using System.Text.Json;
using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.Services;

/// <summary>
/// Respaldo cifrado de las cuentas 2FA: JSON cifrado con AES-GCM y clave derivada
/// de la contraseña con PBKDF2-SHA256. El archivo resultante se puede reimportar.
/// </summary>
public static class TotpBackup
{
    private const int SaltSize = 16;
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int KeySize = 32;
    private const int LegacyIterations = 100_000;
    private const int Iterations = 600_000;
    private const byte LegacyVersion = 1;
    private const byte Version = 2;

    private static readonly byte[] _magic = "NSTB"u8.ToArray();   // Navaja Suiza TOTP Backup

    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    public static byte[] Encrypt(IReadOnlyList<TotpAccount> accounts, string password)
    {
        ArgumentNullException.ThrowIfNull(accounts);
        if (string.IsNullOrEmpty(password))
            throw new ArgumentException("La contraseña no puede estar vacía.", nameof(password));

        var plaintext = JsonSerializer.SerializeToUtf8Bytes(accounts, _jsonOptions);
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);

        var ciphertext = new byte[plaintext.Length];
        var tag = new byte[TagSize];

        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Encrypt(nonce, plaintext, ciphertext, tag, salt);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }

        using var output = new MemoryStream();
        output.Write(_magic);
        output.WriteByte(Version);
        output.Write(salt);
        output.Write(nonce);
        output.Write(tag);
        output.Write(ciphertext);
        return output.ToArray();
    }

    public static bool TryDecrypt(ReadOnlySpan<byte> data, string password, out List<TotpAccount> accounts)
    {
        accounts = [];

        if (string.IsNullOrEmpty(password))
            return false;

        var headerSize = _magic.Length + 1 + SaltSize + NonceSize + TagSize;
        if (data.Length <= headerSize)
            return false;

        var version = data[_magic.Length];
        if (!data[.._magic.Length].SequenceEqual(_magic) || version is not (LegacyVersion or Version))
            return false;

        var iterations = version == LegacyVersion ? LegacyIterations : Iterations;
        var offset = _magic.Length + 1;
        var salt = data.Slice(offset, SaltSize).ToArray(); offset += SaltSize;
        var nonce = data.Slice(offset, NonceSize).ToArray(); offset += NonceSize;
        var tag = data.Slice(offset, TagSize).ToArray(); offset += TagSize;
        var ciphertext = data[offset..].ToArray();

        var plaintext = new byte[ciphertext.Length];
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, KeySize);

        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Decrypt(nonce, ciphertext, tag, plaintext, salt);
        }
        catch (CryptographicException)
        {
            return false;   // contraseña incorrecta o archivo alterado
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }

        try
        {
            accounts = JsonSerializer.Deserialize<List<TotpAccount>>(plaintext, _jsonOptions) ?? [];
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
