namespace NavajaSuiza.Core.Interfaces;

/// <summary>Actualización in-app a través de Google Play.</summary>
public interface IAppUpdateService
{
    /// <summary>Comprueba si hay una actualización flexible y, si la hay, inicia su descarga.
    /// Devuelve true si se inició el flujo; false si no había actualización o Play no está disponible.</summary>
    Task<bool> CheckAndStartAsync();
}
