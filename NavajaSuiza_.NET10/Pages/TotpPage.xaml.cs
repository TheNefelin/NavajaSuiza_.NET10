using CommunityToolkit.Maui.Storage;
using Microsoft.Extensions.DependencyInjection;
using NavajaSuiza_.NET10.Extensions;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza_.NET10.Pages;

public partial class TotpPage : ContentPage
{
    private readonly IServiceProvider _serviceProvider;
    private TotpViewModel? _viewModel;
    private bool _timerRunning;

    public TotpPage(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);

        // OnNavigatedTo puede repetirse: reutilizar el mismo VM evita reemplazar
        // la lista ya cargada por una instancia vacía.
        if (_viewModel is not null)
            return;

        _viewModel = _serviceProvider.GetRequiredService<TotpViewModel>();
        BindingContext = _viewModel;
        Start();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Start();
    }

    /// <summary>
    /// Carga la lista y arranca el refresco. Se llama desde OnNavigatedTo y OnAppearing
    /// porque el orden entre ambos no está garantizado en el primer push.
    /// </summary>
    private void Start()
    {
        if (_viewModel is null)
            return;

        _ = _viewModel.OnAppearingAsync();

        if (_timerRunning)
            return;

        // El refresco de 1 s corre en el hilo de UI de la página, no en un timer de fondo.
        _timerRunning = true;
        Dispatcher.StartTimer(TimeSpan.FromSeconds(1), () =>
        {
            if (!_timerRunning)
                return false;

            _viewModel.Refresh();
            return true;
        });
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _timerRunning = false;
    }

    private async void OnExportClicked(object? sender, EventArgs e)
    {
        if (_viewModel is null)
            return;

        var local = LocalizationResourceManager.Instance;
        var title = local["TotpExportText"]?.ToString() ?? string.Empty;

        var password = await DisplayPromptAsync(title, local["TotpBackupPasswordText"]?.ToString());
        if (string.IsNullOrEmpty(password))
            return;

        var confirm = await DisplayPromptAsync(title, local["TotpBackupPasswordConfirmText"]?.ToString());
        if (password != confirm)
        {
            await DisplayAlertAsync(
                string.Empty,
                local["TotpBackupPasswordMismatchText"]?.ToString(),
                local["CommonOkText"]?.ToString());
            return;
        }

        var data = _viewModel.CreateBackup(password);
        if (data is null)
        {
            await DisplayAlertAsync(
                string.Empty,
                local["TotpBackupEmptyText"]?.ToString(),
                local["CommonOkText"]?.ToString());
            return;
        }

        using var stream = new MemoryStream(data);
        var result = await FileSaver.Default.SaveAsync(
            $"navaja-2fa-backup-{DateTime.Now:yyyyMMdd-HHmm}.json", stream, CancellationToken.None);

        if (result.IsSuccessful)
        {
            await DisplayAlertAsync(
                string.Empty,
                local["TotpBackupSavedText"]?.ToString(),
                local["CommonOkText"]?.ToString());
        }
    }

    private async void OnImportClicked(object? sender, EventArgs e)
    {
        if (_viewModel is null)
            return;

        var local = LocalizationResourceManager.Instance;

        try
        {
            var file = await FilePicker.Default.PickAsync();
            if (file is null)
                return;

            var password = await DisplayPromptAsync(
                local["TotpImportText"]?.ToString(), local["TotpBackupPasswordText"]?.ToString());
            if (string.IsNullOrEmpty(password))
                return;

            byte[] data;
            using (var stream = await file.OpenReadAsync())
            using (var memory = new MemoryStream())
            {
                await stream.CopyToAsync(memory);
                data = memory.ToArray();
            }

            var added = await _viewModel.ImportAsync(data, password);
            var message = added < 0
                ? local["TotpImportFailedText"]?.ToString()
                : string.Format(local["TotpImportDoneText"]?.ToString() ?? string.Empty, added);

            await DisplayAlertAsync(string.Empty, message, local["CommonOkText"]?.ToString());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"No se pudo importar el respaldo: {ex.Message}");
        }
    }
}
