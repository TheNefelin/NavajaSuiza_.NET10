using System.Globalization;
using System.Security.Cryptography;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.Services;

/// <summary>
/// Bloqueo local con PIN: hash PBKDF2-SHA256 con sal en almacenamiento seguro y
/// retraso progresivo tras fallos (30 s, 5 min, 30 min, 1 h), persistido.
/// La clave de datos del repositorio 2FA se envuelve (AES-GCM-256) con una clave
/// derivada del PIN y/o con la clave no exportable del Keystore biométrico.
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

    private static readonly TimeSpan[] Delays =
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

    public async Task<byte[]?> SetBiometricEnabledAsync(bool enabled)
    {
        if (enabled)
        {
            var dataKey = _dataKey ?? await TryLoadDataKeyAsync() ?? RandomNumberGenerator.GetBytes(KeySize);

            // Intentar envolver la clave con el Keystore biométrico.
            // Si falla, la biometría no debe activarse ni dejar una clave en texto plano.
            string? wrapped = null;
            if (_keystore is not null)
            {
                try
                {
                    wrapped = await _keystore.WrapAsync(dataKey);
                }
                catch
                {
                    wrapped = null;
                }
            }

            if (string.IsNullOrEmpty(wrapped))
            {
                _storage.Remove(BioWrapKey);
                _storage.Remove(BiometricEnabledKey);
                _isUnlocked = false;
                return null;
            }

            await _storage.SetAsync(BioWrapKey, wrapped);
            await _storage.SetAsync(BiometricEnabledKey, "1");
            _isUnlocked = false;   // nuevo factor: el próximo acceso debe autenticar
            return dataKey;
        }

        _storage.Remove(BiometricEnabledKey);
        _storage.Remove(BioWrapKey);
        _isUnlocked = false;
        if (!await IsPinSetAsync())
        {
            // Sin PIN queda ningún factor de desbloqueo: el repositorio debe descifrarse.
            var dataKey = _dataKey;
            _dataKey = null;
            return dataKey;
        }

        ClearDataKey();
        return null;
    }

    public async Task<byte[]?> SetPinAsync(string pin)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var derived = DeriveKeys(pin, salt);
        try
        {
            var hash = derived.AsSpan(0, KeySize).ToArray();
            var kek = derived.AsSpan(KeySize, KeySize).ToArray();

            // Cambiar el PIN conserva la clave de datos: solo se reenvuelve.
            var dataKey = _dataKey ?? await TryLoadDataKeyAsync() ?? RandomNumberGenerator.GetBytes(KeySize);
            await _storage.SetAsync(PinWrapKey, AesGcmCrypto.Encrypt(kek, dataKey));
            await _storage.SetAsync(SaltKey, Convert.ToBase64String(salt));
            await _storage.SetAsync(HashKey, Convert.ToBase64String(hash));
            await ResetFailuresAsync();

            // Definir el PIN no desbloquea la sesión: solo se prepara la clave de datos.
            if (_dataKey is null)
                _dataKey = dataKey;
            return dataKey;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(derived);
        }
    }

    public async Task<byte[]?> RemovePinAsync()
    {
        _storage.Remove(HashKey);
        _storage.Remove(SaltKey);
        _storage.Remove(FailuresKey);
        _storage.Remove(LockedUntilKey);
        _storage.Remove(PinWrapKey);

        if (!await IsBiometricEnabledAsync())
        {
            // Sin ningún factor: la clave de datos deja de existir y el repositorio
            // se descifra a texto plano (lo pide el llamador con la clave devuelta).
            _isUnlocked = false;
            var dataKey = _dataKey;
            _dataKey = null;
            return dataKey;
        }

        return null;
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
        var derived = DeriveKeys(pin, saltBytes, Iterations);
        var usedLegacyDerivation = false;

        if (!CryptographicOperations.FixedTimeEquals(expected, derived.AsSpan(0, KeySize)))
        {
            CryptographicOperations.ZeroMemory(derived);
            derived = DeriveKeys(pin, saltBytes, LegacyIterations);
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
                if (wrapped is null)
                {
                    // Instalación previa al cifrado: se genera la clave y se envuelve con este PIN.
                    dataKey = RandomNumberGenerator.GetBytes(KeySize);
                    await _storage.SetAsync(PinWrapKey, AesGcmCrypto.Encrypt(kek, dataKey));
                }
                else
                {
                    dataKey = AesGcmCrypto.Decrypt(kek, wrapped);
                    if (dataKey.Length != KeySize)
                    {
                        CryptographicOperations.ZeroMemory(dataKey);
                        return PinVerifyResult.Failed;
                    }
                }
            }
            catch (Exception)
            {
                // Envoltura corrupta o clave incorrecta: nunca se desbloquea la sesión.
                return PinVerifyResult.Failed;
            }

            if (usedLegacyDerivation)
            {
                var current = DeriveKeys(pin, saltBytes, Iterations);
                try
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

    public async Task<bool> UnlockWithBiometricAsync()
    {
        if (!await IsBiometricEnabledAsync() || _keystore is null)
            return false;

        var wrapped = await _storage.GetAsync(BioWrapKey);
        if (string.IsNullOrEmpty(wrapped))
            return false;

        var dataKey = await _keystore.UnwrapAsync(wrapped);
        if (dataKey is null || dataKey.Length != KeySize)
            return false;

        _dataKey = dataKey;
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

    public void Lock()
    {
        _isUnlocked = false;
        ClearDataKey();
    }

    private async Task<byte[]?> TryLoadDataKeyAsync()
    {
        if (_keystore is null || !await IsBiometricEnabledAsync())
            return null;

        var wrapped = await _storage.GetAsync(BioWrapKey);
        return string.IsNullOrEmpty(wrapped) ? null : await _keystore.UnwrapAsync(wrapped);
    }

    private async Task<int> ReadFailuresAsync()
    {
        var raw = await _storage.GetAsync(FailuresKey);
        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : 0;
    }

    private async Task RegisterFailureAsync()
    {
        var failures = await ReadFailuresAsync() + 1;
        var delay = Delays[Math.Min(failures - 1, Delays.Length - 1)];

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
