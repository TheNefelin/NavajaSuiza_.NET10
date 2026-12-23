using BarcodeScanning;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NavajaSuiza_.NET10.Extensions;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Services;

namespace NavajaSuiza_.NET10.Pages;

public partial class TotpScanPage : ContentPage
{
    private readonly INavigationService _navigationService;
    private readonly ILogger<TotpScanPage> _logger;
    private bool _isHandling;
    private string? _lastRejected;

    public TotpScanPage(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _navigationService = serviceProvider.GetRequiredService<INavigationService>();
        _logger = serviceProvider.GetRequiredService<ILogger<TotpScanPage>>();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        ProcessingOverlay.IsVisible = true;   // spinner mientras arranca la cámara
        _logger.LogInformation("Escaner: iniciando camara");

        var status = await Permissions.RequestAsync<Permissions.Camera>();
        _logger.LogInformation("Escaner: permiso {Status}", status);

        if (status != PermissionStatus.Granted)
        {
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

        // No hay evento de "cámara lista": se oculta el spinner tras un margen.
        Dispatcher.StartTimer(TimeSpan.FromMilliseconds(1200), () =>
        {
            ProcessingOverlay.IsVisible = false;
            _logger.LogInformation("Escaner: camara lista (estimado)");
            return false;
        });
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        Camera.CameraEnabled = false;
    }

    private void OnDetectionFinished(object? sender, OnDetectionFinishedEventArg e)
    {
        if (_isHandling)
            return;

        var value = e.BarcodeResults?.FirstOrDefault()?.DisplayValue;
        if (string.IsNullOrEmpty(value))
            return;

        if (OtpauthUri.TryParse(value, out var account))
        {
            _isHandling = true;

            // La detección llega en el hilo de la cámara: la UI solo se toca en el hilo principal.
            Dispatcher.Dispatch(async () =>
            {
                _logger.LogInformation("Escaner: QR de 2FA detectado");
                ProcessingOverlay.IsVisible = true;
                Camera.CameraEnabled = false;

                // Se espera a que la cámara se detenga antes de desmontar la página.
                await Task.Delay(200);
                await _navigationService.PopAsync();   // cierra el escáner
                await _navigationService.PushAsync("TotpEditorPage", account);
            });

            return;
        }

        // Se leyó un código, pero no es de 2FA: se avisa una vez por valor.
        if (value == _lastRejected)
            return;

        _lastRejected = value;
        Dispatcher.Dispatch(() => ShowNotTwoFactorAsync());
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
