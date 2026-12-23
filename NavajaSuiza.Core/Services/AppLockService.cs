using System.Globalization;
using System.Security.Cryptography;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.Services;

/// <summary>
/// Bloqueo local con PIN: hash PBKDF2-SHA256 con sal en almacenamiento seguro y
/// retraso progresivo tras fallos (30 s, 5 min, 30 min, 1 h), persistido.
/// </summary>
public sealed class AppLockService : IAppLockService
{
    private const string HashKey = "app_lock_hash";
    private const string SaltKey = "app_lock_salt";
    private const string BiometricEnabledKey = "app_lock_biometric_enabled";
    private const string FailuresKey = "app_lock_failures";
    private const string LockedUntilKey = "app_lock_locked_until";

    private const int Iterations = 100_000;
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
    private readonly Func<DateTimeOffset> _now;

    private bool _isUnlocked;

    public AppLockService(ISecureStorageService storage, Func<DateTimeOffset>? now = null)
    {
        _storage = storage;
        _now = now ?? (() => DateTimeOffset.UtcNow);
    }

    public bool IsUnlocked => _isUnlocked;

    public async Task<bool> IsPinSetAsync() => await _storage.GetAsync(HashKey) is not null;

    public async Task<bool> IsBiometricEnabledAsync() =>
        string.Equals(await _storage.GetAsync(BiometricEnabledKey), "1", StringComparison.Ordinal);

    public async Task SetBiometricEnabledAsync(bool enabled)
    {
        if (enabled)
        {
            await _storage.SetAsync(BiometricEnabledKey, "1");
            _isUnlocked = false;   // nuevo factor: el próximo acceso debe autenticar
        }
        else
        {
            _storage.Remove(BiometricEnabledKey);
            if (!await IsPinSetAsync())
                _isUnlocked = false;
        }
    }

    public async Task SetPinAsync(string pin)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = DeriveKey(pin, salt);

        await _storage.SetAsync(SaltKey, Convert.ToBase64String(salt));
        await _storage.SetAsync(HashKey, Convert.ToBase64String(hash));
        await ResetFailuresAsync();

        // Definir el PIN no desbloquea: al entrar a la feature se pedirá.
        _isUnlocked = false;
    }

    public async Task RemovePinAsync()
    {
        _storage.Remove(HashKey);
        _storage.Remove(SaltKey);
        _storage.Remove(FailuresKey);
        _storage.Remove(LockedUntilKey);
        if (!await IsBiometricEnabledAsync())
            _isUnlocked = false;

        await Task.CompletedTask;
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
        var actual = DeriveKey(pin, Convert.FromBase64String(salt));

        if (CryptographicOperations.FixedTimeEquals(expected, actual))
        {
            await ResetFailuresAsync();
            _isUnlocked = true;
            return PinVerifyResult.Success;
        }

        var failures = await ReadFailuresAsync() + 1;
        var delay = Delays[Math.Min(failures - 1, Delays.Length - 1)];

        await _storage.SetAsync(FailuresKey, failures.ToString(CultureInfo.InvariantCulture));
        await _storage.SetAsync(
            LockedUntilKey,
            (_now() + delay).ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture));

        return PinVerifyResult.Failed;
    }

    public async Task<TimeSpan> GetRemainingLockoutAsync()
    {
        var raw = await _storage.GetAsync(LockedUntilKey);
        if (!long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var until))
            return TimeSpan.Zero;

        var remaining = DateTimeOffset.FromUnixTimeMilliseconds(until) - _now();
        return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
    }

    public void Unlock() => _isUnlocked = true;

    public void Lock() => _isUnlocked = false;

    private async Task<int> ReadFailuresAsync()
    {
        var raw = await _storage.GetAsync(FailuresKey);
        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : 0;
    }

    private async Task ResetFailuresAsync()
    {
        _storage.Remove(FailuresKey);
        _storage.Remove(LockedUntilKey);
        await Task.CompletedTask;
    }

    private static byte[] DeriveKey(string pin, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(pin, salt, Iterations, HashAlgorithmName.SHA256, KeySize);
}
