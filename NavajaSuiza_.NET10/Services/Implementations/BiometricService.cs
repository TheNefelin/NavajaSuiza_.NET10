using Microsoft.Extensions.Logging;
using Microsoft.Maui.ApplicationModel;
using NavajaSuiza.Core.Interfaces;
#if ANDROID
using AndroidX.Biometric;
#endif

namespace NavajaSuiza_.NET10.Services.Implementations;

public class BiometricService : IBiometricService
{
    private readonly ILogger<BiometricService> _logger;

    public BiometricService(ILogger<BiometricService> logger) => _logger = logger;

    public Task<bool> IsBiometricHardwarePresentAsync()
    {
#if ANDROID
        var manager = BiometricManager.From(Platform.AppContext);
        var status = manager.CanAuthenticate(BiometricManager.Authenticators.BiometricWeak);
        _logger.LogInformation("Hardware biométrico: estado Android {Status}.", status);
        return Task.FromResult(
            status == BiometricManager.BiometricSuccess ||
            status == BiometricManager.BiometricErrorNoneEnrolled);
#else
        return Task.FromResult(false);
#endif
    }

    public Task<bool> IsBiometricAvailableAsync()
    {
#if ANDROID
        var manager = BiometricManager.From(Platform.AppContext);
        var status = manager.CanAuthenticate(BiometricManager.Authenticators.BiometricWeak);
        _logger.LogInformation("Disponibilidad biométrica para acceso: estado Android {Status}.", status);
        return Task.FromResult(status == BiometricManager.BiometricSuccess);
#else
        return Task.FromResult(false);
#endif
    }
}
