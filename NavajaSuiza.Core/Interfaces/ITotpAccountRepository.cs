using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.Interfaces;

public interface ITotpAccountRepository
{
    Task<List<TotpAccount>> GetAllAsync();

    /// <summary>Agrega la cuenta; devuelve false si ya existe una con el mismo secreto.</summary>
    Task<bool> AddAsync(TotpAccount account);

    Task DeleteAsync(TotpAccount account);
}
