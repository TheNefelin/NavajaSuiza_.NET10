namespace NavajaSuiza.Core.Interfaces;

/// <summary>Actualización in-app a través de Google Play.</summary>
public interface IAppUpdateService
{
    /// <summary>Comprueba si hay una actualización descargada pendiente de instalar o una actualización flexible
    /// disponible y, si la hay, ofrece instalarla o inicia su descarga.
    /// Devuelve true si se presentó alguna acción al usuario; false si no había actualización o Play no está disponible.</summary>
    Task<bool> CheckAndStartAsync(bool userInitiated = false);

    /// <summary>Registra el resultado del diálogo de actualización (solo Android).</summary>
    void HandleActivityResult(int requestCode, int resultCode);
}
