using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NavajaSuiza_.NET10.Extensions;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Services;
using ZXing.Net.Maui;

namespace NavajaSuiza_.NET10.Pages;

public partial class TotpScanPage : ContentPage
{
    private readonly INavigationService _navigationService;
    private readonly ILogger<TotpScanPage> _logger;
    private bool _isHandling;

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
        BarcodeReader.Options = new BarcodeReaderOptions
        {
            Formats = BarcodeFormat.QrCode,
            AutoRotate = true,
            Multiple = false
        };
        BarcodeReader.IsDetecting = true;
        _logger.LogInformation("Escaner: deteccion activada");

        // ZXing no expone un evento de "cámara lista": se oculta el spinner tras un margen.
        await Task.Delay(1200);
        ProcessingOverlay.IsVisible = false;
        _logger.LogInformation("Escaner: camara lista (estimado)");
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        BarcodeReader.IsDetecting = false;
    }

    private void OnBarcodesDetected(object? sender, BarcodeDetectionEventArgs e)
    {
        if (_isHandling)
            return;

        var value = e.Results?.FirstOrDefault()?.Value;
        if (string.IsNullOrEmpty(value) || !OtpauthUri.TryParse(value, out var account))
            return;

        _isHandling = true;

        // La detección llega en el hilo de la cámara: la UI solo se toca en el hilo principal.
        Dispatcher.Dispatch(async () =>
        {
            _logger.LogInformation("Escaner: QR detectado");
            ProcessingOverlay.IsVisible = true;
            BarcodeReader.IsDetecting = false;
            _logger.LogInformation("Escaner: deteccion detenida");

            // Se empuja el formulario encima: desmontar la cámara durante la navegación la bloquea.
            await _navigationService.PushAsync("TotpEditorPage", account);
            _logger.LogInformation("Escaner: formulario abierto");
        });
    }
}
