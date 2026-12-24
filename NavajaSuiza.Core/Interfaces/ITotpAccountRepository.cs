using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.Interfaces;

public interface ITotpAccountRepository
{
    Task<List<TotpAccount>> GetAllAsync();

    /// <summary>Agrega la cuenta; devuelve false si ya existe una con el mismo secreto.</summary>
    Task<bool> AddAsync(TotpAccount account);

    /// <summary>Reemplaza la cuenta original; devuelve false si no existe o el secreto choca con otra.</summary>
    Task<bool> UpdateAsync(TotpAccount original, TotpAccount updated);

    Task DeleteAsync(TotpAccount account);

    /// <summary>Cifra el repositorio heredado en texto plano al configurar el primer factor.</summary>
    Task EncryptIfNeededAsync(byte[]? dataKey);

    /// <summary>Descifra el repositorio al eliminar el último factor de desbloqueo.</summary>
    Task DecryptIfNeededAsync(byte[]? dataKey);
}
