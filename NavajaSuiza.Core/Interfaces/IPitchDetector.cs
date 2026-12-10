using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.Interfaces;

public interface IPitchDetector
{
    PitchResult Detect(ReadOnlySpan<float> samples, int sampleRate);
}
