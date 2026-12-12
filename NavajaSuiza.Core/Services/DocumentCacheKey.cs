using System.Security.Cryptography;
using System.Text;

namespace NavajaSuiza.Core.Services;

/// <summary>
/// Clave estable para cachear una conversión de documento: ruta, tamaño y fecha de
/// modificación. Si el archivo cambia, la clave cambia y no se reutiliza un PDF viejo.
/// </summary>
public static class DocumentCacheKey
{
    public static string ForFile(string path)
    {
        var info = new FileInfo(path);
        var raw = $"{info.FullName}|{info.Length}|{info.LastWriteTimeUtc.Ticks}";

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw))).ToLowerInvariant();
    }
}
