using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;
namespace NavajaSuiza.Test;

/// <summary>Fake de IKeystoreKeyCipher para tests: guarda la clave como base64.</summary>
internal sealed class FakeKeystoreKeyCipher : IKeystoreKeyCipher
{
    public bool FailAuthentication { get; set; }
    public bool CancelAuthentication { get; set; }
    public string? LastPromptTitle { get; private set; }

    public Task<bool> AuthenticateAsync(
        string promptTitle = "Autenticación biométrica",
        string cancelText = "Cancelar")
    {
        LastPromptTitle = promptTitle;
        if (CancelAuthentication)
            return Task.FromCanceled<bool>(new CancellationToken(true));
        return Task.FromResult(!FailAuthentication);
    }

    public Task<byte[]?> UnwrapAsync(
        string payload,
        string promptTitle = "Autenticación biométrica",
        string cancelText = "Cancelar") =>
        Task.FromResult<byte[]?>(Convert.FromBase64String(payload));
}

/// <summary>Fake de IAppLockService con clave de datos configurada.</summary>
internal sealed class FakeAppLockService : IAppLockService
{
    public byte[]? DataKey { get; set; }
    public bool SessionUnlocked { get; set; }

    public bool IsUnlocked => SessionUnlocked || DataKey is not null;

    public Task<bool> IsPinSetAsync() => Task.FromResult(true);

    public Task<bool> IsBiometricEnabledAsync() => Task.FromResult(false);

    public Task SetBiometricEnabledAsync(bool enabled) => Task.CompletedTask;

    public Task SetPinAsync(string pin) => Task.CompletedTask;

    public Task RemovePinAsync() => Task.CompletedTask;

    public Task ClearLegacyDataKeyAsync()
    {
        SessionUnlocked = IsUnlocked;
        DataKey = null;
        return Task.CompletedTask;
    }

    public Task<PinVerifyResult> VerifyPinAsync(string pin) => Task.FromResult(PinVerifyResult.Failed);

    public Task<TimeSpan> GetRemainingLockoutAsync() => Task.FromResult(TimeSpan.Zero);

    public void Unlock() => SessionUnlocked = true;

    public Task<bool> UnlockWithBiometricAsync(
        string promptTitle = "Autenticación biométrica",
        string cancelText = "Cancelar") => Task.FromResult(true);

    public void Lock()
    {
        SessionUnlocked = false;
        DataKey = null;
    }
}

/// <summary>Repositorio de cuentas 2FA que no persiste nada (para tests de la configuración de factores).</summary>
internal sealed class NullTotpRepository : ITotpAccountRepository
{
    public Task<List<TotpAccount>> GetAllAsync() => Task.FromResult(new List<TotpAccount>());

    public Task<bool> ContainsSecretAsync(string secret) => Task.FromResult(false);

    public Task<bool> AddAsync(TotpAccount account) => Task.FromResult(true);

    public Task<bool> UpdateAsync(TotpAccount original, TotpAccount updated) => Task.FromResult(true);

    public Task DeleteAsync(TotpAccount account) => Task.CompletedTask;

    public Task MigrateLegacyEncryptionAsync(byte[]? dataKey) => Task.CompletedTask;
}
