namespace NavajaSuiza.Core.Interfaces;

public interface IBiometricService
{
    /// <summary>Hay hardware biométrico y al menos una huella o rostro enrolado.</summary>
    Task<bool> IsAvailableAsync();

    /// <summary>Pide autenticación biométrica; devuelve true si el usuario se autenticó.</summary>
    Task<bool> AuthenticateAsync(string title, string cancelText);
}
