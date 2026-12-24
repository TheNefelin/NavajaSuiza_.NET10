#if ANDROID
using Android.App;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.ApplicationModel;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza_.NET10.Extensions;
using Xamarin.Google.Android.Play.Core.AppUpdate;
using Xamarin.Google.Android.Play.Core.AppUpdate.Install;
using Xamarin.Google.Android.Play.Core.AppUpdate.Install.Model;

namespace NavajaSuiza_.NET10.Platforms.Android.Services;

/// <summary>Actualización flexible de Google Play: descarga en segundo plano sin cortar el uso de la app.</summary>
public sealed class PlayAppUpdateService(ILogger<PlayAppUpdateService> logger, INavigationService navigation) : IAppUpdateService
{
    internal const int RequestCode = 9001;

    // Evita repeticiones cuando Android dispara OnResume varias veces seguidas.
    private static readonly TimeSpan AutoCheckInterval = TimeSpan.FromSeconds(10);

    private readonly ILogger<PlayAppUpdateService> _logger = logger;

    private IAppUpdateManager? _manager;
    private IInstallStateUpdatedListener? _listener;
    private global::Android.Gms.Tasks.IOnSuccessListener? _infoSuccessListener;
    private global::Android.Gms.Tasks.IOnFailureListener? _infoFailureListener;
    private PendingCheck? _pendingCheck;
    private bool _listenerRegistered;
    private bool _promptingInstall;
    private DateTimeOffset _lastCheck = DateTimeOffset.MinValue;

    public Task<bool> CheckAndStartAsync(bool userInitiated = false)
    {
        if (_pendingCheck is not null)
            return Task.FromResult(false);

        var now = DateTimeOffset.UtcNow;
        if (!userInitiated && now - _lastCheck < AutoCheckInterval)
            return Task.FromResult(false);
        _lastCheck = now;

        var activity = Platform.CurrentActivity;
        if (activity is null)
            return Task.FromResult(false);

        try
        {
            _manager ??= AppUpdateManagerFactory.Create(activity);
            _listener ??= new InstallStateListener(this);
            _infoSuccessListener ??= new InfoSuccessListener(this);
            _infoFailureListener ??= new InfoFailureListener(this);

            var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            _pendingCheck = new PendingCheck(activity, completion);

            // Listeners con Activity: Google Play los ejecuta en el hilo principal de la UI.
            _manager.GetAppUpdateInfo()
                .AddOnSuccessListener(activity, _infoSuccessListener)
                .AddOnFailureListener(activity, _infoFailureListener);

            return completion.Task;
        }
        catch (Exception ex)
        {
            // Sin Play Services, sin cuenta o instalación externa (APK): simplemente no hay actualización in-app.
            _pendingCheck = null;
            _logger.LogDebug(ex, "Comprobación de actualización de Google Play no disponible");
            return Task.FromResult(false);
        }
    }

    public void HandleActivityResult(int requestCode, int resultCode)
    {
        if (requestCode != RequestCode)
            return;

        if (resultCode == (int)Result.Ok)
            _logger.LogInformation("Actualización flexible de Google Play aceptada");
        else if (resultCode == (int)Result.Canceled)
            _logger.LogInformation("Actualización flexible de Google Play cancelada por el usuario");
        else if (resultCode == ActivityResult.ResultInAppUpdateFailed)
            _logger.LogWarning("Error en el flujo de actualización in-app de Google Play (código {ResultCode})", resultCode);
        else
            _logger.LogDebug("Resultado del flujo de actualización de Google Play: {ResultCode}", resultCode);
    }

    private void OnInfoSuccess(AppUpdateInfo info, Activity activity)
    {
        // Google pide comprobar descargas pendientes cada vez que la app vuelve a primer plano:
        // si el proceso murió tras descargar, el listener ya no está registrado.
        if (info.InstallStatus() == InstallStatus.Downloaded)
        {
            _logger.LogInformation("Actualización de Google Play descargada, pendiente de instalación");
            CompleteCheck(true);
            _ = PromptInstallAsync();
            return;
        }

        if (info.UpdateAvailability() == UpdateAvailability.UpdateAvailable &&
            info.IsUpdateTypeAllowed(AppUpdateType.Flexible))
        {
            try
            {
                EnsureListenerRegistered();
                var options = AppUpdateOptions.DefaultOptions(AppUpdateType.Flexible);
                var started = _manager!.StartUpdateFlowForResult(info, activity, options, RequestCode);
                _logger.LogInformation("Flujo flexible de Google Play iniciado: {Started}", started);
                CompleteCheck(started);
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "No se pudo iniciar el flujo flexible de Google Play");
                CompleteCheck(false);
            }
            return;
        }

        CompleteCheck(false);
    }

    private void OnInfoFailure(Java.Lang.Exception? error)
    {
        _logger.LogDebug(error, "Comprobación de actualización de Google Play no disponible");
        CompleteCheck(false);
    }

    private void OnDownloaded()
    {
        UnregisterListener();
        _ = PromptInstallAsync();
    }

    private async Task PromptInstallAsync()
    {
        if (_promptingInstall)
            return;

        _promptingInstall = true;
        try
        {
            var local = LocalizationResourceManager.Instance;
            var confirmed = await navigation.DisplayAlertConfirmAsync(
                local["AboutUpdateReadyTitleText"]?.ToString() ?? string.Empty,
                local["AboutUpdateReadyMessageText"]?.ToString() ?? string.Empty,
                local["AboutUpdateRestartText"]?.ToString() ?? string.Empty,
                local["CancelText"]?.ToString() ?? string.Empty);

            if (!confirmed)
            {
                _logger.LogInformation("Instalación de la actualización pospuesta por el usuario");
                return;
            }

            _logger.LogInformation("Completando la actualización descargada de Google Play");
            _manager?.CompleteUpdate();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "No se pudo completar la actualización descargada");
        }
        finally
        {
            _promptingInstall = false;
        }
    }

    private void CompleteCheck(bool result)
    {
        var pending = _pendingCheck;
        _pendingCheck = null;
        pending?.Completion.TrySetResult(result);
    }

    private void EnsureListenerRegistered()
    {
        if (_listenerRegistered || _manager is null || _listener is null)
            return;

        _manager.RegisterListener(_listener);
        _listenerRegistered = true;
    }

    private void UnregisterListener()
    {
        if (!_listenerRegistered || _manager is null || _listener is null)
            return;

        try
        {
            _manager.UnregisterListener(_listener);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "No se pudo desregistrar el listener de instalación");
        }
        finally
        {
            _listenerRegistered = false;
        }
    }

    private sealed record PendingCheck(Activity Activity, TaskCompletionSource<bool> Completion);

    private sealed class InfoSuccessListener(PlayAppUpdateService owner) : Java.Lang.Object, global::Android.Gms.Tasks.IOnSuccessListener
    {
        public void OnSuccess(Java.Lang.Object? result)
        {
            if (result is not AppUpdateInfo info || owner._pendingCheck is not { } pending)
            {
                owner.CompleteCheck(false);
                return;
            }

            owner.OnInfoSuccess(info, pending.Activity);
        }
    }

    private sealed class InfoFailureListener(PlayAppUpdateService owner) : Java.Lang.Object, global::Android.Gms.Tasks.IOnFailureListener
    {
        public void OnFailure(Java.Lang.Exception? error) => owner.OnInfoFailure(error);
    }

    private sealed class InstallStateListener(PlayAppUpdateService owner) : Java.Lang.Object, IInstallStateUpdatedListener
    {
        public void OnStateUpdate(InstallState? state)
        {
            var status = state?.InstallStatus();
            owner._logger.LogDebug("Estado de actualización de Google Play: {Status}", status);
            if (status == InstallStatus.Downloaded)
                owner.OnDownloaded();
        }
    }
}
#endif
