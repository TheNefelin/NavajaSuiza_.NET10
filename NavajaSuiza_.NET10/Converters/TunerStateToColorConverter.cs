using System.Globalization;
using NavajaSuiza.Core.Models;
using NavajaSuiza_.NET10.Pages.Components;

namespace NavajaSuiza_.NET10.Converters;

public class TunerStateToColorConverter : IValueConverter
{
    public object? Convert(object? value, Type? targetType, object? parameter, CultureInfo? culture)
    {
        return TunerPalette.ForState(value is TuningState state ? state : TuningState.Silent);
    }

    public object? ConvertBack(object? value, Type? targetType, object? parameter, CultureInfo? culture)
    {
        throw new NotSupportedException();
    }
}
