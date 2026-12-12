using CommunityToolkit.Mvvm.ComponentModel;

namespace NavajaSuiza.Core.Models;

public enum DocumentSessionState
{
    Idle,
    Loading,
    Ready,
    Failed
}

/// <summary>
/// Sesión del documento que muestra el visor (singleton). El visor se suscribe y
/// reacciona a los cambios de estado, así sobrevive a recreaciones de la página.
/// Es la dueña del stream: lo libera al iniciar otra carga o al limpiar.
/// </summary>
public partial class DocumentSession : ObservableObject
{
    [ObservableProperty]
    public partial DocumentSessionState State { get; set; }

    [ObservableProperty]
    public partial Stream? PdfStream { get; set; }

    [ObservableProperty]
    public partial string FileName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string StatusText { get; set; } = string.Empty;

    public void BeginLoading(string fileName, string statusText = "")
    {
        PdfStream?.Dispose();
        PdfStream = null;
        FileName = fileName;
        StatusText = statusText;
        State = DocumentSessionState.Loading;
    }

    public void Complete(Stream stream, string fileName)
    {
        PdfStream = stream;
        FileName = fileName;
        StatusText = string.Empty;
        State = DocumentSessionState.Ready;
    }

    public void Fail(string fileName)
    {
        PdfStream?.Dispose();
        PdfStream = null;
        FileName = fileName;
        StatusText = string.Empty;
        State = DocumentSessionState.Failed;
    }

    public void Clear()
    {
        PdfStream?.Dispose();
        PdfStream = null;
        FileName = string.Empty;
        StatusText = string.Empty;
        State = DocumentSessionState.Idle;
    }
}
