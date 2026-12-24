using System.Security.Cryptography;

namespace NavajaSuiza.Core.Services;

/// <summary>
/// Cifrado autenticado AES-GCM-256 con nonce aleatorio de 12 bytes y etiqueta de 16 bytes.
/// Formato: base64(nonce || ciphertext || tag). La clave siempre mide 32 bytes.
/// </summary>
internal static class AesGcmCrypto
{
    private const int KeySize = 32;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    public static string Encrypt(byte[] key, string plainText)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (key.Length != KeySize)
            throw new ArgumentException("La clave AES-GCM debe medir 32 bytes.", nameof(key));

        var plainBytes = System.Text.Encoding.UTF8.GetBytes(plainText);
        try
        {
            return Encrypt(key, plainBytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plainBytes);
        }
    }

    public static string Encrypt(byte[] key, byte[] plainBytes)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(plainBytes);
        if (key.Length != KeySize)
            throw new ArgumentException("La clave AES-GCM debe medir 32 bytes.", nameof(key));

        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var cipherBytes = new byte[plainBytes.Length + TagSize];

        using var aes = new AesGcm(key, TagSize);
        aes.Encrypt(nonce, plainBytes, cipherBytes.AsSpan(0, plainBytes.Length), cipherBytes.AsSpan(plainBytes.Length));

        var payload = new byte[NonceSize + cipherBytes.Length];
        Buffer.BlockCopy(nonce, 0, payload, 0, NonceSize);
        Buffer.BlockCopy(cipherBytes, 0, payload, NonceSize, cipherBytes.Length);

        CryptographicOperations.ZeroMemory(cipherBytes);
        return Convert.ToBase64String(payload);
    }

    public static byte[] Decrypt(byte[] key, string payload)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (key.Length != KeySize)
            throw new ArgumentException("La clave AES-GCM debe medir 32 bytes.", nameof(key));

        var raw = Convert.FromBase64String(payload);
        if (raw.Length < NonceSize + TagSize)
            throw new CryptographicException("Payload cifrado demasiado corto.");

        var cipherLength = raw.Length - NonceSize - TagSize;
        var plainBytes = new byte[cipherLength];
        using var aes = new AesGcm(key, TagSize);
        aes.Decrypt(
            raw.AsSpan(0, NonceSize),
            raw.AsSpan(NonceSize, cipherLength),
            raw.AsSpan(NonceSize + cipherLength, TagSize),
            plainBytes);

        return plainBytes;
    }

    public static string DecryptString(byte[] key, string payload)
    {
        var plainBytes = Decrypt(key, payload);
        try
        {
            return System.Text.Encoding.UTF8.GetString(plainBytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plainBytes);
        }
    }
}
