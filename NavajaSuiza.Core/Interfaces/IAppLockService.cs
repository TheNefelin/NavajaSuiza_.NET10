using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.Interfaces;

public interface IAppLockService
{
    /// <summary>Hay un PIN configurado.</summary>
    bool IsUnlocked { get; }

    Task<bool> IsPinSetAsync();

    Task SetPinAsync(string pin);

    Task RemovePinAsync();

    Task<PinVerifyResult> VerifyPinAsync(string pin);

    /// <summary>Tiempo que falta para poder reintentar el PIN.</summary>
    Task<TimeSpan> GetRemainingLockoutAsync();

    void Lock();
}
