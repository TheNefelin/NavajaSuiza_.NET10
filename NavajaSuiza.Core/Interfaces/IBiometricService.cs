namespace NavajaSuiza.Core.Interfaces;

public interface IBiometricService
{
    /// <summary>El dispositivo tiene hardware biométrico compatible, aunque no haya biometría enrolada.</summary>
    Task<bool> IsBiometricHardwarePresentAsync();

    /// <summary>Hay biometría disponible para autenticar al usuario en la app.</summary>
    Task<bool> IsBiometricAvailableAsync();
}
