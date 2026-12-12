using NavajaSuiza.Core.Services;

namespace NavajaSuiza.Core.Interfaces;

public interface IDocumentOpenCoordinator
{
    /// <summary>
    /// Abre un documento. <paramref name="materializeAsync"/> solo se invoca si no hay
    /// caché y debe devolver el archivo local (o null si no se pudo obtener).
    /// </summary>
    Task OpenAsync(string cacheKey, string fileName, Func<Task<MaterializedDocument?>> materializeAsync);
}
