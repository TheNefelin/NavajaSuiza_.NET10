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
    private const int Iterations = 100_000;
    private const byte Version = 1;

    private static readonly byte[] Magic = "NSTB"u8.ToArray();   // Navaja Suiza TOTP Backup

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static byte[] Encrypt(IReadOnlyList<TotpAccount> accounts, string password)
    {
        ArgumentNullException.ThrowIfNull(accounts);
        if (string.IsNullOrEmpty(password))
            throw new ArgumentException("La contraseña no puede estar vacía.", nameof(password));

        var plaintext = JsonSerializer.SerializeToUtf8Bytes(accounts, JsonOptions);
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
        output.Write(Magic);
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

        var headerSize = Magic.Length + 1 + SaltSize + NonceSize + TagSize;
        if (data.Length <= headerSize)
            return false;

        if (!data[..Magic.Length].SequenceEqual(Magic) || data[Magic.Length] != Version)
            return false;

        var offset = Magic.Length + 1;
        var salt = data.Slice(offset, SaltSize).ToArray(); offset += SaltSize;
        var nonce = data.Slice(offset, NonceSize).ToArray(); offset += NonceSize;
        var tag = data.Slice(offset, TagSize).ToArray(); offset += TagSize;
        var ciphertext = data[offset..].ToArray();

        var plaintext = new byte[ciphertext.Length];
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);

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
            accounts = JsonSerializer.Deserialize<List<TotpAccount>>(plaintext, JsonOptions) ?? [];
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
