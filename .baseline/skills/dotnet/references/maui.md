# MAUI (clientes .NET multiplataforma)

> Referencia de la skill `dotnet`. Se lee solo cuando el trabajo involucra una app MAUI (MVVM, DI, Shell, navegación, sensores, Android, publicación en Play). Aplican las mismas reglas de C# y seguridad que en la API.

## 11. MAUI (clientes .NET multiplataforma)

Las mismas reglas de C# y seguridad aplican al frontend MAUI. Anti-patrones que rompen apps reales:

| Anti-patrón | Problema | Solución |
|-------------|----------|----------|
| `NotImplementedException` en métodos de servicio | La app "funciona" hasta que alguien toca ese botón → crash | Implementar o eliminar; si es placeholder, marcarlo explícitamente |
| `Application.Current.Windows[0].Page` para navegar | Navegación acoplada a la ventana, rompe con más de una ventana | `Shell.Current` / inyección de navegación (MVVM) |
| `catch (Exception) { }` vacío | Traga errores; el usuario ve que "no pasa nada" | Log + estado de error visible en UI |
| Operaciones `async void` fire-and-forget | Excepciones sin controlar crashean la app | `async Task`, `Command`, try/catch central |
| Crear `HttpClient` por cada llamada | Agotamiento de sockets | `HttpClient` singleton/inyectado |
| `HttpClientHandler` manual con SSL bypass | MITM → fuga de credenciales | Configuración de trust del SO, nunca `ServerCertificateCustomValidationCallback = (_) => true` |
| `System.Random` para contraseñas/IDs | Predictible, inseguro | `RandomNumberGenerator` |
| Columnas `Data01`/`Data02` en BD | Sin semántica, imposible de mantener | Nombres de dominio reales |
| `System.Timers.Timer` tocando la UI desde otro hilo | Race conditions / crashes de UI | `PeriodicTimer` (async) o `MainThread.InvokeOnMainThreadAsync` |
| ViewModel Singleton con estado global compartido | Estado corrupto entre páginas | ViewModel Transiente, servicios como singletons |
| DataTriggers para estado visual binario | No revierten estilo base en MAUI | `IValueConverter` con Binding directo |
| Clicks rápidos en navegación crean múltiples instancias | Re-entrancy en `PushAsync` | Guard `IsBusy` + `InvertedBoolConverter` en `IsEnabled` de botones |
| `async void OnNavigatedTo` con `await` de sensores | Crash al navegar fuera durante el `await` | `OnNavigatedTo` síncrono + fire-and-forget seguro con try/catch |
| Suscripciones duplicadas a eventos de sensores Singleton | Event handlers apuntando a VMs destruidas → crash | Unsubscribe antes de Subscribe + antes de Stop() en cleanup |

**Guard de re-entrancy: dos variantes según dónde viva el handler.**

- **Comando en el ViewModel** (variante preferida, §11.2): el guard vive en el VM y el botón lo refleja por binding. `[RelayCommand]` + `IsBusy`, con `IsEnabled="{Binding IsBusy, Converter={StaticResource InvertedBoolConverter}}"`. Es la que usan páginas con lógica en el VM.
- **Handler `async void` en code-behind**: para botones que disparan APIs **solo-MAUI** (`Share`, `FileSaver`, pickers) que no deben subir al VM de **Core** (§11.6). Se usa un guard booleano local marcado al entrar y liberado en `finally`; como el handler corre en el hilo de UI, un `bool` simple basta y no requiere converter. Evita que el mismo botón (o uno hermano) reentre mientras la primera acción sigue en vuelo.

```csharp
private bool _isBusy;

private async void OnActionClicked(object? sender, EventArgs e)
{
    if (_isBusy)
        return;

    _isBusy = true;
    try
    {
        await DoWorkAsync();
    }
    finally
    {
        _isBusy = false;
    }
}
```

**Regla**: todo handler de acción debe tener guard de re-entrancy, sea por comando (variante VM) o por code-behind (variante `async void`). Un guard compartido entre botones hermanos de una misma sección impide además que se solapen entre sí.

### Reglas MAUI senior
- **MVVM**: ViewModel por página, `partial properties` con `[ObservableProperty]` (requiere `<LangVersion>preview</LangVersion>` en csproj), `[RelayCommand]`.
- **Inyección de dependencias** (DI nativa de MAUI): servicios en `MauiProgram`, páginas/VM resueltas por DI.
- **Nunca** lógica de negocio en `code-behind`; solo eventos de UI delegando a comandos.
- **HttpClient singleton + auth** con handlers que agregan JWT/ApiKey.
- Tratar la migración/refactor como un **proyecto de auditoría**: leer el análisis previo (por ejemplo `ANALISIS_V1.md`) y corregir los hallazgos uno a uno con aprobación del usuario (regla de issues).
- Localización por resx + markup `{extensions:Translate}` (§11.9), versionado solo en `.csproj` (§11.10), audio elegido por caso de uso (§11.11), colores con `AppThemeBinding` (§11.12), permisos Android por mínimo privilegio con APIs sin permisos protegidos (§11.13) y empaquetado Android por `RuntimeIdentifiers` (§11.14).

### 11.1 Lifecycle de MAUI Shell

El camino habitual es:

```text
Constructor → OnNavigatedTo → OnAppearing
        ↑                         ↓
        |                   (page visible)
        |                         ↓
        ←←←←←←←← OnDisappearing (page hidden)
```

**Regla crítica**: ese orden **no es un contrato**. Cambia entre push, pop, modal y plataforma, y una página puede recibir `OnAppearing` sin un `OnNavigatedTo` nuevo. No pongas lógica que dependa del orden: inicializa de forma **idempotente** desde ambos con un guard.

```csharp
private bool _initialized;

protected override void OnNavigatedTo(NavigatedToEventArgs args)
{
    base.OnNavigatedTo(args);
    // No recrees el VM si el evento puede repetirse: conserva el existente.
    BindingContext ??= _serviceProvider.GetRequiredService<MyViewModel>();
    InitializeOnce();
}

protected override void OnAppearing()
{
    base.OnAppearing();
    InitializeOnce();
}

private void InitializeOnce()
{
    if (_initialized || BindingContext is not MyViewModel vm) return;
    _initialized = true;
    vm.Initialize();
}
```

### 11.2 Singleton vs Transient en DI

| Componente | Lifetime correcto | Justificación |
|------------|-------------------|---------------|
| **Services stateless** (wrappers de APIs de plataforma, sensores, idioma) | Singleton | Sin estado mutable persistente; seguros de compartir |
| **Services con estado por instancia** (reproducción de audio, players, temporizadores) | Transient | Estado aislado por ViewModel/página; evita estado residual entre navegaciones |
| **ViewModels** | Transient | Fresh instance en cada navegación, sin estado residual |
| **Pages** | Singleton (Shell) | Shell cachea las ShellContent pages |
| **AppShell** | Singleton | Shell infrastructure |

```csharp
// En MauiProgram.cs
builder.Services
    // Services sin estado — Singleton
    .AddSingleton<ILanguageService, LanguageService>()
    .AddSingleton<IThemeService, ThemeService>()
    .AddSingleton<IAppInfoService, AppInfoService>()
    .AddSingleton<ILauncherService, LauncherService>()
    // Services con estado por instancia — Transient
    .AddTransient<IAudioPlayerService, AudioPlayerService>()
    // ViewModels — Transient
    .AddTransient<HomeViewModel>()
    .AddTransient<SettingsViewModel>()
    // Pages — Singleton (Shell)
    .AddSingleton<HomePage>()
    .AddSingleton<SettingsPage>();
```

**Por qué Singleton en Pages**: Shell crea y cachea las ShellContent pages. Si la Page fuera Transiente, Shell la crearía de nuevo en cada navegación, lo cual es innecesario y rompe el estado de la UI.

**Por qué Transient en ViewModels**: Un ViewModel Singleton mantiene estado entre navegaciones (valores de sliders, campos de formulario, lecturas de sensores). Transient garantiza estado limpio cada vez que el usuario navega a una página.

### 11.3 Shell navigation: ShellContent vs Pushed pages

MAUI Shell tiene dos tipos de navegación con comportamientos diferentes:

**ShellContent pages** (tabs, páginas raíz):
```xml
<!-- En AppShell.xaml -->
<TabBar>
    <ShellContent
        ContentTemplate="{DataTemplate pages:HomePage}"
        Route="HomePage" />
    <ShellContent
        ContentTemplate="{DataTemplate pages:SettingsPage}"
        Route="SettingsPage" />
</TabBar>
```
- Shell las crea una vez y las cachea
- `OnNavigatedTo` solo fires la primera vez
- VM se resuelve en el constructor

**Pushed pages** (navegación detallada):
```csharp
// Desde un ViewModel o code-behind
var page = _serviceProvider.GetRequiredService<DetailPage>();
await Shell.Current.Navigation.PushAsync(page);
```
- Shell crea una nueva instancia en cada PushAsync
- `OnNavigatedTo` fires en cada navegación
- VM se resuelve en `OnNavigatedTo`

```csharp
// ShellContent page — VM en constructor
public partial class HomePage : ContentPage
{
    public HomePage(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        BindingContext = serviceProvider.GetRequiredService<HomeViewModel>();
    }
}

// Pushed page — VM en OnNavigatedTo
public partial class DetailPage : ContentPage
{
    private readonly IServiceProvider _serviceProvider;

    public DetailPage(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        BindingContext = _serviceProvider.GetRequiredService<DetailViewModel>();
        // Inicializar servicios aquí
    }
}
```

> Si la página se reutiliza, `OnNavigatedTo` puede repetirse: conserva el VM existente (`BindingContext ??= ...`) e inicializa con guard; no lo reemplaces en cada evento.

### 11.4 DI en Pages: IServiceProvider pattern vs Constructor DI

**Opción A — IServiceProvider pattern** (cuando el VM es Transient y la Page es Singleton):

```csharp
public partial class MyPage : ContentPage
{
    private readonly IServiceProvider _serviceProvider;

    public MyPage(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        BindingContext = _serviceProvider.GetRequiredService<MyViewModel>();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (BindingContext is MyViewModel vm)
        {
            vm.Cleanup();
        }
    }
}
```

**Opción B — Constructor DI** (cuando el VM se crea una vez y se reusa, o cuando el VM usa state services que persisten):

```csharp
public partial class MyPage : ContentPage
{
    public MyPage(MyViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
```

**Opción B es válida cuando** el VM delega estado a un servicio Singleton (como `IStateService`) que persiste entre recreaciones de VM. El VM sigue siendo Transient, pero su estado sobrevive en el servicio. El estado mutable de dominio que debe sobrevivir a la navegación (p. ej. marcas de cronómetro, lecturas de sensores) vive en el servicio Singleton; el VM Transient lo refleja en su `Initialize()`.

**Regla**: si el VM necesita Cleanup() al salir, usar Opción A. Si el estado vive en un servicio Singleton, Opción B es suficiente.

### 11.5 BindableProperty para components

Cuando un `ContentView` necesita dependencias (servicios), no puede usar DI por constructor. Usar `BindableProperty`:

```csharp
public partial class MyComponent : ContentView
{
    private IMyService _service;

    public static readonly BindableProperty ServiceProperty =
        BindableProperty.Create(nameof(Service), typeof(IMyService),
            typeof(MyComponent), null, propertyChanged: OnServiceChanged);

    public IMyService Service
    {
        get => (IMyService)GetValue(ServiceProperty);
        set => SetValue(ServiceProperty, value);
    }

    private static void OnServiceChanged(BindableObject bindable,
        object oldValue, object newValue)
    {
        if (bindable is MyComponent component && newValue is IMyService service)
        {
            component._service = service;
        }
    }
}
```

En XAML, bindear desde el Page:
```xml
<components:MyComponent
    Service="{Binding Source={x:Reference MyPage}, Path=BindingContext.MyService}" />
```

**Regla**: nunca usar `IPlatformApplication.Current.Services.GetService<>()` directamente en un ContentView. Siempre BindableProperty + binding desde el Page.

### 11.6 Core + MAUI: separación de responsabilidades (transversal)

Aplica a CUALQUIER app MAUI nueva — una app de notas, un password manager, un toolkit. Dividir siempre en dos proyectos:

```text
MiApp.Core/                   # Class Library (net10.0, sin MAUI)
├── Interfaces/               # Contratos de servicios (testables)
├── Models/                   # Modelos de dominio
├── Services/                 # Servicios puros (sin APIs de plataforma)
└── ViewModels/               # Todas las VMs (testables con xUnit)

MiApp/                        # Proyecto MAUI
├── Services/
│   └── Implementations/      # Implementaciones con APIs de plataforma
│       ├── LanguageService.cs
│       ├── ThemeService.cs
│       ├── AppInfoService.cs
│       └── ... (una por interfaz; SOLO estas conocen Microsoft.Maui)
└── Pages/                    # Páginas y Views
```

**Va a Core**: interfaces, modelos, `BaseViewModel` y servicios que solo usan `System.*` y tipos standard.
**Se queda en MAUI**: servicios que usan `Flashlight.Default`, `Compass.Default`, `MediaElement`, `Window.Attributes`, `AppInfo`, `Launcher`, `Preferences` u otras APIs de plataforma.

**Regla**: si un servicio importa `Microsoft.Maui` o `CommunityToolkit.Maui`, se queda en MAUI. Si solo usa `System.*`, va a Core. La decisión no la da el tema de la app sino **la dependencia**.

**Por qué dos proyectos**: las interfaces y VMs en Core se testean con xUnit sin inicializar MAUI (sin UI thread ni handlers de plataforma); el proyecto MAUI queda como adaptador de plataforma. La regla es idéntica en cualquier app.

### 11.7 Timer moderno en MAUI

`System.Timers.Timer` ejecuta en thread pool y requiere marshaling manual. Usar `PeriodicTimer` (.NET 6+):

```csharp
// MAL — thread pool, requiere MainThread.BeginInvokeOnMainThread
private System.Timers.Timer _timer;
_timer = new System.Timers.Timer(1000);
_timer.Elapsed += (s, e) => UpdateUI(); // Crash: no es UI thread

// BIEN — async, aware del lifecycle
private CancellationTokenSource _cts;

public void Start()
{
    _cts = new CancellationTokenSource();
    _ = RunTimerAsync(_cts.Token);
}

private async Task RunTimerAsync(CancellationToken ct)
{
    using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(1000));
    try
    {
        while (await timer.WaitForNextTickAsync(ct))
        {
            MainThread.BeginInvokeOnMainThread(() => UpdateUI());
        }
    }
    catch (OperationCanceledException) { }
}

public void Stop()
{
    _cts?.Cancel();
    _cts?.Dispose();
    _cts = null;
}
```

**Ventajas de `PeriodicTimer`**: async-aware, cancellation nativo, sin threads adicionales, se detiene limpiamente con `CancellationToken`.

**Timer de UI vs timer de fondo**: si el tick actualiza bindings o controles, usa `IDispatcherTimer` de la página (`Dispatcher.CreateTimer()`), que corre en el hilo de UI. `PeriodicTimer` es correcto para trabajo de fondo; si desde ahí tocas UI, haz el marshaling con `MainThread` y detén el loop en `OnDisappearing`.

```csharp
private IDispatcherTimer _uiTimer;

protected override void OnAppearing()
{
    base.OnAppearing();
    if (_uiTimer is null)
    {
        _uiTimer = Dispatcher.CreateTimer();
        _uiTimer.Interval = TimeSpan.FromSeconds(1);
        _uiTimer.Tick += (_, _) => UpdateUI();
    }
    _uiTimer.Start();
}

protected override void OnDisappearing()
{
    _uiTimer?.Stop();
    base.OnDisappearing();
}
```

**Matiz de precisión — NO compensa deriva**: `PeriodicTimer` espera el intervalo **desde que terminó el tick anterior**, por lo que la deriva se acumula (el delay se mide desde el fin de procesar cada tick, incluyendo marshaling). Para secuencias rítmicas que deben ser exactas (metrónomo, secuenciadores) no basta: programar contra **tiempos absolutos** con reloj monotónico:

```csharp
var sw = Stopwatch.StartNew();
long intervalTicks = TimeSpan.FromMilliseconds(60000.0 / bpm).Ticks;
long next = sw.Elapsed.Ticks;

while (!ct.IsCancellationRequested)
{
    next += intervalTicks;
    var remaining = TimeSpan.FromTicks(next - sw.Elapsed.Ticks);
    if (remaining > TimeSpan.Zero)
        await Task.Delay(remaining, ct);

    // ejecutar el beat — SIN esperar la duración de la reproducción
    PlayBeat();
}
```

Cada tick se programa contra el inicio absoluto (`sw.Elapsed`), eliminando deriva acumulada. El jitter por tick restante depende del motor de playback: ver §11.11.

### 11.8 Convertidores para estado visual

Para estado visual binario (on/off, active/inactive), usar `IValueConverter` con Binding directo en vez de DataTriggers:

```xml
<!-- INCORRECTO — DataTriggers no revierten estilo base en MAUI -->
<Button.Triggers>
    <DataTrigger TargetType="Button" Binding="{Binding IsOn}" Value="True">
        <Setter Property="BackgroundColor" Value="{StaticResource MyAccent}" />
    </DataTrigger>
</Button.Triggers>

<!-- CORRECTO — Binding directo con converter -->
<Button BackgroundColor="{Binding IsOn, Converter={StaticResource OnOffConverter}}" />
```

**Regla**: los DataTriggers de MAUI tienen un bug conocido donde no revierten el estilo base correctamente al desactivarse. Usar `IValueConverter` con Binding directo es más confiable.

### 11.9 Localización multi-idioma (resx)

Patrón validado en MAUI (ES/EN/SV):

- **Recursos**: un `.resx` base (idioma por defecto) + un `.{culture}.resx` por idioma adicional (p. ej. `.en`, `.sv`), todos con el **mismo nombre base**. La paridad de claves entre idiomas es obligatoria: una clave que existe en el base y no en una traducción cae en fallback silencioso.
- **Manager**: singleton que expone un indexer por clave `[Clave]` y una propiedad de cultura; al cambiarla notifica (`PropertyChanged`) para re-enlazar los Bindings.
- **Markup**: una `IMarkupExtension<BindingBase>` en namespace propio que devuelve un `Binding` al indexer del manager, usada como `{ext:Translate Clave}`.

```csharp
// Devuelve un Binding enlazado al indexer del manager.
public BindingBase ProvideValue(IServiceProvider serviceProvider)
{
    return new Binding
    {
        Mode = BindingMode.OneWay,
        Path = $"[{Name}]",
        Source = LocalizationManager.Instance
    };
}
```

**Gotcha verificada**: la markup extension devuelve un **`Binding`**. Usarla SOLO en propiedades bindables (`Text`, `Title`, `ToolTip`, ...). En propiedades no enlazables (p. ej. valores estáticos, `Source`, colecciones) no aplica o falla silenciosamente.

**Reglas**:
- Un `View`/`Page` que muestre cadenas debe consumir las claves vía markup; nunca hardcodear textos visibles.
- El cambio de idioma persiste (`Preferences`) y se aplica con `CultureInfo`; las claves nuevas se agregan a TODOS los idiomas a la vez.
- Toda clave usada en XAML debe existir en el `.resx` base, o compilar con recursos conectados fallará la búsqueda en runtime.

### 11.10 Versionado de app (.csproj)

- **`ApplicationDisplayVersion`**: versión visible/marketing (`1.0.1`). Texto libre; Android/iOS aceptan `major.minor.patch`.
- **`ApplicationVersion`**: número interno de build. Las tiendas lo usan para detectar actualizaciones; **subir en CADA publicación** (debe incrementar, nunca bajar/reciclar).
- **Única fuente de verdad**: el `.csproj`. Leer en runtime con `AppInfo` (`AppInfo.Current.VersionString`/`BuildString`) vía un servicio wrapper (`IAppInfoService`) en Core + implementación en MAUI.
- **Nunca** duplicar la versión en constantes o hardcoded en la UI (p. ej. "Beta: v1.0.0"): diverge del `.csproj`.

### 11.11 Audio: efectos cortos vs música (baja latencia)

`MediaElement` (ExoPlayer/AVPlayer) y plugins como `Plugin.Maui.Audio` son correctos para música/larga duración, pero tienen **latencia relevante para clics** (el issue jfversluis/Plugin.Maui.Audio#89 documenta 150-200 ms incluso con player precargado). Regla:

| Caso de uso | Motor recomendado |
|-------------|-------------------|
| Música, reproducción larga, notas de instrumento | `MediaElement` |
| Clics/efectos cortos y precisos | APIs nativas de baja latencia |

APIs de baja latencia disponibles sin dependencias nuevas:

- **Android**: `Android.Media.SoundPool` — decodifica PCM a memoria al cargar (sin CPU/latencia de decompresión por reproducción); `Play()` dispara rápido. Pensado para efectos cortos.
- **iOS**: `AudioToolbox.SystemSound` — "sound plays immediately"; PCM/IMA4 `.wav` ≤ 30 s; para efectos de sonido.
- **Windows**: `MediaElement` como fallback aceptable.

**Patrón de implementación** (sin plugins):

```csharp
// Core
public interface IShortSoundPlayer
{
    void Play(bool accent);
}

// MAUI (implementación única por TFM con #if)
public partial class ShortSoundPlayer : IShortSoundPlayer
{
    public void Play(bool accent)
    {
#if ANDROID
        _soundPool?.Play(accent ? _accentSoundId : _normalSoundId, 1f, 1f, 1, 0, 1f);
#elif IOS || MACCATALYST
        (accent ? _accentSound : _normalSound)?.PlaySystemSound();
#else
        // fallback MediaElement
#endif
    }
}
```

**Reglas**: precargar la muestra UNA vez (no recargar por cada tick); el playback nunca debe esperarse dentro del loop del scheduler (§11.7); si el proyecto usa Core puro, la interfaz vive en Core y la implementación por plataforma en el proyecto MAUI.

### 11.12 Reuso y convenciones para biblioteca de componentes

- **Colores/estilos con `AppThemeBinding`** desde el origen: todo recurso visual declara variante claro/oscuro; nunca un color fijo para ambos temas.
- **Converters centralizados**: todo converter vive en un único lugar y se reutiliza; el estado visual binario se resuelve por binding, no por DataTriggers (§11.8). Antes de escribir uno nuevo, verificar si ya existe uno equivalente.
- **Componentes autocontenidos** (1 control = 1 archivo + partial class si requiere código) con inyección por `BindableProperty` (§11.5), nunca Service Locator.
- Si hay 3+ apps MAUI que comparten estilos/converters/localización/servicios wrapper, extraerlos a una **librería compartida** (`Toolkit.Core` maUI-free + `Toolkit.Maui`) consumida por referencia de proyecto; recién evaluar NuGet cuando la distribución lo justifique.

### 11.13 Permisos Android: mínimo privilegio y APIs sin permisos protegidos

- Declarar en el manifest **solo lo mínimo**; verificar siempre el manifest **fusionado** (`obj/.../AndroidManifest.xml`) porque NuGets inyectan permisos por su cuenta (p. ej. `CommunityToolkit.Maui` agrega `INTERNET`). Para permisos *normal* (no proteger la vida del usuario ni datos), no vale la pena pelear el merge de Gradle.
- **Gotcha**: `Battery.Default` de MAUI exige en Android el permiso **`BATTERY_STATS`** (protegido `signature|privileged`, red flag en el review de Play y rechazado en políticas). No se re-agrega el permiso: se lee la API de plataforma que no lo requiere.
- Patrón de lectura sin permisos (síncrono, API 21+, `#if ANDROID` + fallback MAUI en otras plataformas):

```csharp
public static int GetBatteryLevel(Android.Content.Context ctx) =>
    ctx.GetSystemService(Android.Content.Context.BatteryService) is Android.OS.BatteryManager bm
        ? bm.GetIntProperty((int)Android.OS.BatteryProperty.Capacity)
        : -1;
```

  Compatibilidad: contra API obsoletas, el compilador suele sugerir el reemplazo (p. ej. `BatteryProperty` enum en vez de `BatteryManager.BatteryPropertyCapacity`).

### 11.14 Empaquetado Android: ABIs con `RuntimeIdentifiers`

- `AndroidSupportedAbis` quedó **obsoleta** en .NET 10 / Android SDK 36 (warning XA0036): no aplica los ABIs. Reemplazo: `RuntimeIdentifiers` (RID → ABI) limitados al target Android para no afectar Windows/MacCatalyst.

```xml
<PropertyGroup Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'android'">
  <RuntimeIdentifiers>android-arm;android-arm64;android-x64</RuntimeIdentifiers>
</PropertyGroup>
```

- RID → ABI: `android-arm` = `armeabi-v7a` (32-bit), `android-arm64` = `arm64-v8a`, `android-x64` = `x86_64`. Un single APK cubre todos los dispositivos; Play entrega AAB y genera el APK por dispositivo.
- Validar en dispositivo real: `adb shell getprop ro.product.cpu.abi`. Dispositivos budget pueden correr **solo 32-bit** (caso real: Galaxy A11 `SM-A115M`, Android 12, `armeabi-v7a`); un APK sin ese ABI falla con "app no compatible" (`INSTALL_FAILED_NO_MATCHING_ABIS`).
- Los builds **Debug** de MAUI apuntan a `x86_64` (emulador): no instalar en teléfonos reales; firmar y probar un APK **Release**.

### 11.15 Firma, licencias y Release para Play Store

**Firma de paquete (keystore)**:
- Los secretos de firma **nunca van en el código ni en el `.csproj`**. Usar **Properties → Android Firma de Paquete** escribe `AndroidSigningKeyPass`/`AndroidSigningKeyStore` en el `.csproj`, que **se versiona** → contraseñas públicas. Preferir el flujo **Archive → Ad Hoc** de Visual Studio (perfil de firma fuera del proyecto) o pasar las properties por línea de comandos/CI (`-p:AndroidKeyStore=true -p:AndroidSigningKeyStore=... -p:AndroidSigningKeyAlias=... -p:AndroidSigningKeyPass=... -p:AndroidSigningStorePass=...`).
- El keystore (`.keystore`/`.jks`/`.p12`) se guarda **fuera del repositorio**, con backup en otro disco o gestor de contraseñas. Perderlo = no poder actualizar la app en Play. `.gitignore` debe excluir `*.keystore`, `*.jks`, `*.p12`, `*.key`.
- Validez: **mínimo 25 años** en `keytool` (`-validity 9125`); se recomienda 100 años (`36500`). El diálogo de VS pregunta validez en días.
- **Contrato**: el keystore del APK de prueba debe ser el **mismo** que el del AAB final (si no, Play rechaza la actualización).
- Play **no acepta APK**: se sube un **AAB** firmado (Release con `AndroidPackageFormat` aab por defecto; APK de prueba con `-p:AndroidPackageFormat=apk`). Activar **Play App Signing**: el keystore propio es solo la *upload key*; Google firma los APK finales.

**Licencias de componentes comerciales**:
- La clave se **inyecta en build como `AssemblyMetadata`** (propiedad de MSBuild pasada por línea de comandos o variable de entorno de la máquina) y se lee por reflexión en `MauiProgram.cs` solo si trae valor. **Nunca hardcodear ni versionar la clave**. Separar de la CI/CD cuando corresponda.
- Diferenciar **Trial** (con expiración y aviso en runtime) de la **licencia gratuita definitiva** (sin expirar, sujeta a los límites de ingresos y tamaño de equipo que declare el proveedor). Verificar el tipo en el panel de cuentas del proveedor; no publicar en producción con clave trial.

### 11.16 Android edge-to-edge (API 35+): barras del sistema

Con `targetSdk` 35+, Android 15+ fuerza edge-to-edge y el sistema **ignora** `Window.SetStatusBarColor`/`SetNavigationBarColor` (obsoletas desde API 35; el compilador lo advierte con CA1422). Decisión del proyecto: **optar por NO aplicar edge-to-edge**, manteniendo barras opacas `#243042` consistentes en todos los Android (incluidos 15/16). Reglas validadas:

- En el tema MAUI (`Platforms/Android/Resources/values/styles.xml`), el tema `Maui.MainTheme` (parent `Maui.MainTheme.Base`). El color de ambas barras se define **en el tema, no en runtime**:

```xml
<style name="Maui.MainTheme" parent="Maui.MainTheme.Base">
    <item name="android:statusBarColor">#243042</item>
    <item name="android:windowLightStatusBar">false</item>
    <item name="android:navigationBarColor">#243042</item>
    <item name="android:windowLightNavigationBar">false</item>
    <item name="android:windowOptOutEdgeToEdgeEnforcement">true</item>
</style>
```

- Con el opt-out activo, la app queda en modo legacy y **el tema aplica los colores en todas las versiones** (incluidas Android 15/16).
- **No usar `Window.SetStatusBarColor`/`SetNavigationBarColor` en runtime**: además de deprecadas desde API 35, Google Play avisa "la app usa APIs o parámetros obsoletos para la pantalla de borde a borde"; definir el color en el tema no dispara ese aviso y evita el `#pragma` CA1422.

- El style `MauiAppBarLayout` (parent `ThemeOverlay.AppCompat.Dark.ActionBar`, `android:background` `#243042`) se **mantiene**: es el toolbar superior de MAUI, no la franja del edge-to-edge.
- **Gotcha**: una línea `<AndroidResource Remove="..."/>` en el `.csproj` excluye el recurso del build **sin error**; verificar siempre el recurso compilado en `obj/.../res/values/*.xml`.
- **Diálogos `DatePicker`/`TimePicker`**: los botones OK/Cancel se pintan con `colorAccent`, y cambiarlo colorea todos los controles de la app. Alternativa mínima: handler de MAUI que pise `CreateDatePickerDialog`/`CreateTimePickerDialog` y pinte en `ShowEvent` (los botones no existen antes del `Show()`):

```csharp
dialog.ShowEvent += (_, _) =>
{
    dialog.GetButton((int)DialogButtonType.Positive)?.SetTextColor(AndroidColor.ParseColor("#FF990A"));
    dialog.GetButton((int)DialogButtonType.Negative)?.SetTextColor(AndroidColor.ParseColor("#FF990A"));
};
```

  Registrar con `ConfigureMauiHandlers`/`AddHandler` bajo `#if ANDROID` cuando el csproj es multi-target.
- **Gotchas de compilación**: `Microsoft.Maui.Hosting` ya es global using (no declararlo); para `Android.Graphics.Color` usar alias en archivos bajo `Platforms/Android` (ambigüedad con `Microsoft.Maui.Graphics.Color` y namespace `.Android.` resuelto como relativo).
- **Verificar en dispositivo real**: el edge-to-edge solo aplica en Android 15+; un emulador de versión menor no reproduce el síntoma.

---

### 11.17 Recordatorios programados (notas y listas de tareas)

Implementación propia por plataforma, sin NuGet: `IReminderScheduler` en Core (recibe `ReminderKind` + `Id` de la entidad) y `ReminderScheduler` en MAUI con `#if ANDROID` (`AlarmManager.SetAndAllowWhileIdle` + receiver + `NotificationChannel`) / `#elif IOS || MACCATALYST` (`UNUserNotificationCenter`) / no-op en Windows. Reglas validadas:

- **Gotcha de scope de IDs (crítico)**: las tablas autoincrement independientes comparten valores de `Id` (la nota Id=3 y la lista Id=3). El `PendingIntent` de Android compara `requestCode` y **ignora los extras**, y iOS usa el `identifier` → sin scope, un recordatorio pisa al otro. Mapear siempre por tipo:

```csharp
static int ToNotificationId(ReminderKind kind, int id) => ((int)kind << 24) | (id & 0x00FFFFFF);
static string ToNotificationKey(ReminderKind kind, int id) => $"{kind}:{id}";   // iOS identifier
```

  El receiver recibe el id ya scopeado en el extra (el action+extras no distinguen suficientemente a los PendingIntents).
- **Disparo único e inexacto**: `SetAndAllowWhileIdle` sin `SCHEDULE_EXACT_ALARM`; permiso `POST_NOTIFICATIONS` (API 33+) solicitado antes de agendar y **bloquear el guardado** si se niega, en vez de fallar en silencio.
- **Ciclo de vida**: cancelar explícitamente al borrar la entidad; persistir `ReminderAt` en la entidad para restaurar la UI. sqlite-net agrega la columna con `ALTER TABLE ADD COLUMN` al abrir bases existentes (verificar con una base preexistente).
- **Diferencias platform**: Android convierte hora local a UTC y **pierde las alarmas al reiniciar** (sin `BOOT_COMPLETED`); iOS conserva las pendientes entre reinicios. Tocar la notificación abre la app (sin deep link) salvo que se implemente uno aparte.

### 11.18 Publicación y métrica DEX de Google Play (ofuscación/R8)

Google Play exige una métrica de calidad técnica: las apps con **>10 MB de DEX sin comprimir** (juegos >50 MB) deben lograr **≥25% de `optimization`, `shrinking` y `obfuscation` del código DEX** ("DEX code optimisation"). Puntos validados para .NET MAUI:

- **Plazo**: aplica desde el **15 de febrero de 2027**. Hasta entonces Play Console muestra una advertencia informativa que **no bloquea** subidas ni revisión (incluida la pista de internal testing); no indica un defecto funcional.
- **Cuándo aplica**: apps con **≥10 MB de DEX sin comprimir**. Verificar por bundle en **App bundle explorer**: DEX sin comprimir + % de `optimization`, `shrinking` y `obfuscation`. Por línea de comandos: `unzip -l app.aab` y sumar el tamaño sin comprimir de `classes*.dex`. Play Console verifica DEX, no assemblies .NET.
- **Sí se puede corregir desde el proyecto** en .NET for Android: hay propiedades MSBuild (Microsoft Learn y releases de `dotnet/android`):
  ```xml
  <PropertyGroup Condition=" '$(Configuration)' == 'Release' ">
    <AndroidLinkTool>r8</AndroidLinkTool>
    <AndroidR8ObfuscationMode>private-members</AndroidR8ObfuscationMode>
  </PropertyGroup>
  ```
- **`AndroidLinkTool`**: valores `r8` o `proguard`. Con `r8`, .NET for Android usa `proguard-android-optimize.txt` + R8.
- **`AndroidR8ObfuscationMode`**: en **.NET 10 el default es `disabled`**. `private-members` conserva nombres de clases/interfaces y miembros públicos/protegidos, y permite ofuscar **miembros privados + package-private**; con R8 la optimización queda habilitada. **No** desactiva **shrinking** y **no** equivale a `full`. En **.NET 11** el default es `private-members` cuando R8 está habilitado.
- **Soporte**: .NET 10 + .NET for Android **36.1.118+**, o **.NET 11**.
- **Verificación real** (no prometer 25%): `dotnet build -c Release`; inspeccionar `mapping.txt`; rebuild; subir un AAB nuevo; comprobar en **App bundle explorer** que `optimization`, `shrinking` y `obfuscation` alcanzan cada uno ≥25%. `AndroidCreateProguardMappingFile` + `AndroidProguardMappingFile` generan el `mapping.txt`, incluido automáticamente en el `.aab`.
- **Alcance**: aplica a **Java bytecode (DEX)**, **no** a assemblies managed .NET. Conflictos a verificar: `ProguardConfiguration`, `ProguardConfigFiles`, `AndroidCreateProguardMappingFile`, `AndroidProguardMappingFile`, `AndroidLinkTool`, `AndroidR8ObfuscationMode` y ProGuard personalizado.
- **Riesgo reportado**: con `private-members`, las keep rules generadas pueden omitir campos Java bound y provocar `NoSuchFieldError` en runtime (`dotnet/android#13266`). Probar en dispositivo real, no solo que compile.
- **Acción correcta hoy**: aplicar las propiedades si no hay conflictos; re-test en Release; re-subir el AAB; revisar Play Console.
- **No confundir** con otras métricas de app quality sí accionables y exigibles hoy: targetSdk 36, soporte 64-bit y alineación a 16 KB pages.

### 11.19 Publicación: minSdkVersion ≥ 24 (protección automática de Play)

- Google Play rechaza la subida si el manifest declara `minSdkVersion < 24`, con el error: "La protección automática de Play requiere una versión mínima del SDK de 24 o una versión posterior".
- En .NET MAUI se controla con **`SupportedOSPlatformVersion`** (solo para la plataforma android; no toca iOS/MacCatalyst/Windows). Con `21.0` el manifest sale `android:minSdkVersion="21"` y Play lo bloquea.
- Verificar en el manifest generado (`obj/.../AndroidManifest.xml`): `android:minSdkVersion="24"`.
- Sin pérdida real de dispositivos: API 24 = Android 7.0. No confundir con `targetSdkVersion` (requisito distinto; aquí ya es 36).

---

## Antes de declarar una feature de UI terminada

Auditoría estática: `x:DataType` en cada `DataTemplate`; inicialización idempotente y orden de lifecycle; timers de fondo sin tocar bindings; persistencia (¿sobrevive a reinstalar/actualizar?); carreras (recargas concurrentes); navegación (¿se reutiliza la misma página/VM?).

Antes de perseguir un bug de runtime, instrumenta los puntos de estado con `ILogger` (sin secretos ni PII) y quita el ruido al cerrar. En el reporte, separa lo garantizado por código de lo que solo se verifica en dispositivo.

## Checklist MAUI

- [ ] ViewModels Transientes, Pages Singleton, VM resuelto en `OnNavigatedTo` o constructor DI con state service; no se recrea si la página se reutiliza.
- [ ] Inicialización idempotente desde `OnNavigatedTo` y `OnAppearing` con guard; nunca depende del orden.
- [ ] Components con BindableProperty, nunca Service Locator.
- [ ] `IDispatcherTimer` para timers de UI; `PeriodicTimer` solo para fondo y con marshaling a `MainThread`.
- [ ] `IValueConverter` con Binding directo en vez de DataTriggers para estado visual.
- [ ] Guard `IsBusy` en comandos de navegación para prevenir re-entrancy.
- [ ] `OnNavigatedTo` síncrono; fire-and-forget con try/catch si hay async, nunca `async void`.
- [ ] `DataTemplate` con `x:DataType` del ítem (bindings compilados).
- [ ] `SecureStorage`: se verifica leyendo de vuelta; no asumas que se borra al reinstalar.
- [ ] Campos de secreto usables: pegar permitido o botón mostrar/ocultar.
- [ ] Recargas de colecciones serializadas (`SemaphoreSlim`), sin carreras.
- [ ] `CollectionView` nunca dentro de `ScrollView`.
- [ ] Unsubscribe de eventos de sensores antes de Stop() y en cleanup para evitar callbacks post-destrucción.
- [ ] Localización con resx + markup; una clave nueva se agrega en TODOS los idiomas a la vez.
- [ ] Versión solo en `.csproj` (Display + Build); leída con `AppInfo`; subir `ApplicationVersion` en cada publicación.
- [ ] Audio — efectos/clics por APIs de baja latencia (SoundPool/SystemSound); música por `MediaElement`.
- [ ] Colores y estilos con `AppThemeBinding` (claro/oscuro desde el origen).
- [ ] Permisos Android mínimos; usar APIs de plataforma sin permisos protegidos (batería con `BatteryManager`/`BatteryProperty`, no con `Battery.Default` + `BATTERY_STATS`); revisar el manifest fusionado.
- [ ] Empaquetado Android con `RuntimeIdentifiers` (`AndroidSupportedAbis` obsoleta en .NET 10); validar ABI en dispositivo real con `ro.product.cpu.abi` (cuidado con 32-bit).
- [ ] Barras del sistema en Android resueltas con opt-out de edge-to-edge (`windowOptOutEdgeToEdgeEnforcement` en `Maui.MainTheme`) + color de barras `#243042` definido en el tema (`statusBarColor`/`navigationBarColor`), sin llamadas runtime (evita el aviso de Play de APIs obsoletas); botones de diálogos de fecha/hora vía handler, sin tocar `colorAccent` (§11.16).
- [ ] Recordatorios programados con IDs scopeados por tipo de entidad en requestCode/id de notificación (`(kind << 24) | id`), cancelación al borrar y permiso `POST_NOTIFICATIONS` antes de agendar (§11.17).
- [ ] Publicación: aplicar `AndroidLinkTool=r8` + `AndroidR8ObfuscationMode=private-members` (mín. .NET 10 + Android 36.1.118) y verificar DEX ≥25% en App bundle explorer; probar en dispositivo (§11.18).
- [ ] Publicación: Play Protect exige `minSdkVersion ≥ 24`; se controla con `SupportedOSPlatformVersion` (solo android), no con targetSdk (§11.19).
