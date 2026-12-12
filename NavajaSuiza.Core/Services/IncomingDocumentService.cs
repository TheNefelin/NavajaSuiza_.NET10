namespace NavajaSuiza.Core.Services;

/// <summary>
/// Puente para documentos entrantes ("Abrir con") del visor Test. Si la página
/// ya está suscrita se procesa al momento; si no, queda pendiente hasta que aparezca.
/// </summary>
public sealed class IncomingDocumentService
{
    private string? _pendingPath;

    /// <summary>Se dispara al empezar a preparar un archivo; con nombre vacío indica que se canceló.</summary>
    public event Action<string>? DocumentPreparing;

    public event Action<string>? DocumentReceived;

    public void BeginPreparing(string fileName) => DocumentPreparing?.Invoke(fileName);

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
