using System.Text.Json;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.Services;

/// <summary>
/// Guarda las cuentas 2FA en almacenamiento seguro (en Android, cifrado con el Keystore).
/// Con al menos un factor de desbloqueo activo, el JSON se cifra además con AES-GCM-256
/// bajo una clave de datos ligada al PIN y/o a la biometría: "v2." + base64(nonce||ct||tag).
/// </summary>
public sealed class TotpAccountRepository : ITotpAccountRepository
{
    public const string StorageKey = "totp_accounts";
    public const string EncryptedPrefix = "v2.";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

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

    public async Task<bool> AddAsync(TotpAccount account)
    {
        await _gate.WaitAsync();
        try
        {
            var accounts = await ReadAsync();
            if (accounts.Any(a => string.Equals(a.Secret, account.Secret, StringComparison.Ordinal)))
                return false;   // mismo secreto = misma cuenta

            accounts.Add(account);
            await WriteAsync(accounts);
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
                a.Secret == original.Secret &&
                a.Issuer == original.Issuer &&
                a.AccountName == original.AccountName);

            if (index < 0)
                return false;

            if (accounts.Any(a => a.Secret == updated.Secret && a != accounts[index]))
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
                a.Secret == account.Secret);

            await WriteAsync(accounts);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task EncryptIfNeededAsync(byte[]? dataKey)
    {
        if (dataKey is null)
            return;

        await _gate.WaitAsync();
        try
        {
            var raw = await _secureStorage.GetAsync(StorageKey);
            if (string.IsNullOrWhiteSpace(raw) || raw.StartsWith(EncryptedPrefix, StringComparison.Ordinal))
                return;

            await StoreRawAsync(EncryptedPrefix + AesGcmCrypto.Encrypt(dataKey, raw));
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task DecryptIfNeededAsync(byte[]? dataKey)
    {
        if (dataKey is null)
            return;

        await _gate.WaitAsync();
        try
        {
            var raw = await _secureStorage.GetAsync(StorageKey);
            if (raw is null || !raw.StartsWith(EncryptedPrefix, StringComparison.Ordinal))
                return;

            await StoreRawAsync(AesGcmCrypto.DecryptString(dataKey, raw[EncryptedPrefix.Length..]));
        }
        finally
        {
            _gate.Release();
        }
    }

    // Un JSON corrupto se propaga (JsonException/ CryptographicException) en vez de devolver
    // vacío: así una escritura posterior no pisa datos que quizá se puedan recuperar.
    private async Task<List<TotpAccount>> ReadAsync()
    {
        var raw = await _secureStorage.GetAsync(StorageKey);
        if (string.IsNullOrWhiteSpace(raw))
            return [];

        string json;
        if (raw.StartsWith(EncryptedPrefix, StringComparison.Ordinal))
        {
            var key = RequireDataKey();
            json = AesGcmCrypto.DecryptString(key, raw[EncryptedPrefix.Length..]);
        }
        else
        {
            // Repositorio heredado en texto plano: si ya existe un factor de
            // desbloqueo configurado, solo se puede leer con la sesión desbloqueada.
            if (_lockService is not null && _lockService.DataKey is null &&
                (await _lockService.IsPinSetAsync() || await _lockService.IsBiometricEnabledAsync()))
            {
                throw new InvalidOperationException(
                    "Sesión bloqueada: no se pueden leer los secretos 2FA.");
            }

            json = raw;
        }

        return JsonSerializer.Deserialize<List<TotpAccount>>(json, JsonOptions) ?? [];
    }

    private async Task WriteAsync(List<TotpAccount> accounts)
    {
        var json = JsonSerializer.Serialize(accounts, JsonOptions);
        var payload = _lockService?.DataKey is { } key
            ? EncryptedPrefix + AesGcmCrypto.Encrypt(key, json)
            : await EnsurePlaintextAllowedAsync(json);

        await StoreRawAsync(payload);
    }

    private async Task<string> EnsurePlaintextAllowedAsync(string json)
    {
        if (_lockService is not null &&
            (await _lockService.IsPinSetAsync() || await _lockService.IsBiometricEnabledAsync()))
            throw new InvalidOperationException("Sesión bloqueada: no se pueden modificar los secretos 2FA.");

        return json;
    }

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
