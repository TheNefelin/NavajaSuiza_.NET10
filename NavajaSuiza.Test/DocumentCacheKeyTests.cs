using NavajaSuiza.Core.Services;

namespace NavajaSuiza.Test;

public class DocumentCacheKeyTests
{
    [Fact]
    public void ForFile_IsStableWhileFileDoesNotChange()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, "contenido");

            var first = DocumentCacheKey.ForFile(path);
            var second = DocumentCacheKey.ForFile(path);

            Assert.Equal(first, second);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void ForFile_ChangesWhenContentChanges()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, "contenido");
            var first = DocumentCacheKey.ForFile(path);

            File.WriteAllText(path, "contenido distinto y más largo");
            File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddSeconds(5));

            var second = DocumentCacheKey.ForFile(path);

            Assert.NotEqual(first, second);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
