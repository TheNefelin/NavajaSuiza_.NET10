using System.Security.Cryptography;

namespace NavajaSuiza.Core.Services;

/// <summary>
/// Clave de caché por contenido: el mismo archivo acierta sin importar la ruta,
/// el nombre temporal o la fecha de copia.
/// </summary>
public static class DocumentCacheKey
{
    public static string ForFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }
}
