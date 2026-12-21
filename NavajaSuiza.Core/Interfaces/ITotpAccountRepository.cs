using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.Interfaces;

public interface ITotpAccountRepository
{
    Task<List<TotpAccount>> GetAllAsync();

    Task AddAsync(TotpAccount account);

    Task DeleteAsync(TotpAccount account);
}
