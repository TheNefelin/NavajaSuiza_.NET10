using System.Security.Cryptography;
using System.Text;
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

        // En una recreación (rotación, restauración) Android reentrega el intent original:
        // si se procesara otra vez, se abriría el visor vacío en lugar del menú.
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

        // Dato ya consumido: evita reprocesarlo si el mismo intent vuelve a llegar.
        intent.SetData(null);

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

        var coordinator = services.GetRequiredService<DocumentOpenCoordinator>();

        var fileName = ResolveFileName(uri);
        var cacheKey = ResolveCacheKey(uri, fileName);

        try
        {
            await coordinator.OpenAsync(cacheKey, fileName, async () =>
            {
                var path = Path.Combine(FileSystem.CacheDirectory, fileName);

                using var input = ContentResolver?.OpenInputStream(uri);
                if (input is null)
                    return null;

                using var output = File.Create(path);
                if (!await CopyWithLimitAsync(input, output, MaxIncomingBytes))
                {
                    output.Dispose();
                    File.Delete(path);
                    return null;
                }

                return new MaterializedDocument(path, IsTemporary: true);
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"No se pudo abrir el archivo entrante: {ex.Message}");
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

    /// <summary>
    /// Clave de caché a partir de los metadatos del proveedor (sin copiar el archivo).
    /// Sin tamaño disponible se usa una clave única: no se cachea.
    /// </summary>
    private string ResolveCacheKey(global::Android.Net.Uri uri, string fileName)
    {
        long size = -1;
        long lastModified = 0;

        using (var cursor = ContentResolver?.Query(uri, null, null, null, null))
        {
            if (cursor is not null && cursor.MoveToFirst())
            {
                var sizeIndex = cursor.GetColumnIndex("_size");
                if (sizeIndex >= 0 && !cursor.IsNull(sizeIndex))
                    size = cursor.GetLong(sizeIndex);

                var modifiedIndex = cursor.GetColumnIndex("last_modified");
                if (modifiedIndex >= 0 && !cursor.IsNull(modifiedIndex))
                    lastModified = cursor.GetLong(modifiedIndex);
            }
        }

        if (size < 0)
            return Guid.NewGuid().ToString("N");

        var raw = $"{fileName}|{size}|{lastModified}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw))).ToLowerInvariant();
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
