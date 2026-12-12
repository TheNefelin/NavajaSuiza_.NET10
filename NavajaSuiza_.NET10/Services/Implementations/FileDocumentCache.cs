using NavajaSuiza.Core.Interfaces;

namespace NavajaSuiza_.NET10.Services.Implementations;

/// <summary>
/// Caché en disco para los PDF convertidos. Vive en el directorio de caché del sistema,
/// con tope total (25 MB), expiración (7 días) y desalojo del más antiguo.
/// </summary>
public class FileDocumentCache : IDocumentCache
{
    private const long MaxBytes = 25 * 1024 * 1024;
    private static readonly TimeSpan MaxAge = TimeSpan.FromDays(7);

    private readonly string _directory;

    public FileDocumentCache()
    {
        _directory = Path.Combine(FileSystem.CacheDirectory, "doc-cache");
        Directory.CreateDirectory(_directory);
    }

    public Stream? TryGet(string key)
    {
        var path = PathFor(key);
        if (!File.Exists(path))
            return null;

        try
        {
            if (DateTime.UtcNow - File.GetLastWriteTimeUtc(path) > MaxAge)
            {
                TryDelete(path);
                return null;
            }

            var bytes = File.ReadAllBytes(path);
            File.SetLastWriteTimeUtc(path, DateTime.UtcNow);   // marca de uso reciente (LRU)
            return new MemoryStream(bytes);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public void Store(string key, byte[] content)
    {
        try
        {
            File.WriteAllBytes(PathFor(key), content);
            EnforceLimits();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // El caché nunca debe romper la apertura del documento.
        }
    }

    private void EnforceLimits()
    {
        var files = new DirectoryInfo(_directory)
            .GetFiles("*.pdf")
            .OrderByDescending(f => f.LastWriteTimeUtc)
            .ToList();

        var now = DateTime.UtcNow;
        long total = 0;

        foreach (var file in files)
        {
            total += file.Length;

            if (now - file.LastWriteTimeUtc > MaxAge || total > MaxBytes)
            {
                TryDelete(file.FullName);
                total -= file.Length;
            }
        }
    }

    private string PathFor(string key) => Path.Combine(_directory, key + ".pdf");

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Si no se puede borrar, se reintenta en la próxima limpieza.
        }
    }
}
