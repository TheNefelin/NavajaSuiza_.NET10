namespace NavajaSuiza.Core.Interfaces;

public interface IPreferencesService
{
    double GetDouble(string key, double defaultValue);

    void SetDouble(string key, double value);
}
