using NavajaSuiza.Core;

namespace NavajaSuiza.Test;

public class AppConstantsTests
{
    [Fact]
    public void Metronome_DefaultBPM_Is120()
    {
        Assert.Equal(120, AppConstants.Metronome.DEFAULT_BPM);
    }

    [Fact]
    public void Metronome_DefaultTimeSignature_Is44()
    {
        Assert.Equal("4/4", AppConstants.Metronome.DEFAULT_TIME_SIGNATURE);
    }

    [Fact]
    public void Instruments_LoadingDelayMs_Is500()
    {
        Assert.Equal(500, AppConstants.Instruments.LOADING_DELAY_MS);
    }
}
