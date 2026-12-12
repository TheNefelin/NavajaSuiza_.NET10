namespace NavajaSuiza.Core.Services;

/// <summary>
/// Puente para documentos entrantes ("Abrir con") del visor Test. Si la página
/// ya está suscrita se procesa al momento; si no, queda pendiente hasta que aparezca.
/// </summary>
public sealed class TestIncomingDocumentService
{
    private string? _pendingPath;

    public event Action<string>? DocumentReceived;

    public void Set(string path)
    {
        var handler = DocumentReceived;
        if (handler is null)
        {
            _pendingPath = path;
            return;
        }

        handler.Invoke(path);
    }

    public string? Take()
    {
        var path = _pendingPath;
        _pendingPath = null;
        return path;
    }
}
