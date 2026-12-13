using NavajaSuiza.Core.Services;

namespace NavajaSuiza.Test;

public class DocumentCacheKeyTests
{
    [Fact]
    public void ForFile_SameContent_SameKey()
    {
        var first = Path.GetTempFileName();
        var second = Path.GetTempFileName();
        try
        {
            File.WriteAllText(first, "mismo contenido");
            File.WriteAllText(second, "mismo contenido");

            Assert.Equal(DocumentCacheKey.ForFile(first), DocumentCacheKey.ForFile(second));
        }
        finally
        {
            File.Delete(first);
            File.Delete(second);
        }
    }

    [Fact]
    public void ForFile_DifferentContent_DifferentKey()
    {
        var first = Path.GetTempFileName();
        var second = Path.GetTempFileName();
        try
        {
            File.WriteAllText(first, "uno");
            File.WriteAllText(second, "dos");

            Assert.NotEqual(DocumentCacheKey.ForFile(first), DocumentCacheKey.ForFile(second));
        }
        finally
        {
            File.Delete(first);
            File.Delete(second);
        }
    }
}
