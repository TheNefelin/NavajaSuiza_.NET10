using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;
namespace NavajaSuiza.Test;

/// <summary>Fake de IKeystoreKeyCipher para tests: guarda la clave como base64.</summary>
internal sealed class FakeKeystoreKeyCipher : IKeystoreKeyCipher
{
    private readonly Dictionary<string, string> _payloads = [];

    public Task<bool> IsAvailableAsync() => Task.FromResult(true);

    public Task<string?> WrapAsync(byte[] key) =>
        Task.FromResult<string?>(Convert.ToBase64String(key));

    public Task<byte[]?> UnwrapAsync(string payload) =>
        Task.FromResult<byte[]?>(Convert.FromBase64String(payload));
}

/// <summary>Fake de IAppLockService con clave de datos configurada.</summary>
internal sealed class FakeAppLockService : IAppLockService
{
    public byte[]? DataKey { get; set; }

    public bool IsUnlocked => DataKey is not null;

    public Task<bool> IsPinSetAsync() => Task.FromResult(true);

    public Task<bool> IsBiometricEnabledAsync() => Task.FromResult(false);

    public Task<byte[]?> SetBiometricEnabledAsync(bool enabled) => Task.FromResult<byte[]?>(null);

    public Task<byte[]?> SetPinAsync(string pin) => Task.FromResult<byte[]?>(null);

    public Task<byte[]?> RemovePinAsync() => Task.FromResult<byte[]?>(null);

    public Task<PinVerifyResult> VerifyPinAsync(string pin) => Task.FromResult(PinVerifyResult.Failed);

    public Task<TimeSpan> GetRemainingLockoutAsync() => Task.FromResult(TimeSpan.Zero);

    public void Unlock()
    {
    }

    public Task<bool> UnlockWithBiometricAsync() => Task.FromResult(true);

    public void Lock()
    {
    }
}

/// <summary>Repositorio de cuentas 2FA que no persiste nada (para tests de la configuración de factores).</summary>
internal sealed class NullTotpRepository : ITotpAccountRepository
{
    public Task<List<TotpAccount>> GetAllAsync() => Task.FromResult(new List<TotpAccount>());

    public Task<bool> AddAsync(TotpAccount account) => Task.FromResult(true);

    public Task<bool> UpdateAsync(TotpAccount original, TotpAccount updated) => Task.FromResult(true);

    public Task DeleteAsync(TotpAccount account) => Task.CompletedTask;

    public Task EncryptIfNeededAsync(byte[]? dataKey) => Task.CompletedTask;

    public Task DecryptIfNeededAsync(byte[]? dataKey) => Task.CompletedTask;
}
