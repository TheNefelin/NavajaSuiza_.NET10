#if ANDROID
using Android.Gms.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.ApplicationModel;
using NavajaSuiza.Core.Interfaces;
using Xamarin.Google.Android.Play.Core.AppUpdate;
using Xamarin.Google.Android.Play.Core.AppUpdate.Install;
using Xamarin.Google.Android.Play.Core.AppUpdate.Install.Model;

namespace NavajaSuiza_.NET10.Platforms.Android.Services;

/// <summary>Actualización flexible de Google Play: descarga en segundo plano sin cortar el uso de la app.</summary>
public sealed class PlayAppUpdateService(ILogger<PlayAppUpdateService> logger) : IAppUpdateService
{
    private const int RequestCode = 9001;

    private IAppUpdateManager? _manager;
    private IInstallStateUpdatedListener? _listener;

    public async Task<bool> CheckAndStartAsync()
    {
        try
        {
            var activity = Platform.CurrentActivity;
            if (activity is null)
                return false;

            _manager ??= AppUpdateManagerFactory.Create(activity);
            var info = (AppUpdateInfo)await _manager.GetAppUpdateInfo();

            if (info.UpdateAvailability() != UpdateAvailability.UpdateAvailable ||
                !info.IsUpdateTypeAllowed(AppUpdateType.Flexible))
                return false;

            _listener ??= new DownloadedListener(this);
            _manager.RegisterListener(_listener);
            var options = AppUpdateOptions.DefaultOptions(AppUpdateType.Flexible);
            _manager.StartUpdateFlowForResult(info, activity, options, RequestCode);
            logger.LogInformation("Actualización flexible de Google Play iniciada");
            return true;
        }
        catch (Exception ex)
        {
            // Sin Play Services, sin cuenta o instalación externa (APK): simplemente no hay actualización in-app.
            logger.LogDebug(ex, "Comprobación de actualización de Google Play no disponible");
            return false;
        }
    }

    private void OnDownloaded()
    {
        try
        {
            if (_manager is not null)
            {
                var listener = _listener;
                if (listener is not null)
                {
                    _manager.UnregisterListener(listener);
                    _listener = null;
                }
                _ = _manager.CompleteUpdate();
            }
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "No se pudo completar la actualización descargada");
        }
    }

    private sealed class DownloadedListener(PlayAppUpdateService owner) : Java.Lang.Object, IInstallStateUpdatedListener
    {
        public void OnStateUpdate(InstallState? state)
        {
            if (state?.InstallStatus() == InstallStatus.Downloaded)
                owner.OnDownloaded();
        }
    }
}
#endif
