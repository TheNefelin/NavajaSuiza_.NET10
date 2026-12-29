namespace NavajaSuiza.Core.Interfaces;

/// <summary>Resultado de una comprobación de actualización in-app.</summary>
public enum AppUpdateCheckResult
{
    UpdateFlowStarted,
    NoUpdateAvailable,
    UpdateInProgress,
    Unavailable,
    CheckSkipped
}

/// <summary>Actualización in-app a través de Google Play.</summary>
public interface IAppUpdateService
{
    /// <summary>Comprueba si hay una actualización y, si corresponde, inicia o continúa su flujo.</summary>
    Task<AppUpdateCheckResult> CheckAndStartAsync(bool userInitiated = false);

    /// <summary>Registra el resultado del diálogo de actualización (solo Android).</summary>
    void HandleActivityResult(int requestCode, int resultCode);
}
