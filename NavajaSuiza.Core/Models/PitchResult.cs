namespace NavajaSuiza.Core.Models;

/// <summary>Resultado de una estimación de tono sobre un bloque de audio.</summary>
/// <param name="FrequencyHz">Frecuencia fundamental estimada en Hz (0 si no hay tono).</param>
/// <param name="Clarity">Confianza de la estimación, de 0 a 1.</param>
public readonly record struct PitchResult(double FrequencyHz, double Clarity)
{
    public bool HasPitch => FrequencyHz > 0 && Clarity > 0;
}
