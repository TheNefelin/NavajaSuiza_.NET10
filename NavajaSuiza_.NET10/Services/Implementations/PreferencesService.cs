using NavajaSuiza.Core.Interfaces;

namespace NavajaSuiza_.NET10.Services.Implementations;

public class PreferencesService : IPreferencesService
{
    public double GetDouble(string key, double defaultValue) =>
        Preferences.Default.Get(key, defaultValue);

    public void SetDouble(string key, double value) =>
        Preferences.Default.Set(key, value);
}
