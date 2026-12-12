using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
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

        // En una recreación Android reentrega el intent original: se ignora.
        if (savedInstanceState is null)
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

        intent.SetData(null);   // ya consumido: no reprocesar

        var shell = Shell.Current;
        if (shell is null || shell.IsLoaded)
        {
            _ = ForwardAsync(uri);
            return;
        }

        if (_shellHookAttached)
            return;

        _shellHookAttached = true;

        void OnLoaded(object? sender, EventArgs e)
        {
            shell.Loaded -= OnLoaded;
            _shellHookAttached = false;
            _ = ForwardAsync(uri);
        }

        shell.Loaded += OnLoaded;
    }

    /// <summary>Navega a la pestaña Visor, copia el archivo entrante a caché y se lo entrega.</summary>
    private async Task ForwardAsync(global::Android.Net.Uri uri)
    {
        var services = IPlatformApplication.Current?.Services;
        if (services is null)
            return;

        var incoming = services.GetRequiredService<IncomingDocumentService>();

        // Primero la pestaña Visor: el menú no debe verse mientras se prepara el archivo.
        try
        {
            if (Shell.Current is { } shell)
                await shell.GoToAsync("//ViewerPage");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"No se pudo abrir la pestaña Visor: {ex.Message}");
        }

        var fileName = ResolveFileName(uri);
        incoming.BeginPreparing(fileName);

        var path = Path.Combine(FileSystem.CacheDirectory, fileName);

        try
        {
            using var input = ContentResolver?.OpenInputStream(uri);
            if (input is null)
            {
                incoming.BeginPreparing(string.Empty);
                return;
            }

            using var output = File.Create(path);
            if (!await CopyWithLimitAsync(input, output, MaxIncomingBytes))
            {
                output.Dispose();
                File.Delete(path);
                incoming.BeginPreparing(string.Empty);
                return;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"No se pudo copiar el archivo entrante: {ex.Message}");
            incoming.BeginPreparing(string.Empty);
            return;
        }

        incoming.Set(path);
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
}
