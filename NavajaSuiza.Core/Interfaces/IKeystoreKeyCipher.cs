namespace NavajaSuiza.Core.Interfaces;

/// <summary>
/// Cifra la clave de datos del repositorio con una clave no exportable del Keystore
/// ligada a la autenticación del usuario. Implementación de plataforma en MAUI.
/// </summary>
public interface IKeystoreKeyCipher
{
    Task<bool> IsAvailableAsync();

    /// <summary>Cifra una clave de 32 bytes; devuelve null si el Keystore no está disponible o falló.</summary>
    Task<string?> WrapAsync(byte[] key);

    /// <summary>Descifra la clave de 32 bytes; devuelve null si requiere autenticación o la clave fue invalidada.</summary>
    Task<byte[]?> UnwrapAsync(string payload);
}
