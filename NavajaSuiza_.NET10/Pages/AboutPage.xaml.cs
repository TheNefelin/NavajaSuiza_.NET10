using CommunityToolkit.Maui.Storage;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using NavajaSuiza.Core;
using NavajaSuiza_.NET10.Diagnostics;
using NavajaSuiza_.NET10.Extensions;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza_.NET10.Pages;

public partial class AboutPage : ContentPage
{
    private const string DiagnosticsMimeType = "text/plain";

    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<AboutPage> _logger;
    private bool _isBusy;

    public AboutPage(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;
        _logger = serviceProvider.GetRequiredService<ILogger<AboutPage>>();
        BindingContext = _serviceProvider.GetRequiredService<AboutViewModel>();
#if ANDROID
        CheckUpdateButton.IsVisible = true;
#endif
    }

    private async void OnCheckUpdateClicked(object? sender, EventArgs e)
    {
        if (_isBusy)
            return;

        _isBusy = true;
        try
        {
            var result = await _serviceProvider.GetRequiredService<IAppUpdateService>().CheckAndStartAsync(userInitiated: true);
            var local = LocalizationResourceManager.Instance;
            var messageKey = result switch
            {
                AppUpdateCheckResult.NoUpdateAvailable => "AboutNoUpdateText",
                AppUpdateCheckResult.UpdateInProgress => "AboutUpdateInProgressText",
                AppUpdateCheckResult.Unavailable => "AboutUpdateUnavailableText",
                _ => null
            };

            if (messageKey is not null)
            {
                await DisplayAlertAsync(
                    local["AboutCheckUpdateText"]?.ToString() ?? string.Empty,
                    local[messageKey]?.ToString() ?? string.Empty,
                    local["CommonOkText"]?.ToString() ?? string.Empty);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo comprobar si hay actualizaciones.");
            await ShowActionFailedAsync();
        }
        finally
        {
            _isBusy = false;
        }
    }

    private async void OnViewDiagnosticsClicked(object? sender, EventArgs e)
    {
        if (_isBusy)
            return;

        _isBusy = true;
        try
        {
            var path = DiagnosticsPaths.LogFilePath;
            if (!await EnsureLogExistsAsync(path))
                return;

            await _serviceProvider.GetRequiredService<INavigationService>().PushAsync("TextReaderPage", path);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudieron abrir los diagnósticos.");
            await ShowActionFailedAsync();
        }
        finally
        {
            _isBusy = false;
        }
    }

    private async void OnShareDiagnosticsClicked(object? sender, EventArgs e)
    {
        if (_isBusy)
            return;

        _isBusy = true;
        try
        {
            var path = DiagnosticsPaths.LogFilePath;
            if (!await EnsureLogExistsAsync(path))
                return;

            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = LocalizationResourceManager.Instance["AboutShareDiagnosticsText"]?.ToString() ?? string.Empty,
                File = new ShareFile(path, DiagnosticsMimeType)
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo compartir el diagnóstico.");
            await ShowActionFailedAsync();
        }
        finally
        {
            _isBusy = false;
        }
    }

    private async void OnSaveDiagnosticsClicked(object? sender, EventArgs e)
    {
        if (_isBusy)
            return;

        _isBusy = true;
        try
        {
            var local = LocalizationResourceManager.Instance;

            var path = DiagnosticsPaths.LogFilePath;
            if (!await EnsureLogExistsAsync(path))
                return;

            using var stream = File.OpenRead(path);
            var result = await FileSaver.Default.SaveAsync(Path.GetFileName(path), stream, CancellationToken.None);

            if (result.IsSuccessful || result.IsCancelled)
                return;

            _logger.LogWarning("FileSaver no pudo guardar el archivo de diagnóstico.");
            await DisplayAlertAsync(
                local["DiagnosticsSaveErrorTitleText"]?.ToString() ?? string.Empty,
                local["DiagnosticsSaveErrorText"]?.ToString() ?? string.Empty,
                local["CommonOkText"]?.ToString() ?? string.Empty);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo guardar el diagnóstico.");
            await ShowActionFailedAsync();
        }
        finally
        {
            _isBusy = false;
        }
    }

    private async void OnShareAppClicked(object? sender, EventArgs e)
    {
        if (_isBusy)
            return;

        _isBusy = true;
        try
        {
            var title = LocalizationResourceManager.Instance["AboutShareAppText"]?.ToString() ?? "Navaja Suiza";
            await Share.Default.RequestAsync(new ShareTextRequest
            {
                Title = title,
                Text = AppConstants.About.PlayStoreUrl
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo compartir la aplicación.");
            await ShowActionFailedAsync();
        }
        finally
        {
            _isBusy = false;
        }
    }

    private Task ShowActionFailedAsync() => DisplayAlertAsync(
        LocalizationResourceManager.Instance["AboutActionFailedTitleText"]?.ToString() ?? string.Empty,
        LocalizationResourceManager.Instance["AboutActionFailedText"]?.ToString() ?? string.Empty,
        LocalizationResourceManager.Instance["CommonOkText"]?.ToString() ?? string.Empty);

    private async Task<bool> EnsureLogExistsAsync(string path)
    {
        if (File.Exists(path))
            return true;

        var local = LocalizationResourceManager.Instance;
        await DisplayAlertAsync(
            local["DiagnosticsNoLogTitleText"]?.ToString() ?? string.Empty,
            local["DiagnosticsNoLogText"]?.ToString() ?? string.Empty,
            local["CommonOkText"]?.ToString() ?? string.Empty);
        return false;
    }
}
