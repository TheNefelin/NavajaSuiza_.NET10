using System.Text.Json;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.Services;

/// <summary>
/// Guarda las cuentas 2FA como JSON en almacenamiento seguro
/// (en Android, cifrado con el Keystore). Nunca en texto plano.
/// </summary>
public sealed class TotpAccountRepository : ITotpAccountRepository
{
    public const string StorageKey = "totp_accounts";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ISecureStorageService _secureStorage;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public TotpAccountRepository(ISecureStorageService secureStorage)
    {
        _secureStorage = secureStorage;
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

    // Un JSON corrupto se propaga (JsonException) en vez de devolver vacío:
    // así una escritura posterior no pisa datos que quizá se puedan recuperar.
    private async Task<List<TotpAccount>> ReadAsync()
    {
        var json = await _secureStorage.GetAsync(StorageKey);
        if (string.IsNullOrWhiteSpace(json))
            return [];

        return JsonSerializer.Deserialize<List<TotpAccount>>(json, JsonOptions) ?? [];
    }

    private async Task WriteAsync(List<TotpAccount> accounts)
    {
        var json = JsonSerializer.Serialize(accounts, JsonOptions);
        await _secureStorage.SetAsync(StorageKey, json);

        // Verifica que el almacenamiento conservó el dato (el Keystore puede fallar en silencio).
        var stored = await _secureStorage.GetAsync(StorageKey);
        if (!string.Equals(stored, json, StringComparison.Ordinal))
            throw new InvalidOperationException("El almacenamiento seguro no conservó los datos 2FA.");
    }
}
