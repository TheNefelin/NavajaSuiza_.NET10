using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.Interfaces;

public interface IAppLockService
{
    /// <summary>La sesión actual está autenticada (PIN, huella o "continuar sin seguridad").</summary>
    bool IsUnlocked { get; }

    /// <summary>
    /// Clave de datos de 32 bytes para el repositorio 2FA. Solo está en memoria mientras
    /// la sesión está desbloqueada mediante un factor activo; se borra al bloquear.
    /// </summary>
    byte[]? DataKey { get; }

    Task<bool> IsPinSetAsync();

    /// <summary>El usuario activó el acceso biométrico en Seguridad.</summary>
    Task<bool> IsBiometricEnabledAsync();

    /// <summary>
    /// Activa o desactiva el factor biométrico; devuelve la clave de datos vigente para
    /// migrar el repositorio, o null si no corresponde re-cifrar. Al cambiarlo se cierra la sesión.
    /// </summary>
    Task<byte[]?> SetBiometricEnabledAsync(bool enabled);

    /// <summary>Define el PIN y devuelve la clave de datos envuelta para migrar el repositorio.</summary>
    Task<byte[]?> SetPinAsync(string pin);

    /// <summary>Quita el PIN y devuelve la clave de datos si queda otro factor o hay que descifrar.</summary>
    Task<byte[]?> RemovePinAsync();

    Task<PinVerifyResult> VerifyPinAsync(string pin);

    /// <summary>Tiempo que falta para poder reintentar el PIN.</summary>
    Task<TimeSpan> GetRemainingLockoutAsync();

    /// <summary>Marca la sesión como desbloqueada sin factores ("continuar sin seguridad").</summary>
    void Unlock();

    /// <summary>Desbloquea con biometría y carga la clave de datos; false si el Keystore no la autoriza.</summary>
    Task<bool> UnlockWithBiometricAsync();

    void Lock();
}
