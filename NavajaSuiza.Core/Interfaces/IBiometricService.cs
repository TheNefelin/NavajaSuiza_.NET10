namespace NavajaSuiza.Core.Interfaces;

public interface IBiometricService
{
    /// <summary>Hay hardware biométrico y al menos una huella o rostro enrolado.</summary>
    Task<bool> IsAvailableAsync();

    /// <summary>Pide autenticación biométrica; devuelve true si el usuario se autenticó.</summary>
    Task<bool> AuthenticateAsync(string title, string cancelText);

    /// <summary>
    /// El dispositivo permite autorizar la clave del Keystore: biometría fuerte (Clase 3)
    /// o credencial de pantalla (API 30+). Las biometrías débiles (Clase 2) no califican.
    /// </summary>
    Task<bool> IsVaultAvailableAsync();

    /// <summary>Autenticación válida para autorizar la clave del Keystore.</summary>
    Task<bool> AuthenticateForVaultAsync(string title, string cancelText);
}
