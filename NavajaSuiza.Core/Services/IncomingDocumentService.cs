namespace NavajaSuiza.Core.Services;

/// <summary>
/// Puente para documentos entrantes ("Abrir con") del visor Test. Si la página
/// ya está suscrita se procesa al momento; si no, queda pendiente hasta que aparezca.
/// </summary>
public sealed class IncomingDocumentService
{
    private string? _pendingPath;

    /// <summary>Nombre del archivo que se está preparando, o null si no hay ninguno.</summary>
    public string? PreparingFileName { get; private set; }

    /// <summary>Se dispara al empezar a preparar un archivo; con nombre vacío indica que se canceló.</summary>
    public event Action<string>? DocumentPreparing;

    public event Action<string>? DocumentReceived;

    public void BeginPreparing(string fileName)
    {
        PreparingFileName = string.IsNullOrEmpty(fileName) ? null : fileName;
        DocumentPreparing?.Invoke(fileName);
    }

    public void Set(string path)
    {
        PreparingFileName = null;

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
