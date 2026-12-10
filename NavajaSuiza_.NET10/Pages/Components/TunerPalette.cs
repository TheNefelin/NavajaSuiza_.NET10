using Microsoft.Maui.Graphics;
using NavajaSuiza.Core.Models;

namespace NavajaSuiza_.NET10.Pages.Components;

public static class TunerPalette
{
    public static readonly Color InTune = Color.FromArgb("#4CAF50");
    public static readonly Color Close = Color.FromArgb("#FF990A");
    public static readonly Color Off = Color.FromArgb("#FF0000");
    public static readonly Color Silent = Color.FromArgb("#999999");

    public static Color ForState(TuningState state) => state switch
    {
        TuningState.InTune => InTune,
        TuningState.Close => Close,
        TuningState.Off => Off,
        _ => Silent
    };
}
