using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.Interfaces;

public interface ITotpAccountRepository
{
    Task<List<TotpAccount>> GetAllAsync();

    /// <summary>Comprueba si el secreto ya existe sin exponer cuentas ni exigir sesión desbloqueada.</summary>
    Task<bool> ContainsSecretAsync(string secret);

    /// <summary>Agrega la cuenta; devuelve false si ya existe una con el mismo secreto.</summary>
    Task<bool> AddAsync(TotpAccount account);

    /// <summary>Reemplaza la cuenta original; devuelve false si no existe o el secreto choca con otra.</summary>
    Task<bool> UpdateAsync(TotpAccount original, TotpAccount updated);

    Task DeleteAsync(TotpAccount account);

    /// <summary>Migra el formato v2 legado a SecureStorage después de autenticar al usuario.</summary>
    Task MigrateLegacyEncryptionAsync(byte[]? dataKey);
}
