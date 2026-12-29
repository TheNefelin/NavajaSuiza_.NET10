using System.Text.Json;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.Services;

/// <summary>
/// Guarda las cuentas 2FA en SecureStorage, protegido por la plataforma.
/// Solo descifra y migra el formato v2 ligado a factores de versiones anteriores.
/// </summary>
public sealed class TotpAccountRepository : ITotpAccountRepository
{
    public const string StorageKey = "totp_accounts";
    public const string EncryptedPrefix = "v2.";

    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ISecureStorageService _secureStorage;
    private readonly IAppLockService? _lockService;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public TotpAccountRepository(ISecureStorageService secureStorage, IAppLockService? lockService = null)
    {
        _secureStorage = secureStorage;
        _lockService = lockService;
    }

    public async Task<List<TotpAccount>> GetAllAsync()
    {
        await _gate.WaitAsync();
        try
        {
            return await ReadAsync();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<bool> ContainsSecretAsync(string secret)
    {
        var normalized = NormalizeSecret(secret);
        await _gate.WaitAsync();
        try
        {
            var raw = await _secureStorage.GetAsync(StorageKey);
            // Los datos v2. cifrados no se pueden inspeccionar sin autenticar: el duplicado
            // lo detecta igualmente AddAsync tras la migración.
            if (string.IsNullOrWhiteSpace(raw) || raw.StartsWith(EncryptedPrefix, StringComparison.Ordinal))
                return false;

            try
            {
                var accounts = JsonSerializer.Deserialize<List<TotpAccount>>(raw, _jsonOptions) ?? [];
                return accounts.Any(a => SameSecret(a.Secret, normalized));
            }
            catch (JsonException)
            {
                return false;   // el guardado propagará el error de formato
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<bool> AddAsync(TotpAccount account)
    {
        await _gate.WaitAsync();
        try
        {
            var accounts = await ReadAsync(allowAddWhenLocked: true);
            if (accounts.Any(a => SameSecret(a.Secret, account.Secret)))
                return false;   // mismo secreto = misma cuenta

            accounts.Add(account);
            await WriteAsync(accounts, allowAddWhenLocked: true);
            return true;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<bool> UpdateAsync(TotpAccount original, TotpAccount updated)
    {
        await _gate.WaitAsync();
        try
        {
            var accounts = await ReadAsync();
            var index = accounts.FindIndex(a =>
                SameSecret(a.Secret, original.Secret) &&
                a.Issuer == original.Issuer &&
                a.AccountName == original.AccountName);

            if (index < 0)
                return false;

            if (accounts.Any(a => SameSecret(a.Secret, updated.Secret) && a != accounts[index]))
                return false;   // el secreto nuevo ya pertenece a otra cuenta

            accounts[index] = updated;
            await WriteAsync(accounts);
            return true;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task DeleteAsync(TotpAccount account)
    {
        await _gate.WaitAsync();
        try
        {
            var accounts = await ReadAsync();
            accounts.RemoveAll(a =>
                a.Issuer == account.Issuer &&
                a.AccountName == account.AccountName &&
                SameSecret(a.Secret, account.Secret));

            await WriteAsync(accounts);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task MigrateLegacyEncryptionAsync(byte[]? dataKey)
    {
        await _gate.WaitAsync();
        try
        {
            var raw = await _secureStorage.GetAsync(StorageKey);
            if (raw is null || !raw.StartsWith(EncryptedPrefix, StringComparison.Ordinal))
            {
                if (_lockService is not null)
                    await _lockService.ClearLegacyDataKeyAsync();
                return;
            }

            if (dataKey is null)
                throw new InvalidOperationException("Se requiere la clave heredada para migrar el repositorio 2FA.");

            var json = AesGcmCrypto.DecryptString(dataKey, raw[EncryptedPrefix.Length..]);
            _ = JsonSerializer.Deserialize<List<TotpAccount>>(json, _jsonOptions)
                ?? throw new JsonException("El repositorio 2FA heredado está vacío o no es válido.");

            await StoreRawAsync(json);
            if (_lockService is not null)
                await _lockService.ClearLegacyDataKeyAsync();
        }
        finally
        {
            _gate.Release();
        }
    }

    // Un JSON corrupto se propaga (JsonException/ CryptographicException) en vez de devolver
    // vacío: así una escritura posterior no pisa datos que quizá se puedan recuperar.
    private async Task<List<TotpAccount>> ReadAsync(bool allowAddWhenLocked = false)
    {
        var raw = await _secureStorage.GetAsync(StorageKey);
        if (string.IsNullOrWhiteSpace(raw))
            return [];

        if (!allowAddWhenLocked && _lockService is not null && !_lockService.IsUnlocked &&
            (await _lockService.IsPinSetAsync() || await _lockService.IsBiometricEnabledAsync()))
        {
            throw new InvalidOperationException("Sesión bloqueada: no se pueden leer los secretos 2FA.");
        }

        if (raw.StartsWith(EncryptedPrefix, StringComparison.Ordinal))
        {
            var key = RequireDataKey();
            var json = AesGcmCrypto.DecryptString(key, raw[EncryptedPrefix.Length..]);
            var accounts = JsonSerializer.Deserialize<List<TotpAccount>>(json, _jsonOptions) ?? [];
            await StoreRawAsync(json);
            if (_lockService is not null)
                await _lockService.ClearLegacyDataKeyAsync();
            return accounts;
        }

        var plainAccounts = JsonSerializer.Deserialize<List<TotpAccount>>(raw, _jsonOptions) ?? [];
        if (_lockService is not null)
            await _lockService.ClearLegacyDataKeyAsync();
        return plainAccounts;
    }

    private async Task WriteAsync(List<TotpAccount> accounts, bool allowAddWhenLocked = false)
    {
        var json = JsonSerializer.Serialize(accounts, _jsonOptions);
        if (!allowAddWhenLocked && _lockService is not null && !_lockService.IsUnlocked &&
            (await _lockService.IsPinSetAsync() || await _lockService.IsBiometricEnabledAsync()))
        {
            throw new InvalidOperationException("Sesión bloqueada: no se pueden modificar los secretos 2FA.");
        }

        await StoreRawAsync(json);
    }

    private static string NormalizeSecret(string? secret) => secret?.Trim().ToUpperInvariant() ?? string.Empty;

    private static bool SameSecret(string? left, string? right) =>
        string.Equals(NormalizeSecret(left), NormalizeSecret(right), StringComparison.Ordinal);

    private byte[] RequireDataKey() =>
        _lockService?.DataKey ??
        throw new InvalidOperationException("Sesión bloqueada: no se pueden leer los secretos 2FA.");

    private async Task StoreRawAsync(string payload)
    {
        await _secureStorage.SetAsync(StorageKey, payload);

        // Verifica que el almacenamiento conservó el dato (el Keystore puede fallar en silencio).
        var stored = await _secureStorage.GetAsync(StorageKey);
        if (!string.Equals(stored, payload, StringComparison.Ordinal))
            throw new InvalidOperationException("El almacenamiento seguro no conservó los datos 2FA.");
    }
}
