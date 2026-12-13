namespace NavajaSuiza.Core.Interfaces;

public interface IDocumentCache
{
    /// <summary>Devuelve el PDF cacheado para la clave, o <c>null</c> si no existe o expiró.</summary>
    Stream? TryGet(string key);

    /// <summary>Guarda el PDF para la clave. Nunca lanza: el caché no debe romper la apertura.</summary>
    void Store(string key, byte[] content);
}
