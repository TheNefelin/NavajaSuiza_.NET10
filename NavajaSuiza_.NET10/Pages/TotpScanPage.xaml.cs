using System.ComponentModel;
using System.Diagnostics;
using BarcodeScanning;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NavajaSuiza_.NET10.Extensions;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Services;

namespace NavajaSuiza_.NET10.Pages;

public partial class TotpScanPage : ContentPage
{
    private const int PollDelayMs = 250;
    private const int RetryDelayMs = 2000;
    private const int GiveUpDelayMs = 6000;

    private readonly INavigationService _navigationService;
    private readonly ITotpAccountRepository _repository;
    private readonly ILogger<TotpScanPage> _logger;
    private readonly Stopwatch _startupStopwatch = new();

    private bool _isHandling;
    private bool _appeared;
    private bool _cameraReady;
    private int _startupGeneration;
    private string? _lastRejected;

    public TotpScanPage(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _navigationService = serviceProvider.GetRequiredService<INavigationService>();
        _repository = serviceProvider.GetRequiredService<ITotpAccountRepository>();
        _logger = serviceProvider.GetRequiredService<ILogger<TotpScanPage>>();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_appeared)
            return;

        _appeared = true;
        _cameraReady = false;
        var generation = ++_startupGeneration;

        ProcessingOverlay.IsVisible = true;
        TorchButton.IsVisible = false;
        Camera.PropertyChanged += OnCameraPropertyChanged;
        _startupStopwatch.Restart();
        _logger.LogInformation("Escaner: iniciando camara");

        var status = await Permissions.RequestAsync<Permissions.Camera>();
        if (!_appeared || generation != _startupGeneration)
            return;

        _logger.LogInformation("Escaner: permiso {Status}", status);

        if (status != PermissionStatus.Granted)
        {
            ProcessingOverlay.IsVisible = false;
            var local = LocalizationResourceManager.Instance;
            await DisplayAlertAsync(
                string.Empty,
                local["TotpCameraPermissionText"]?.ToString(),
                local["CommonOkText"]?.ToString());

            await _navigationService.PopAsync();
            return;
        }

        _isHandling = false;
        Camera.CameraEnabled = true;
        _logger.LogInformation("Escaner: camara activada");

        WatchCameraStartup(generation);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        _appeared = false;
        _startupGeneration++;
        Camera.PropertyChanged -= OnCameraPropertyChanged;

        SetTorch(false);
        Camera.CameraEnabled = false;
    }

    /// <summary>
    /// La librería no expone un evento de "cámara lista": se detecta por CurrentZoomFactor
    /// (publicado al abrirse la cámara) o por la primera detección, con un reintento y un
    /// margen final para que el spinner nunca quede colgado.
    /// </summary>
    private void WatchCameraStartup(int generation)
    {
        var waited = 0;
        var retried = false;

        Dispatcher.StartTimer(TimeSpan.FromMilliseconds(PollDelayMs), () =>
        {
            if (!_appeared || generation != _startupGeneration)
                return false;

            if (_cameraReady || Camera.CurrentZoomFactor > 0)
            {
                MarkCameraReady();
                return false;
            }

            waited += PollDelayMs;

            if (!retried && waited >= RetryDelayMs)
            {
                retried = true;
                _logger.LogWarning("Escaner: reintentando arranque de camara");
                Camera.CameraEnabled = false;
                Camera.CameraEnabled = true;
            }

            if (waited >= GiveUpDelayMs)
            {
                ProcessingOverlay.IsVisible = false;
                _logger.LogWarning("Escaner: camara no confirmada tras {Ms} ms", waited);
                return false;
            }

            return true;
        });
    }

    private void OnCameraPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(Camera.CurrentZoomFactor) || Camera.CurrentZoomFactor <= 0)
            return;

        if (MainThread.IsMainThread)
            MarkCameraReady();
        else
            Dispatcher.Dispatch(MarkCameraReady);
    }

    private void MarkCameraReady()
    {
        if (_cameraReady)
            return;

        _cameraReady = true;
        ProcessingOverlay.IsVisible = false;
        TorchButton.IsVisible = true;
        _logger.LogInformation("Escaner: camara lista ({Ms} ms)", _startupStopwatch.ElapsedMilliseconds);
    }

    private void OnTorchClicked(object? sender, EventArgs e)
    {
        if (_cameraReady)
            SetTorch(!Camera.TorchOn);
    }

    private void SetTorch(bool on)
    {
        if (!on && !Camera.TorchOn)
            return;

        try
        {
            Camera.TorchOn = on;
            TorchButton.BackgroundColor = on
                ? Color.FromArgb("#CCFF9800")
                : Color.FromArgb("#80000000");
            _logger.LogInformation("Escaner: linterna {State}", on ? "encendida" : "apagada");
        }
        catch (Exception ex)
        {
            Camera.TorchOn = false;
            TorchButton.BackgroundColor = Color.FromArgb("#80000000");
            _logger.LogWarning(ex, "Escaner: linterna no disponible");
        }
    }

    private void OnDetectionFinished(object? sender, OnDetectionFinishedEventArg e)
    {
        // La detección llega en el hilo de la cámara: la UI solo se toca en el hilo principal.
        Dispatcher.Dispatch(() =>
        {
            MarkCameraReady();

            if (_isHandling)
                return;

            var value = e.BarcodeResults?.FirstOrDefault()?.DisplayValue;
            if (string.IsNullOrEmpty(value))
                return;

            if (OtpauthUri.TryParse(value, out var account))
            {
                _isHandling = true;
                _logger.LogInformation("Escaner: QR de 2FA detectado");
                ProcessingOverlay.IsVisible = true;
                SetTorch(false);
                Camera.CameraEnabled = false;

                // Se espera a que la cámara se detenga antes de desmontar la página.
                _ = FinishDetectionAsync(account);

                return;
            }

            // Se leyó un código, pero no es de 2FA: se avisa una vez por valor.
            if (value == _lastRejected)
                return;

            _lastRejected = value;
            _ = ShowNotTwoFactorAsync();
        });
    }

    private async Task FinishDetectionAsync(NavajaSuiza.Core.Models.TotpAccount account)
    {
        try
        {
            await Task.Delay(200);
            if (await WarnIfDuplicateAsync(account))
            {
                await _navigationService.PopAsync();   // cierra el escáner sin abrir el formulario
                return;
            }

            await _navigationService.PopAsync();   // cierra el escáner
            await _navigationService.PushAsync("TotpEditorPage", account);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Escaner: no se pudo abrir el editor tras la deteccion");
        }
    }

    /// <summary>Avisa antes de navegar si el secreto escaneado ya está guardado.</summary>
    private async Task<bool> WarnIfDuplicateAsync(NavajaSuiza.Core.Models.TotpAccount account)
    {
        if (!await _repository.ContainsSecretAsync(account.Secret))
            return false;

        var local = LocalizationResourceManager.Instance;
        await _navigationService.DisplayAlertAsync(
            local["TotpErrorTitleText"]?.ToString() ?? string.Empty,
            local["TotpDuplicateText"]?.ToString() ?? string.Empty,
            local["CommonOkText"]?.ToString() ?? string.Empty);
        return true;
    }

    private async void OnPickImageClicked(object? sender, EventArgs e)
    {
        try
        {
            var file = await FilePicker.Default.PickAsync(new PickOptions
            {
                FileTypes = FilePickerFileType.Images
            });

            if (file is null)
                return;

            var results = await Methods.ScanFromImageAsync(file);
            var value = results?.FirstOrDefault()?.DisplayValue;
            if (string.IsNullOrEmpty(value))
            {
                await ShowNotTwoFactorAsync();
                return;
            }

            if (!OtpauthUri.TryParse(value, out var account))
            {
                await ShowNotTwoFactorAsync();
                return;
            }

            _logger.LogInformation("Escaner: QR de 2FA leído desde imagen");
            if (await WarnIfDuplicateAsync(account))
                return;

            await _navigationService.PushAsync("TotpEditorPage", account);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Escaner: error al leer la imagen");
        }
    }

    private Task ShowNotTwoFactorAsync()
    {
        var local = LocalizationResourceManager.Instance;
        return DisplayAlertAsync(
            string.Empty,
            local["TotpNot2faText"]?.ToString(),
            local["CommonOkText"]?.ToString());
    }
}
