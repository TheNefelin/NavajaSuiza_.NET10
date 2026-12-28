using System.Globalization;
using System.Security.Cryptography;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.Services;

/// <summary>
/// Controla el acceso local mediante PIN o biometría. Los secretos se protegen con
/// SecureStorage; la clave temporal solo se conserva para migrar datos cifrados heredados.
/// </summary>
public sealed class AppLockService : IAppLockService
{
    private const string HashKey = "app_lock_hash";
    private const string SaltKey = "app_lock_salt";
    private const string BiometricEnabledKey = "app_lock_biometric_enabled";
    private const string FailuresKey = "app_lock_failures";
    private const string LockedUntilKey = "app_lock_locked_until";

    private const string PinWrapKey = "totp_dek_pin";
    private const string BioWrapKey = "totp_dek_bio";

    private const int LegacyIterations = 100_000;
    private const int Iterations = 600_000;
    private const int KeySize = 32;
    private const int SaltSize = 16;

    private static readonly TimeSpan[] _delays =
    [
        TimeSpan.Zero,
        TimeSpan.FromSeconds(30),
        TimeSpan.FromMinutes(5),
        TimeSpan.FromMinutes(30),
        TimeSpan.FromHours(1)
    ];

    private readonly ISecureStorageService _storage;
    private readonly IKeystoreKeyCipher? _keystore;
    private readonly Func<DateTimeOffset> _now;

    private bool _isUnlocked;
    private byte[]? _dataKey;

    public AppLockService(
        ISecureStorageService storage,
        Func<DateTimeOffset>? now = null,
        IKeystoreKeyCipher? keystore = null)
    {
        _storage = storage;
        _now = now ?? (() => DateTimeOffset.UtcNow);
        _keystore = keystore;
    }

    public bool IsUnlocked => _isUnlocked;

    public byte[]? DataKey => _isUnlocked ? _dataKey : null;

    public async Task<bool> IsPinSetAsync() => await _storage.GetAsync(HashKey) is not null;

    public async Task<bool> IsBiometricEnabledAsync() =>
        string.Equals(await _storage.GetAsync(BiometricEnabledKey), "1", StringComparison.Ordinal);

    public async Task SetBiometricEnabledAsync(bool enabled)
    {
        if (enabled)
            await _storage.SetAsync(BiometricEnabledKey, "1");
        else
            _storage.Remove(BiometricEnabledKey);

        var persistedValue = await IsBiometricEnabledAsync();
        if (persistedValue != enabled)
            throw new InvalidOperationException("No se pudo confirmar la persistencia de la configuración biométrica.");

        _isUnlocked = false;
        ClearDataKey();
    }

    public async Task SetPinAsync(string pin)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = await Task.Run(() => Rfc2898DeriveBytes.Pbkdf2(
            pin, salt, Iterations, HashAlgorithmName.SHA256, KeySize));
        try
        {
            await _storage.SetAsync(SaltKey, Convert.ToBase64String(salt));
            await _storage.SetAsync(HashKey, Convert.ToBase64String(hash));
            _storage.Remove(PinWrapKey);
            await ResetFailuresAsync();
            _isUnlocked = false;
            ClearDataKey();
        }
        finally
        {
            CryptographicOperations.ZeroMemory(hash);
        }
    }

    public Task RemovePinAsync()
    {
        _storage.Remove(HashKey);
        _storage.Remove(SaltKey);
        _storage.Remove(FailuresKey);
        _storage.Remove(LockedUntilKey);
        _storage.Remove(PinWrapKey);
        _isUnlocked = false;
        ClearDataKey();
        return Task.CompletedTask;
    }

    public async Task<PinVerifyResult> VerifyPinAsync(string pin)
    {
        if (await GetRemainingLockoutAsync() > TimeSpan.Zero)
            return PinVerifyResult.LockedOut;

        var hash = await _storage.GetAsync(HashKey);
        var salt = await _storage.GetAsync(SaltKey);
        if (hash is null || salt is null)
            return PinVerifyResult.Failed;

        var expected = Convert.FromBase64String(hash);
        var saltBytes = Convert.FromBase64String(salt);
        var derived = await Task.Run(() => DeriveKeys(pin, saltBytes, Iterations));
        var usedLegacyDerivation = false;

        if (!CryptographicOperations.FixedTimeEquals(expected, derived.AsSpan(0, KeySize)))
        {
            CryptographicOperations.ZeroMemory(derived);
            derived = await Task.Run(() => DeriveKeys(pin, saltBytes, LegacyIterations));
            usedLegacyDerivation = CryptographicOperations.FixedTimeEquals(expected, derived.AsSpan(0, KeySize));
        }

        byte[]? dataKey = null;

        try
        {
            if (!CryptographicOperations.FixedTimeEquals(expected, derived.AsSpan(0, KeySize)))
            {
                await RegisterFailureAsync();
                return PinVerifyResult.Failed;
            }

            var kek = derived.AsSpan(KeySize, KeySize).ToArray();
            try
            {
                var wrapped = await _storage.GetAsync(PinWrapKey);
                if (wrapped is not null)
                {
                    dataKey = AesGcmCrypto.Decrypt(kek, wrapped);
                    if (dataKey.Length != KeySize)
                    {
                        CryptographicOperations.ZeroMemory(dataKey);
                        return PinVerifyResult.Failed;
                    }
                }
            }
            catch (CryptographicException)
            {
                return PinVerifyResult.Failed;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(kek);
            }

            if (usedLegacyDerivation)
            {
                var current = await Task.Run(() => DeriveKeys(pin, saltBytes, Iterations));
                try
                {
                    if (dataKey is not null)
                    {
                        var migrationKek = current.AsSpan(KeySize, KeySize).ToArray();
                        try
                        {
                            await _storage.SetAsync(PinWrapKey, AesGcmCrypto.Encrypt(migrationKek, dataKey));
                        }
                        finally
                        {
                            CryptographicOperations.ZeroMemory(migrationKek);
                        }
                    }
                    await _storage.SetAsync(HashKey, Convert.ToBase64String(current.AsSpan(0, KeySize)));
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(current);
                }
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(derived);
        }

        await ResetFailuresAsync();
        _dataKey = dataKey;
        _isUnlocked = true;
        return PinVerifyResult.Success;
    }

    public async Task<bool> UnlockWithBiometricAsync(
        string promptTitle = "Autenticación biométrica",
        string cancelText = "Cancelar")
    {
        if (!await IsBiometricEnabledAsync() || _keystore is null)
            return false;

        var storedAccounts = await _storage.GetAsync(TotpAccountRepository.StorageKey);
        var hasLegacyEncryptedAccounts = storedAccounts?.StartsWith(
            TotpAccountRepository.EncryptedPrefix, StringComparison.Ordinal) == true;
        var wrapped = await _storage.GetAsync(BioWrapKey);

        if (hasLegacyEncryptedAccounts && !string.IsNullOrEmpty(wrapped))
        {
            var legacyDataKey = await _keystore.UnwrapAsync(wrapped, promptTitle, cancelText);
            if (legacyDataKey is null || legacyDataKey.Length != KeySize)
                return false;

            _dataKey = legacyDataKey;
            _isUnlocked = true;
            return true;
        }

        if (!hasLegacyEncryptedAccounts)
            await ClearLegacyDataKeyAsync();

        if (!await _keystore.AuthenticateAsync(promptTitle, cancelText))
            return false;

        ClearDataKey();
        _isUnlocked = true;
        return true;
    }

    public async Task<TimeSpan> GetRemainingLockoutAsync()
    {
        var raw = await _storage.GetAsync(LockedUntilKey);
        if (!long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var until))
            return TimeSpan.Zero;

        var remaining = DateTimeOffset.FromUnixTimeMilliseconds(until) - _now();
        return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
    }

    public void Unlock()
    {
        _isUnlocked = true;
        ClearDataKey();   // "Continuar sin seguridad" solo es posible sin factores activos.
    }

    public Task ClearLegacyDataKeyAsync()
    {
        _storage.Remove(PinWrapKey);
        _storage.Remove(BioWrapKey);
        ClearDataKey();
        return Task.CompletedTask;
    }

    public void Lock()
    {
        _isUnlocked = false;
        ClearDataKey();
    }

    private async Task<int> ReadFailuresAsync()
    {
        var raw = await _storage.GetAsync(FailuresKey);
        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : 0;
    }

    private async Task RegisterFailureAsync()
    {
        var failures = await ReadFailuresAsync() + 1;
        var delay = _delays[Math.Min(failures - 1, _delays.Length - 1)];

        await _storage.SetAsync(FailuresKey, failures.ToString(CultureInfo.InvariantCulture));
        await _storage.SetAsync(
            LockedUntilKey,
            (_now() + delay).ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture));
    }

    private async Task ResetFailuresAsync()
    {
        _storage.Remove(FailuresKey);
        _storage.Remove(LockedUntilKey);
        await Task.CompletedTask;
    }

    /// <summary>
    /// Devuelve 64 bytes: los primeros 32 son el verificador compatible con el hash
    /// existente (PBKDF2 es prefijo-estable), los últimos 32 la clave de envoltura.
    /// </summary>
    private static byte[] DeriveKeys(string pin, byte[] salt) =>
        DeriveKeys(pin, salt, Iterations);

    private static byte[] DeriveKeys(string pin, byte[] salt, int iterations) =>
        Rfc2898DeriveBytes.Pbkdf2(pin, salt, iterations, HashAlgorithmName.SHA256, KeySize * 2);

    private void ClearDataKey()
    {
        if (_dataKey is not null)
            CryptographicOperations.ZeroMemory(_dataKey);
        _dataKey = null;
    }
}
