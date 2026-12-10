using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.Services;

/// <summary>Convierte una frecuencia en la nota temperada más cercana y su desviación en cents.</summary>
public static class NoteMapper
{
    public const double A4 = 440.0;

    private static readonly string[] Names = { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" };

    public static NoteInfo Map(double frequencyHz, double a4 = A4)
    {
        if (frequencyHz <= 0 || double.IsNaN(frequencyHz) || double.IsInfinity(frequencyHz))
            return new NoteInfo(0, "-", 0, 0);

        var midi = 69 + 12 * Math.Log2(frequencyHz / a4);
        var nearest = (int)Math.Round(midi);
        var cents = (midi - nearest) * 100;

        return FromMidi(nearest) with { Cents = cents };
    }

    public static NoteInfo FromMidi(int midi)
    {
        var index = ((midi % 12) + 12) % 12;
        var octave = (int)Math.Floor(midi / 12.0) - 1;

        return new NoteInfo(midi, Names[index], octave, 0);
    }
}
