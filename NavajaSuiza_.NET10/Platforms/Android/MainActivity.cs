using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using NavajaSuiza_.NET10.Extensions;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;
using NavajaSuiza.Core.Services;

namespace NavajaSuiza_.NET10;

[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
[IntentFilter(new[] { Intent.ActionView }, Categories = new[] { Intent.CategoryDefault, Intent.CategoryOpenable }, DataScheme = "content", DataMimeType = "application/pdf")]
[IntentFilter(new[] { Intent.ActionView }, Categories = new[] { Intent.CategoryDefault, Intent.CategoryOpenable }, DataScheme = "content", DataMimeType = "application/msword")]
[IntentFilter(new[] { Intent.ActionView }, Categories = new[] { Intent.CategoryDefault, Intent.CategoryOpenable }, DataScheme = "content", DataMimeType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document")]
[IntentFilter(new[] { Intent.ActionView }, Categories = new[] { Intent.CategoryDefault, Intent.CategoryOpenable }, DataScheme = "content", DataMimeType = "application/vnd.ms-excel")]
[IntentFilter(new[] { Intent.ActionView }, Categories = new[] { Intent.CategoryDefault, Intent.CategoryOpenable }, DataScheme = "content", DataMimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
[IntentFilter(new[] { Intent.ActionView }, Categories = new[] { Intent.CategoryDefault, Intent.CategoryOpenable }, DataScheme = "content", DataMimeType = "text/csv")]
[IntentFilter(new[] { Intent.ActionView }, Categories = new[] { Intent.CategoryDefault, Intent.CategoryOpenable }, DataScheme = "content", DataMimeType = "text/plain")]
public class MainActivity : MauiAppCompatActivity
{
    private const long MaxIncomingBytes = 50 * 1024 * 1024;

    private bool _shellHookAttached;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        TryHandleIntent(Intent);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        TryHandleIntent(intent);
    }

    private void TryHandleIntent(Intent? intent)
    {
        if (intent?.Action != Intent.ActionView || intent.Data is not global::Android.Net.Uri uri)
            return;

        var shell = Shell.Current;
        if (shell is null || shell.IsLoaded)
        {
            _ = OpenIncomingAsync(uri);
            return;
        }

        if (_shellHookAttached)
            return;

        _shellHookAttached = true;

        void OnLoaded(object? sender, EventArgs e)
        {
            shell.Loaded -= OnLoaded;
            _shellHookAttached = false;
            _ = OpenIncomingAsync(uri);
        }

        shell.Loaded += OnLoaded;
    }

    private async Task OpenIncomingAsync(global::Android.Net.Uri uri)
    {
        var services = IPlatformApplication.Current?.Services;
        if (services is null)
            return;

        var navigation = services.GetRequiredService<INavigationService>();

        PdfReaderPayload? pdfPayload = null;
        string? textPath = null;

        await navigation.PushAsync("LoadingPage");
        try
        {
            var fileName = ResolveFileName(uri);
            var path = Path.Combine(FileSystem.CacheDirectory, fileName);

            using (var input = ContentResolver?.OpenInputStream(uri))
            {
                if (input is null)
                    return;

                using var output = File.Create(path);
                if (!await CopyWithLimitAsync(input, output, MaxIncomingBytes))
                {
                    output.Dispose();
                    File.Delete(path);
                    await ShowOpenErrorAsync(navigation);
                    return;
                }
            }

            var documentType = DocumentTypeDetector.Detect(path);
            switch (documentType)
            {
                case DocumentType.Pdf:
                    pdfPayload = new PdfReaderPayload { Path = path, FileName = fileName };
                    break;

                case DocumentType.Text:
                    textPath = path;
                    break;

                case DocumentType.Docx:
                case DocumentType.Doc:
                case DocumentType.Xlsx:
                case DocumentType.Xls:
                case DocumentType.Csv:
                    var converter = services.GetRequiredService<IDocumentPdfConverter>();
                    var stream = await converter.ConvertToPdfAsync(documentType, path);
                    pdfPayload = new PdfReaderPayload { Stream = stream, FileName = fileName };
                    break;

                default:
                    File.Delete(path);
                    await ShowOpenErrorAsync(navigation);
                    break;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"No se pudo abrir el archivo entrante: {ex.Message}");
            await ShowOpenErrorAsync(navigation);
        }
        finally
        {
            try { await navigation.PopAsync(); } catch { }
        }

        try
        {
            if (pdfPayload is not null)
                await navigation.PushAsync("PdfReaderPage", pdfPayload);
            else if (textPath is not null)
                await navigation.PushAsync("TextReaderPage", textPath);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"No se pudo mostrar el archivo entrante: {ex.Message}");
        }
    }

    private string ResolveFileName(global::Android.Net.Uri uri)
    {
        string? displayName = null;

        using (var cursor = ContentResolver?.Query(uri, null, null, null, null))
        {
            if (cursor is not null && cursor.MoveToFirst())
            {
                var index = cursor.GetColumnIndex("_display_name");
                if (index >= 0)
                    displayName = cursor.GetString(index);
            }
        }

        // El nombre viene de otra app: se sanea para que no pueda escapar de la carpeta de caché.
        var name = Path.GetFileName(displayName);
        if (string.IsNullOrWhiteSpace(name))
            return $"documento_{Guid.NewGuid():N}";

        return name;
    }

    private static async Task<bool> CopyWithLimitAsync(Stream input, Stream output, long limit)
    {
        var buffer = new byte[81920];
        long total = 0;

        int read;
        while ((read = await input.ReadAsync(buffer)) > 0)
        {
            total += read;
            if (total > limit)
                return false;

            await output.WriteAsync(buffer.AsMemory(0, read));
        }

        return true;
    }

    private static async Task ShowOpenErrorAsync(INavigationService navigation)
    {
        var local = LocalizationResourceManager.Instance;
        await navigation.DisplayAlertAsync(
            string.Empty,
            local["PdfReaderOpenErrorText"]?.ToString() ?? string.Empty,
            local["CommonOkText"]?.ToString() ?? string.Empty);
    }
}
