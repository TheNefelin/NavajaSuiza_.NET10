using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.Interfaces;

public interface IAppLockService
{
    /// <summary>La sesión actual está autenticada (PIN, huella o "continuar sin seguridad").</summary>
    bool IsUnlocked { get; }

    Task<bool> IsPinSetAsync();

    /// <summary>El usuario activó el acceso biométrico en Seguridad.</summary>
    Task<bool> IsBiometricEnabledAsync();

    /// <summary>Activa o desactiva el factor biométrico; al cambiarlo se cierra la sesión.</summary>
    Task SetBiometricEnabledAsync(bool enabled);

    Task SetPinAsync(string pin);

    Task RemovePinAsync();

    Task<PinVerifyResult> VerifyPinAsync(string pin);

    /// <summary>Tiempo que falta para poder reintentar el PIN.</summary>
    Task<TimeSpan> GetRemainingLockoutAsync();

    /// <summary>Marca la sesión como desbloqueada (p. ej. tras una huella válida).</summary>
    void Unlock();

    void Lock();
}
