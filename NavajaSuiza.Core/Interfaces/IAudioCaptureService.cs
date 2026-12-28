namespace NavajaSuiza.Core.Interfaces;

public interface IAudioCaptureService
{
    bool IsCapturing { get; }

    event EventHandler? CaptureFailed;

    /// <summary>Pide permiso e inicia la captura. El callback entrega (buffer, cantidad) en un hilo de fondo.</summary>
    Task<bool> StartAsync(int sampleRate, Action<short[], int> onBuffer);

    Task StopAsync();
}
