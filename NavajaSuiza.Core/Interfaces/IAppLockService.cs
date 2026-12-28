using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.Interfaces;

public interface IAppLockService
{
    /// <summary>La sesión actual está autenticada (PIN, huella o "continuar sin seguridad").</summary>
    bool IsUnlocked { get; }

    /// <summary>Clave temporal para migrar datos cifrados por versiones anteriores.</summary>
    byte[]? DataKey { get; }

    Task<bool> IsPinSetAsync();

    /// <summary>El usuario activó el acceso biométrico en Seguridad.</summary>
    Task<bool> IsBiometricEnabledAsync();

    /// <summary>Activa o desactiva la biometría como factor de acceso, sin cifrar datos.</summary>
    Task SetBiometricEnabledAsync(bool enabled);

    /// <summary>Define el PIN como factor de acceso, independiente del cifrado de los datos.</summary>
    Task SetPinAsync(string pin);

    /// <summary>Quita el PIN como factor de acceso.</summary>
    Task RemovePinAsync();

    /// <summary>Elimina envolturas de claves obsoletas después de migrar el repositorio v2.</summary>
    Task ClearLegacyDataKeyAsync();

    Task<PinVerifyResult> VerifyPinAsync(string pin);

    /// <summary>Tiempo que falta para poder reintentar el PIN.</summary>
    Task<TimeSpan> GetRemainingLockoutAsync();

    /// <summary>Marca la sesión como desbloqueada sin factores ("continuar sin seguridad").</summary>
    void Unlock();

    /// <summary>Desbloquea con biometría; usa envoltura Keystore solo para migrar datos heredados.</summary>
    Task<bool> UnlockWithBiometricAsync(
        string promptTitle = "Autenticación biométrica",
        string cancelText = "Cancelar");

    void Lock();
}
