namespace NavajaSuiza.Core.Models;

/// <summary>Nota musical más cercana a una frecuencia, con su desviación en cents.</summary>
public readonly record struct NoteInfo(int MidiNote, string Name, int Octave, double Cents)
{
    public string Display => $"{Name}{Octave}";
}
