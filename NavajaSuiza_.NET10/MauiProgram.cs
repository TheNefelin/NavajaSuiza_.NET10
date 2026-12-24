using System.Reflection;
using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using NavajaSuiza_.NET10.Diagnostics;
using NavajaSuiza_.NET10.Pages;
using NavajaSuiza_.NET10.Services.Implementations;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Services;
using NavajaSuiza.Core.ViewModels;
using Syncfusion.Licensing;
using Syncfusion.Maui.Core.Hosting;
using Syncfusion.Maui.Toolkit.Hosting;
using BarcodeScanning;
#if ANDROID
using NavajaSuiza_.NET10.Platforms.Android.Handlers;
#endif

namespace NavajaSuiza_.NET10;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        // Clave Syncfusion (Community License, gratuita) inyectada en build como AssemblyMetadata por el
        // csproj desde la variable de entorno SYNC_FUSION_LICENSE_KEY o la property -p:SyncfusionLicenseKey.
        // No se hardcodea ni se versiona en el repositorio.
        var syncfusionLicenseKey = typeof(MauiProgram).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == "Syncfusion.LicenseKey")?.Value;

        if (!string.IsNullOrWhiteSpace(syncfusionLicenseKey))
            SyncfusionLicenseProvider.RegisterLicense(syncfusionLicenseKey);

        var builder = MauiApp.CreateBuilder();
#pragma warning disable CA1416 // CommunityToolkit.Maui.MediaElement requires Android 26+; min SDK stays at 21 for broader device support
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .UseMauiCommunityToolkitMediaElement(false)
            .UseBarcodeScanning()
            .ConfigureSyncfusionToolkit()
            .ConfigureSyncfusionCore()
#pragma warning restore CA1416
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            })
            .ConfigureServices();

#if ANDROID
        builder.ConfigureMauiHandlers(handlers =>
        {
            handlers.AddHandler<Microsoft.Maui.Controls.DatePicker, NavajaDatePickerHandler>();
            handlers.AddHandler<Microsoft.Maui.Controls.TimePicker, NavajaTimePickerHandler>();
        });
#endif

#if DEBUG
        builder.Logging.AddDebug();
        builder.Services.AddLogging(configure =>
            configure
                .AddDebug()
                .SetMinimumLevel(LogLevel.Trace));
#endif

        // Log a archivo para diagnóstico en dispositivos sin depurador (ver DiagnosticsPaths).
        // En Release no hay otro proveedor, así que este es el que conserva el rastro de un crash.
        builder.Logging.AddProvider(new FileLoggerProvider(DiagnosticsPaths.LogFilePath));

        return builder.Build();
    }

    private static MauiAppBuilder ConfigureServices(this MauiAppBuilder builder)
    {
        builder.Services
            .AddSingleton<ILanguageService, LanguageService>()
            .AddSingleton<IThemeService, ThemeService>()
            .AddSingleton<IDeviceStatusSource, PlatformDeviceStatusSource>()
            .AddSingleton<IDeviceStatusService, DeviceStatusService>()
            .AddTransient<IInstrumentAudioService, InstrumentAudioService>()
            .AddSingleton<IMetronomeService, MetronomeService>()
            .AddSingleton<INavigationService, NavigationService>()
#if ANDROID
            .AddSingleton<IMetronomePlayer, AudioTrackMetronomePlayer>()
            .AddSingleton<IAppUpdateService, NavajaSuiza_.NET10.Platforms.Android.Services.PlayAppUpdateService>()
#else
            .AddSingleton<IMetronomePlayer, MediaElementMetronomePlayer>()
#endif
            .AddSingleton<ICompassService, CompassSensorService>()
            .AddSingleton<IOrientationService, OrientationSensorService>()
            .AddSingleton<ICompassPositionService, CompassPositionService>()
            .AddSingleton<IFlashlightService, FlashlightService>()
            .AddSingleton<IDeviceDisplayService, DeviceDisplayService>()
            .AddSingleton<IScreenBrightnessService, ScreenBrightnessService>()
            .AddSingleton<IFlashlightStateService, FlashlightStateService>()
            .AddSingleton<ITimeSource, RealtimeTimeSource>()
            .AddSingleton<IStopwatchService, StopwatchService>()
            .AddTransient<IMorseSignalService, MorseSignalService>()
            .AddSingleton<IAppInfoService, AppInfoService>()
            .AddSingleton<ILauncherService, LauncherService>()
            .AddSingleton<NotesDatabase>()
            .AddSingleton<INotesRepository, SqliteNotesRepository>()
            .AddSingleton<ITaskGroupsRepository, SqliteTaskGroupsRepository>()
            .AddSingleton<IReminderScheduler, ReminderScheduler>()
            .AddSingleton<IBoardImageExporter, BoardImageExporter>()
            .AddSingleton<IFilePickerService, FilePickerService>()
            .AddSingleton<IDocumentPdfConverter, DocumentPdfConverter>()
            ;

        builder.Services
            .AddSingleton<AppShell>()
            .AddTransient<MenuViewModel>()
            .AddSingleton<MenuPage>()
            .AddTransient<AboutViewModel>()
            .AddSingleton<AboutPage>()
            .AddSingleton<IMarkdownToHtmlConverter, MarkdownToHtmlConverter>()
            .AddTransient<GuideViewModel>()
            .AddSingleton<GuidePage>()
            .AddTransient<FlashlightViewModel>()
            .AddSingleton<FlashlightPage>()
            .AddTransient<ScreenLightViewModel>()
            .AddSingleton<ScreenLightPage>()
            .AddTransient<TunerViewModel>()
            .AddSingleton<TunerPage>()
            .AddTransient<MicTunerViewModel>()
            .AddSingleton<MicTunerPage>()
            .AddTransient<ViewerViewModel>()
            .AddSingleton<ViewerPage>()
            .AddSingleton<IncomingDocumentService>()
            .AddSingleton<IPreferencesService, PreferencesService>()
            .AddSingleton<IAppLockService, AppLockService>()
            .AddSingleton<IKeystoreKeyCipher, KeystoreKeyCipher>()
            .AddSingleton<IBiometricService, BiometricService>()
            .AddTransient<PinSetupViewModel>()
            .AddTransient<PinSetupPage>()
            .AddSingleton<ISecureStorageService, SecureStorageService>()
            .AddSingleton<ITotpAccountRepository, TotpAccountRepository>()
            .AddTransient<TotpViewModel>()
            .AddTransient<TotpPage>()
            .AddTransient<TotpScanPage>()
            .AddTransient<TotpHubViewModel>()
            .AddTransient<TotpListPage>()
            .AddTransient<TotpEditorViewModel>()
            .AddTransient<TotpEditorPage>()
            .AddSingleton<IDocumentCache, FileDocumentCache>()
            .AddTransient<IPitchDetector, YinPitchDetector>()
            .AddSingleton<IAudioCaptureService, AudioRecordCaptureService>()
            .AddTransient<InstrumentViolinViewModel>()
            .AddSingleton<InstrumentViolinPage>()
            .AddTransient<InstrumentNylonViewModel>()
            .AddSingleton<InstrumentNylonPage>()
            .AddTransient<InstrumentSteelViewModel>()
            .AddSingleton<InstrumentSteelPage>()
            .AddTransient<InstrumentBassViewModel>()
            .AddSingleton<InstrumentBassPage>()
            .AddTransient<InstrumentUkuleleViewModel>()
            .AddSingleton<InstrumentUkulelePage>()
            .AddTransient<InstrumentCharangoViewModel>()
            .AddSingleton<InstrumentCharangoPage>()
            .AddTransient<MetronomeViewModel>()
            .AddSingleton<MetronomePage>()
            .AddTransient<StopwatchViewModel>()
            .AddSingleton<StopwatchPage>()
            .AddTransient<CompassViewModel>()
            .AddSingleton<CompassPage>()
            .AddTransient<NotesViewModel>()
            .AddSingleton<NotesPage>()
            .AddTransient<NoteEditorViewModel>()
            .AddSingleton<NoteEditorPage>()
            .AddTransient<TaskEditorViewModel>()
            .AddSingleton<TaskEditorPage>()
            .AddSingleton<BoardViewModel>()
            .AddSingleton<BoardPage>()
            .AddTransient<TextReaderViewModel>()
            .AddTransient<TextReaderPage>()
            ;

        return builder;
    }
}
