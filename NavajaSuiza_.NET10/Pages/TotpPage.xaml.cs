using CommunityToolkit.Maui.Storage;
using Microsoft.Extensions.DependencyInjection;
using NavajaSuiza_.NET10.Extensions;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza_.NET10.Pages;

public partial class TotpPage : ContentPage
{
    private readonly TotpHubViewModel _viewModel;

    public TotpPage(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _viewModel = serviceProvider.GetRequiredService<TotpHubViewModel>();
        BindingContext = _viewModel;
    }

    private async void OnExportClicked(object? sender, EventArgs e)
    {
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

        var data = await _viewModel.CreateBackupAsync(password);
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
