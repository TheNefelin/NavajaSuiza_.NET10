# DEVELOPMENT.md - NavajaSuiza .NET10

Contexto técnico, arquitectura y evolución del proyecto.

---

## 1. Descripción general

**NavajaSuiza** es una aplicación multiplataforma construida con **.NET MAUI** (net10.0) que funciona como un conjunto de herramientas de uso diario. El concepto es una "navaja suiza digital": múltiples utilidades compactas en una sola app, con énfasis en herramientas musicales. El proyecto seguirá escalando con nuevas opciones.

**Plataformas objetivo**: Android, iOS, macOS (Catalyst), Windows.

---

## 2. Stack tecnológico

| Capa | Tecnología | Versión |
|------|-----------|---------|
| Framework | .NET MAUI | net10.0 |
| MVVM Toolkit | CommunityToolkit.Mvvm | 8.4.2 |
| UI Toolkit | CommunityToolkit.Maui | 15.0.1 |
| Media | CommunityToolkit.Maui.MediaElement | 10.0.0 |
| Markdown | Markdig | 1.4.0 |
| PDF (visor) | Syncfusion.Maui.PdfViewer | 34.2.9 |
| DocIO (conversión DOC/DOCX) | Syncfusion.DocIORenderer.NET | 34.2.9 |
| XlsIO (conversión XLS/XLSX/CSV) | Syncfusion.XlsIORenderer.NET | 34.2.9 |
| Licencia Syncfusion | Syncfusion.Licensing | 34.2.9 |
| UI Components (gratuito) | Syncfusion.Maui.Toolkit | 1.0.11 |
| Logging | Microsoft.Extensions.Logging.Debug / .Abstractions | 10.0.12 |
| Controls | Microsoft.Maui.Controls | 10.0.110 |
| Tests | xUnit.net v3 (runner in-process) | 4.0.1 |
| Test runner | Microsoft.NET.Test.Sdk | 18.10.1 |
| Test mocking | Moq | 4.21.0 |
| Test coverage | coverlet.collector | 10.1.0 |
| Raster/export | SkiaSharp | 4.153.1 |

---

## 3. Arquitectura

### 3.1 Decisión arquitectónica: Core + MAUI

**Fecha de decisión**: 2026-08-25  
**Estado**: Implementada

#### Problema

El proyecto inicial era un monolito MAUI donde todo vivía en un solo `.csproj`: UI, ViewModels, servicios, modelos, extensions y resources. Para una app con 11 herramientas que **seguirá escalando**, esto presenta un problema de reutilización: si mañana se necesita una app web, otra MAUI o un servicio que reutilice la lógica de instrumentos, metrónomo o procesamiento de imagen, habría que copiar código.

#### Opciones evaluadas

| Opción | Descripción | Ventaja | Desventaja | Veredicto |
|--------|------------|---------|------------|-----------|
| **A: Monolito MAUI** | Todo en un solo proyecto | Simple | No escala, no reutiliza | Descartada |
| **B: Core + MAUI** | Class Library + proyecto MAUI | Reutilizable, equilibrado | Un nivel más de abstracción | **Seleccionada** |
| **C: Clean Architecture** | Domain + Application + Infrastructure + UI | Extremadamente mantenible | Over-engineering para herramientas independientes | Descartada |

#### Justificación de la Opción B

1. **Reutilización**: La lógica de negocio (servicios, modelos) vive en una `Class Library` que puede ser referenciada desde cualquier proyecto .NET — MAUI, consola, web, tests.
2. **Separación de responsabilidades**: Lo que depende de APIs de plataforma (sensores, flash, brillo) se queda en MAUI. Lo que es pura lógica va a Core.
3. **Escalabilidad**: Agregar nuevas herramientas no implica duplicar infraestructura.
4. **Simplicidad**: No se justifica Clean Architecture completa porque cada herramienta es independiente — no hay lógica de negocio cruzada compleja entre herramientas.

#### ¿Por qué NO Clean Architecture?

Clean Architecture resuelve problemas de **dominio complejo** (reglas de negocio cruzadas, múltiples fuentes de datos, validaciones compuestas). Una navaja suiza tiene herramientas independientes que no comparten reglas de negocio. Aplicar Clean Architecture sería over-engineering que agrega complejidad sin beneficio tangible.

### 3.2 Patrón: MVVM

La aplicación sigue el patrón **MVVM** (Model-View-ViewModel) utilizing el CommunityToolkit.Mvvm:

- **Models**: Modelos de datos simples (`InstrumentStringData`, `SupportedLanguages`).
- **Views** (Pages): Páginas XAML con code-behind mínimo (solo inicialización de BindingContext y ciclos de vida).
- **ViewModels**: Lógica de presentación, comandos y estado de UI. Extienden `BaseViewModel`.
- **Services**: Lógica de negocio y acceso a APIs de plataforma, separada de los ViewModels mediante interfaces.

**Requisito de build**: `<LangVersion>preview</LangVersion>` en ambos csproj (Core y MAUI). CommunityToolkit.Mvvm 8.4.2 genera `INotifyPropertyChanged` correctamente para `partial properties` solo con C# preview (keyword `field`). Sin esta bandera, el source generator cae al fallback field-based y los Bindings no reciben notificaciones de cambio.

### 3.3 Estructura actual

```
NavajaSuiza_.NET10/                   # Solution
├── NavajaSuiza.Core/                 # Class Library (net10.0 puro, sin dependencias MAUI)
│   ├── Interfaces/                   # 26 interfaces
│   │   ├── ILanguageService.cs
│   │   ├── IThemeService.cs
│   │   ├── IDeviceStatusService.cs
│   │   ├── IDeviceStatusSource.cs
│   │   ├── INavigationService.cs
│   │   ├── IInstrumentAudioService.cs
│   │   ├── IMetronomePlayer.cs
│   │   ├── IMetronomeService.cs
│   │   ├── ICompassService.cs
│   │   ├── IOrientationService.cs
│   │   ├── ICompassPositionService.cs
│   │   ├── IFlashlightService.cs
│   │   ├── IDeviceDisplayService.cs
│   │   ├── IImagePickerService.cs
│   │   ├── IScreenBrightnessService.cs
│   │   ├── IFlashlightStateService.cs
│   │   ├── IStopwatchService.cs
│   │   ├── IFilePickerService.cs
│   │   ├── IDocumentPdfConverter.cs
│   │   ├── IAppInfoService.cs
│   │   ├── ILauncherService.cs
│   │   ├── IMarkdownToHtmlConverter.cs
│   │   ├── INotesRepository.cs
│   │   ├── ITaskGroupsRepository.cs
│   │   ├── IMorseSignalService.cs
│   │   ├── IBoardImageExporter.cs
│   │   └── ITimeSource.cs
│   ├── Models/
│   │   ├── SupportedLanguages.cs
│   │   ├── InstrumentStringData.cs
│   │   ├── StopwatchLap.cs
│   │   ├── StatusLevel.cs
│   │   ├── BoardStroke.cs
│   │   ├── BoardText.cs
│   │   ├── BoardDefaults.cs
│   │   ├── DocumentType.cs
│   │   ├── PdfReaderPayload.cs
│   │   ├── MorseSignalSequence.cs
│   │   ├── PositionReading.cs
│   │   ├── Note.cs
│   │   ├── TaskGroup.cs
│   │   ├── TaskItem.cs
│   │   └── TaskImportance.cs
│   ├── Services/
│   │   ├── FlashlightStateService.cs   # Singleton: persiste estado flash entre VM recreations
│   │   ├── StopwatchService.cs         # Singleton: cronómetro (Stopwatch + PeriodicTimer), thread-safe
│   │   ├── DeviceStatusService.cs      # Singleton: batería/almacenamiento (testeable; consume IDeviceStatusSource)
│   │   ├── MarkdownToHtmlConverter.cs  # Singleton: Markdig → HTML (assets embebidos como data URI)
│   │   ├── MorseSignalService.cs       # Generación/parsing de secuencias Morse
│   │   └── DocumentTypeDetector.cs     # Detección de tipo real por contenido (PDF/DOCX/XLSX/CSV/Texto)
│   ├── AppConstants.cs
│   └── ViewModels/                     # 30 ViewModels (todas testables, sin dependencias MAUI)
│       ├── BaseViewModel.cs
│       ├── AboutViewModel.cs
│       ├── MenuViewModel.cs
│       ├── MetronomeViewModel.cs
│       ├── StopwatchViewModel.cs
│       ├── TunerViewModel.cs
│       ├── ManualViewModel.cs
│       ├── CompassViewModel.cs
│       ├── FlashlightViewModel.cs
│       ├── MicTunerViewModel.cs
│       ├── ScreenLightViewModel.cs
│       ├── InstrumentViewModelBase.cs
│       ├── InstrumentBassViewModel.cs
│       ├── InstrumentCharangoViewModel.cs
│       ├── InstrumentNylonViewModel.cs
│       ├── InstrumentSteelViewModel.cs
│       ├── InstrumentUkuleleViewModel.cs
│       ├── InstrumentViolinViewModel.cs
│       ├── GuideViewModel.cs
│       ├── BoardViewModel.cs
│       ├── PdfReaderViewModel.cs
│       ├── TextReaderViewModel.cs
│       ├── NotesViewModel.cs
│       ├── NotesListItem.cs
│       ├── NoteListItem.cs
│       ├── TaskGroupListItem.cs
│       ├── TaskItemListItem.cs
│       ├── NotesSection.cs
│       ├── NoteEditorViewModel.cs
│       └── TaskEditorViewModel.cs
│
├── NavajaSuiza_.NET10/               # Proyecto MAUI
│   ├── Pages/
│   │   ├── Components/
│   │   │   ├── InstrumentBody.xaml
│   │   │   ├── InstrumentStringComponent.xaml
│   │   │   └── LoadingComponent.xaml
│   │   └── *.xaml / *.xaml.cs
│   ├── ViewModels/                     # Vacío — todas las VMs están en Core
│   ├── Services/
│   │   └── Implementations/           # 27 implementaciones (las que usan APIs de plataforma + repos de datos)
│   │       ├── LanguageService.cs
│   │       ├── ThemeService.cs
│   │       ├── PlatformDeviceStatusSource.cs   # IDeviceStatusSource (batería + almacenamiento)
│   │       ├── NavigationService.cs
│   │       ├── InstrumentAudioService.cs
│   │       ├── AudioTrackMetronomePlayer.cs    # IMetronomePlayer (Android, AudioTrack)
│   │       ├── MediaElementMetronomePlayer.cs  # IMetronomePlayer (otras plataformas)
│   │       ├── MetronomeService.cs
│   │       ├── CompassSensorService.cs
│   │       ├── OrientationSensorService.cs
│   │       ├── CompassPositionService.cs  # ICompassPositionService (Geolocation bajo demanda)
│   │       ├── FlashlightService.cs
│   │       ├── DeviceDisplayService.cs
│   │       ├── ImagePickerService.cs
│   │       ├── ScreenBrightnessService.cs
│   │       ├── FilePickerService.cs
│   │       ├── DocumentPdfConverter.cs
│   │       ├── LauncherService.cs
│   │       ├── AppInfoService.cs
│   │       ├── NoteEntity.cs                # Entidad SQLite de notas
│   │       ├── NotesDatabase.cs             # Conexión SQLite única (3 tablas)
│   │       ├── SqliteNotesRepository.cs     # INotesRepository (SQLite local)
│   │       ├── TaskGroupEntity.cs           # Entidad SQLite de listas de tareas
│   │       ├── TaskItemEntity.cs            # Entidad SQLite de ítems de tarea
│   │       ├── SqliteTaskGroupsRepository.cs # ITaskGroupsRepository (SQLite local)
│   │       ├── RealtimeTimeSource.cs        # ITimeSource
│   │       └── BoardImageExporter.cs      # IBoardImageExporter (SkiaSharp)
│   ├── Converters/
│   ├── Selectors/
│   │   └── NotesItemTemplateSelector.cs
│   ├── Extensions/
│   ├── Resources/
│   │   ├── Languages/
│   │   ├── Raw/                     # Assets de audio WAV
│   │   └── Styles/
│   ├── Platforms/
│   ├── App.xaml/cs
│   ├── AppShell.xaml/cs
│   └── MauiProgram.cs
│
└── NavajaSuiza.Test/                # Proyecto de tests (net10.0 puro)
    └── *Tests.cs                     # xUnit + Moq, 383 tests
```

El conteo de 383 se obtiene de 315 `[Fact]` más 68 `[InlineData]` (repartidos en 16 `[Theory]`). Las cifras 229 / 230 / 232 que aparecieron en corridas locales **no eran una diferencia real de tests**: el bloqueo de Smart App Control hacía fallar los constructores de las clases y alteraba el conteo del runner (§15.2).

#### Regla de separación Core vs MAUI

| Va a Core (reutilizable, net10.0 puro) | Se queda en MAUI (depende de APIs de plataforma) |
|----------------------------------------|--------------------------------------------------|
| `BaseViewModel` | `NavigationService` (usa `Shell.Current`) |
| Todos los ViewModels (30) | `LanguageService` (usa `Preferences`, `CultureInfo`) |
| `ICompassService`, `IOrientationService` | `ThemeService` (usa `Application.Current`, Android Window) |
| `IFlashlightService`, `IFlashlightStateService` | `PlatformDeviceStatusSource` (usa `Battery.Default`, Android APIs) |
| `IDeviceDisplayService`, `IImagePickerService` | `CompassSensorService` (usa `Compass.Default`, `OrientationSensor`) |
| `ICompassPositionService` | `CompassPositionService` (usa `Geolocation.Default`, `Permissions`) |
| `IScreenBrightnessService` | `OrientationSensorService` (usa `OrientationSensor.Default`) |
| `INavigationService`, `ILanguageService`, `IThemeService` | `FlashlightService` (usa `Flashlight.Default`) |
| `INotesRepository`, `ITaskGroupsRepository` | `SqliteNotesRepository`, `SqliteTaskGroupsRepository`, `NotesDatabase` |
| `IInstrumentAudioService`, `IMetronomeService` | `DeviceDisplayService` (usa `DeviceDisplay.Current`) |
| `InstrumentStringData`, `SupportedLanguages` | `ImagePickerService` (usa `FilePicker`) |
| `AppConstants` | `ScreenBrightnessService` (usa Android brightness APIs) |
| `FlashlightStateService` (Core.Services) | `InstrumentAudioService` (usa `MediaElement`, `Border`) |
| `StopwatchService` (Core.Services) | `MetronomeService` (delega en `MetronomeEngine` + `AudioTrackMetronomePlayer` en Android) |

**Patrón para desacoplar MAUI types en interfaces Core**: Las interfaces `IInstrumentAudioService` e `IMetronomeService` usan `object` en lugar de `MediaElement`/`Border` para no depender de MAUI. Las implementaciones en MAUI hacen el cast explícito.

---

## 4. Navegación

### 4.1 Shell y TabBar

La navegación se basa en **MAUI Shell** con un `TabBar` de dos pestañas:

- **Menú** (`MenuPage`): Página principal con acceso a todas las herramientas.
- **Acerca de** (`AboutPage`): Configuración de tema y créditos.

### 4.2 Navegación entre páginas

Las herramientas se acceden desde `MenuPage` mediante comandos que resuelven páginas desde DI y navegan con `Shell.Current.Navigation.PushAsync()`. Las páginas de instrumentos se acceden desde `TunerPage`.

```
MenuPage
├── FlashlightPage
│   └── ScreenLightPage
├── MicTunerPage
├── TunerPage
│   ├── InstrumentNylonPage
│   ├── InstrumentSteelPage
│   ├── InstrumentBassPage
│   ├── InstrumentUkulelePage
│   ├── InstrumentViolinPage
│   └── InstrumentCharangoPage
├── MetronomePage
├── StopwatchPage
├── CompassPage
├── ManualPage
└── AboutPage (también en TabBar)
```

### 4.3 ToolbarItem (cambio de idioma)

Un `ToolbarItem` en el `AppShell` permite cambiar entre español, inglés y sueco mediante un `DisplayActionSheet`.

---

## 5. Servicios

### 5.1 Registro actual

Todos los servicios están registrados en `MauiProgram.cs` e inyectados por DI.

| Interfaz (Core) | Implementación (MAUI) | Lifetime | Responsabilidad |
|-----------------|----------------------|----------|-----------------|
| `ILanguageService` | `LanguageService` | Singleton | Localización, cambio de idioma, persistencia en `Preferences` |
| `IThemeService` | `ThemeService` | Singleton | Tema oscuro/claro, persistencia |
| `IDeviceStatusService` | `DeviceStatusService` | Singleton | Batería y almacenamiento en **valores numéricos** (`GetBatteryCapacity`, `GetAvailableStorageBytes`, `GetTotalStorageBytes`); devuelve `-1` en fallo |
| `INavigationService` | `NavigationService` | Transient | Navegación Shell (`PushAsync`, `GoToAsync`, `DisplayAlertAsync`), null-safe |
| `ICompassService` | `CompassSensorService` | Singleton | Lectura de brújula (`Compass.Default`) |
| `IOrientationService` | `OrientationSensorService` | Singleton | Lectura de orientación (`OrientationSensor.Default`) |
| `ICompassPositionService` | `CompassPositionService` | Singleton | Posición actual bajo demanda (`Geolocation.Default`) + permiso de ubicación |
| `IFlashlightService` | `FlashlightService` | Singleton | Control de flash (`Flashlight.Default`) |
| `IDeviceDisplayService` | `DeviceDisplayService` | Singleton | Control de brillo y `KeepScreenOn` |
| `IImagePickerService` | `ImagePickerService` | Singleton | Selección de imagen (`FilePicker`) |
| `IFilePickerService` | `FilePickerService` | Singleton | Selección de archivos (PDF/DOCX/XLSX) |
| `IDocumentPdfConverter` | `DocumentPdfConverter` | Singleton | Conversión DOCX/XLSX → PDF (DocIO/XlsIO) |
| `IFlashlightStateService` | `FlashlightStateService` (Core) | Singleton | Persistencia de estado flash entre recreaciones de VM, thread-safe con lock |
| `IStopwatchService` | `StopwatchService` (Core) | Singleton | Cronómetro con `Stopwatch` + `PeriodicTimer`, thread-safe con lock; persiste tiempo y marcas |
| `IMetronomeService` | `MetronomeService` | Singleton | Fachada de persistencia (`Preferences`) que delega en `MetronomeEngine` y en el `IMetronomePlayer` de la plataforma; permite cambiar tempo/compás en caliente y persiste ambos en `Preferences` |
| `IInstrumentAudioService` | `InstrumentAudioService` | Transient | Configuración de cuerdas, reproducción de audio, vibración |
| `ITimeSource` | `RealtimeTimeSource` | Singleton | Reloj monotónico (`UtcNow` + `ElapsedRealtimeNanos`) para el suavizado temporal de la brújula |
| `INotesRepository` | `SqliteNotesRepository` | Singleton | CRUD de notas en SQLite local |
| `ITaskGroupsRepository` | `SqliteTaskGroupsRepository` | Singleton | CRUD de listas de tareas (con sus ítems) en SQLite local, guardado transaccional |

**ViewModels**: registrados como **Transient** (instancia nueva por navegación, sin estado residual), salvo `BoardViewModel`, que es **Singleton** porque su estado (el dibujo) debe sobrevivir a salir y volver a la página (ver §18.1).

### 5.2 Lifetime de servicios

| Servicio | Lifetime | Justificación |
|----------|----------|---------------|
| `LanguageService` | Singleton | Sin estado persistente en memoria, seguro como Singleton |
| `ThemeService` | Singleton | Sin estado mutable |
| `DeviceStatusService` | Singleton | Lee datos en cada llamada, sin estado |
| `NavigationService` | Transient | Resuelve páginas desde DI, nuevo en cada llamada |
| `CompassSensorService` | Singleton | Comparte datos de sensores entre componentes |
| `OrientationSensorService` | Singleton | Comparte datos de sensores entre componentes |
| `CompassPositionService` | Singleton | Wrapper de `Geolocation.Default`, sin estado persistente entre lecturas |
| `FlashlightService` | Singleton | Wrapper de `Flashlight.Default` |
| `DeviceDisplayService` | Singleton | Wrapper de `DeviceDisplay.Current` |
| `ImagePickerService` | Singleton | Wrapper de `FilePicker` |
| `ScreenBrightnessService` | Singleton | Control de brillo nativo Android |
| `FlashlightStateService` | Singleton | Persiste estado flash entre recreaciones de VM |
| `StopwatchService` | Singleton | Persiste el estado del cronómetro (corriendo/pausado) y las marcas entre recreaciones de VM |
| `MetronomeService` | Singleton | Comparte el `AudioTrack` y el hilo de render entre navegaciones; recrear el stream por navegación provocaba tirones al inicio |
| `InstrumentAudioService` | Transient | Estado de audio y vibración por instancia, aislado por ViewModel |
| **ViewModels** (excepto `BoardViewModel`) | **Transient** | Cada navegación obtiene nueva instancia; evita estado residual entre sesiones |
| `BoardViewModel` | Singleton | La página es Singleton y el estado del dibujo vive en el VM; con Transient se perdía al navegar fuera (§18.1) |

### 5.3 Logging y diagnóstico

- **Configuración de logging** en `MauiProgram.cs`. En Debug se usa `AddDebug()`; en **todas** las configuraciones se registra además `FileLoggerProvider` (Core), que escribe una línea por entrada en `DiagnosticsPaths.LogFilePath` (`FileSystem.AppDataDirectory/NavajaSuiza.log`). En Release este es el **único** proveedor, así que es el que conserva el rastro de un crash en dispositivos sin depurador.
- **`FileLoggerProvider`** (`NavajaSuiza.Core/Services/FileLoggerProvider.cs`, cubierto por `NavajaSuiza.Test/FileLoggerProviderTests.cs`): thread-safe con `lock`, crea el directorio si falta y **recorta por tamaño** (borra el archivo al superar 512 KB) para no crecer sin límite. Nunca propaga excepciones de E/S.
- **Excepciones no controladas**: `App.SetupGlobalErrorHandling()` cuelga `AppDomain.CurrentDomain.UnhandledException` y `TaskScheduler.UnobservedTaskException`, y en Android además `AndroidEnvironment.UnhandledExceptionRaiser` (`#if ANDROID`, sin marcar `Handled`). Todas se registran como `Critical`/`Error` en el archivo.
- **Info de arranque**: `App.LogStartupInfo()` escribe versión, build, plataforma y modelo al iniciar, para contextualizar el log.
- **Exponerlo al usuario**: en `AboutPage`, botón **"Ver diagnóstico"** (abre el log interno directamente en `TextReaderPage` vía `INavigationService`, sin picker ni exportar), botón **"Compartir diagnóstico"** (share sheet `Share.Default`, con `ContentType="text/plain"` para que WhatsApp y otras apps acepten el `.log`) y botón **"Guardar en el dispositivo"** (`FileSaver.Default.SaveAsync` de CommunityToolkit.Maui: diálogo nativo "Guardar en…" / SAF, sin permisos adicionales). Si aún no existe el log, muestran un aviso. Claves de texto en `AppResources` (es/en/sv). Límite: solo captura excepciones **managed** (incluidas las del binding de Java); un crash puramente nativo no aparece y requiere `logcat` o el informe de errores del dispositivo.

---

## 6. Herramientas (Features)

### 6.1 Linterna (`FlashlightPage`)
- Encender/apagar linterna del dispositivo.
- **Intensidad variable (solo Android)**: control por `CameraManager.TurnOnTorchWithStrengthLevel`. El soporte se detecta leyendo `CameraCharacteristics.FLASH_INFO_STRENGTH_MAXIMUM_LEVEL`; solo se considera compatible si el máximo es mayor que 1. Esa clave existe desde Android 13, por lo que en versiones anteriores la función queda deshabilitada.
- El flash se enciende siempre al nivel elegido, incluso durante las señales SOS y HELP.
- **No interfiere con el sistema**: el nivel se lee de `CameraCharacteristics.FLASH_INFO_STRENGTH_DEFAULT_LEVEL` al iniciar la app y el valor elegido por el usuario solo vive en memoria mientras la app está abierta. Al apagar el flash, `CameraManager.SetTorchMode(false)` devuelve el hardware a su nivel por defecto de forma automática, sin intervención del código.
- Si el teléfono declara intensidad variable pero no declara un nivel por defecto, se usa el máximo.
- Cuando el dispositivo no es compatible, el control queda visible pero deshabilitado y se muestra un aviso en rojo (`MyDangerLight`/`MyDangerDark`).
- En iOS y demás plataformas se usa `Flashlight.Default` y no hay intensidad variable: la API pública solo permite encendido y apagado.
- Navegar a pantalla de luz completa (`ScreenLightPage`).
- Manejo de errores con reversión de estado.
- **Estado flash persistente**: `FlashlightStateService` (Singleton) mantiene `IsFlashOn` entre recreaciones de VM Transient.
- **Botones con converter**: `BoolToColorConverter` con `FalseColorLight`/`FalseColorDark` para soporte theme-aware. Reemplaza DataTriggers que no revertían correctamente el estilo base en MAUI.

### 6.2 Luz de pantalla (`ScreenLightPage`)
- Pantalla a brillo máximo y encendida.
- Control de brillo nativo solo en Android (`Window.Attributes.ScreenBrightness`).
- Restaura brillo original al salir.

### 6.3 Afinador / Instrumentos (`TunerPage`)
- Selección de instrumento: Guitarra Nylon, Guitarra Acero, Bajo, Ukulele, Violín, Charango.
- Cada instrumento tiene su propia página con componente reutilizable de cuerdas.
- Audio reproduction via `MediaElement` con clips WAV pregrabados.
- Animación de vibración en las cuerdas al tocar.

### 6.4 Metrónomo (`MetronomePage`)
- BPM ajustable (50-350), con cambio en caliente durante la reproducción.
- BPM preciso: tocar la tarjeta de BPM abre un diálogo numérico (`DisplayPromptAsync`, teclado numérico, valor inicial = BPM actual). Una entrada no numérica se ignora y una fuera de rango se ajusta con `MetronomeTempo.Clamp` (50-350).
- Compases: 2/4, 3/4, 4/4, 5/4, 6/8, 7/8, 9/8, 11/8, 12/8, con cambio en caliente. Solo se listan los que suenan distinto: con el mismo número de pulsos el sonido es idéntico (p. ej. 3/8 = 3/4).
- Carrusel circular de compases: flechas ‹ › para cambiar; el seleccionado se muestra como fracción apilada resaltada (fondo acento) y a los lados el anterior y el siguiente en texto pequeño.
- BPM también con flechas ‹ › junto al número (de 1 en 1, con `MetronomeTempo.Clamp`); el slider sigue disponible para ajuste rápido.
- Sonido de acento (1er tiempo) y normal (tiempos restantes).
- **Android**: motor de `AudioTrack` en modo streaming continuo (`AudioTrackMetronomePlayer`). El hilo de render sintetiza el clic y lo coloca en la muestra exacta que le indica `MetronomeSampleClock`, con prioridad `URGENT_AUDIO`. El tempo se deriva del reloj de audio, no de `Task.Delay`, y el cambio de tempo conserva la fase.
- **Otras plataformas**: `MediaElementMetronomePlayer` con el scheduler de tiempos absolutos (`MetronomeScheduler`).
- **Núcleo compartido**: `MetronomeEngine` serializa inicio/fin con un semáforo y garantiza que cada arranque vaya precedido de un stop, de modo que nunca coexisten dos sesiones de reproducción (la causa de los bucles huérfanos). `MetronomeTempo` concentra el rango de BPM y la traducción de firma de tiempos; `MetronomeClick` sintetiza el clic como PCM, sin depender de archivos WAV.
- El BPM y el compás se persisten en `Preferences` y se restauran al abrir la página.
- **Concurrencia (Android)**: `AudioTrackMetronomePlayer` usa una `Session` interna que posee todo el estado del hot path (track, reloj, clicks, cola pendiente, posición); el hilo de render solo lee y escribe su propia sesión. El único objeto compartido (el reloj, para el cambio en caliente de tempo/compás) se protege con `_clockLock`. El ciclo de vida se resuelve por referencia de sesión, y si un `Stop` no logra detener al hilo anterior dentro del timeout, se suelta el `AudioTrack` (`CompareExchange`) para que el hilo viejo lo libere al salir; así nunca hay dos escritores sobre el mismo stream.

### 6.5 Brújula (`CompassPage`)
- Lee sensor de brújula (`Compass.Default`) y orientación (`OrientationSensor.Default`).
- Dirección cardinal en 16 puntos (N, N-NE, NE, etc.).
- Indicador de inclinación del dispositivo (pitch/roll via quaternion).
- Navega hacia atrás si los sensores no son soportados.
- **Suavizado temporal**: filtro exponencial **basado en tiempo** (`alpha = 1 - e^(-dt/τ)`, τ=0.2 s) con **deadband de 1.2°**: solo se aplica cuando el cambio supera ese umbral, lo que elimina el temblor sin retrasar giros reales. El `dt` sale de `ITimeSource.ElapsedRealtimeNanos` (reloj monotónico), no de `DateTime`. Maneja wrap-around 360°/0° correctamente.
- **Corrección de declinación magnética**: tras obtener posición con "Mi ubicación" (`LocateAsync`), aplica `Android.Hardware.GeomagneticField` para convertir el rumbo magnético en rumbo verdadero; sin posición usa el magnético.
- **Cardinales localizados y ciclo de vida**: las 16 direcciones se cachean por idioma y se reconstruyen en `LanguageChanged`; `CompassViewModel` implementa `IDisposable` y libera la suscripción al idioma.
- **Eficiencia de batería**: `SensorSpeed.UI` en vez de `SensorSpeed.Fastest`. Suficiente para actualización de UI, menor consumo.
- **Calibración manual**: Botón "Calibrar Brújula" que ejecuta flujo de 7 segundos (instrucción → calibrando → completado) con texto localizado. No se ejecuta automáticamente al entrar.
- **Protección contra crashes**: `OnNavigatedTo` síncrono con fire-and-forget seguro (try/catch). Unsubscribe antes de Stop() para evitar eventos post-limpieza.
- **Posición actual bajo demanda**: botón "Obtener mi posición" (`LocateCommand`) que consulta el GPS una sola vez, sin rastreo continuo. Grilla 2×2 con latitud, longitud, altitud y precisión horizontal.
  - Coordenadas en grados y minutos decimales con hemisferio: `S 47° 23.434'` / `W 123° 2.740'`. Formato **invariante de cultura** (`CultureInfo.InvariantCulture`) porque la coma decimal rompe la notación de coordenadas.
  - Altitud (`Location.Altitude`) y precisión (`Location.Accuracy`) son `double?`; `null` o `0` se muestra como "no disponible". La altitud real requiere hardware con barómetro/GPS compatibles.
  - Flujo: `IsAvailable` (`Geolocation.Default.IsEnabled`) → permiso `ACCESS_FINE_LOCATION` vía `Permissions.LocationWhenInUse` → `GeolocationRequest(GeolocationAccuracy.High, 20s)` con `RequestFullAccuracy = true` (Android 12+).
  - `IsLocating` deshabilita el botón y muestra "Buscando señal...". Errores diferenciados: ubicación desactivada, permiso denegado (`UnauthorizedAccessException`) y fallo genérico.
  - `StopSensors()` cancela el `CancellationTokenSource` de posición para no dejar lecturas pendientes al salir de la página.

### 6.6 Afinador por micrófono (`MicTunerPage`)
- Detecta la nota real que suena por el micrófono (cromático, ~30–1500 Hz): YIN con autocorrelación vía FFT (`Fft`, `YinPitchDetector`), mapeo a nota + cents (`NoteMapper`) y mediana deslizante (`PitchSmoother`).
- `MicTunerViewModel`: anillo de 8192 muestras, hop 2048, gate por RMS derivado de `SensitivityDb` (−40 dBFS por defecto, ajustable con ‹ › y persistido vía `IPreferencesService`), claridad mínima (`MinClarity` = 0.5), zona muerta (`CentsDeadZone` = 3), retención de 100 ms y publicación a UI vía `SynchronizationContext`.
- Captura en Android con `AudioRecordCaptureService` (`AudioRecord` mono PCM16, `Unprocessed` con fallback a `Mic`, serializado con `SemaphoreSlim`), permiso `RECORD_AUDIO`; auto-inicio al entrar y vuelta atrás si se rechaza.
- La aguja (`TunerGaugeView`) anima el movimiento y el color por cents sale de `TuningState` vía `TunerPalette`.
- Es adicional al afinador de referencia por instrumentos (`TunerPage`), que **emite** audio; este **escucha**.

### 6.7 Manual (`ManualPage`)
- Página informativa estática.

### 6.8 Acerca de (`AboutPage`)
- Toggle de tema oscuro/claro con persistencia. En el **primer arranque** se aplica y persiste el tema oscuro (`ThemeService.ApplySavedTheme()` llama `SaveThemePreference(true)` cuando no hay preferencia guardada). El tema se aplica en `CreateWindow()` **antes** de crear la ventana (`App.xaml.cs`), garantizando dark desde el primer frame sin parpadeo de tema claro; la llamada ya no cuelga de `OnStart()`.
- **Versión** leída en runtime vía `IAppInfoService` (`AppInfo.Current`); única fuente de verdad: el `.csproj` (`ApplicationDisplayVersion`/`ApplicationVersion`). No duplicar versión en constantes.
- **Enlaces**: URLs centralizadas en `AppConstants.About` (Core) y abiertas con `ILauncherService` (`Launcher.Default`). El botón de donación solo se muestra si `DonationUrl` está configurada; el botón de repositorio fue eliminado.
- **Sitio web**: línea `© 2026 | francisco-dev.cl` completa como hipervínculo (un solo label con `TapGestureRecognizer`) hacia `AppConstants.About.WebsiteUrl`, con el color de texto del sistema (compatible tema claro/oscuro), igual que el label de versión (sin subrayado ni opacidad).
- **Versión 3 partes**: `ApplicationDisplayVersion=1.10.2` (texto libre válido en Android/iOS) y `ApplicationVersion=4` como build interno.
- **Diagnóstico**: botones "Ver diagnóstico" (abre el log interno en el lector de texto), "Guardar en el dispositivo" (`FileSaver`, diálogo nativo) y "Compartir diagnóstico" (share sheet) para el log de la app (`NavajaSuiza.log`); ver §5.3.

### 6.8.1 Indicadores de estado del menú (`MenuPage`)
- **Batería y almacenamiento se muestran como semáforo**: un `Ellipse` de 10 px junto a cada etiqueta, más el valor numérico a la derecha. El color **refuerza** la lectura, nunca la reemplaza: el número sigue visible porque el color por sí solo no es accesible para usuarios daltónicos.
- **Estados** (`StatusLevel`, enum en Core) mapeados a color del semáforo:

  | Estado | Color | Recurso |
  |--------|-------|---------|
  | `Ok` | Azul | `MyAccentBlue` `#2196F3` |
  | `Warning` | Naranja | `MyAccentOrange` `#FF990A` |
  | `Danger` | Rojo | `MyOn` `#FF0000` |
  | `Unknown` | Gris | `MyOff` (valor base, sin `DataTrigger`) |

  `Unknown` es el valor por defecto del `Ellipse` y se aplica cuando el dispositivo no entrega lectura, de modo que el punto nunca queda sin color definido.
- **Umbrales asimétricos por diseño**: la batería se evalúa por **porcentaje** y el almacenamiento por **bytes absolutos**.

  | Estado | Batería | Disco libre |
  |--------|---------|-------------|
  | Verde | ≥ 60% | ≥ 5 GB |
  | Naranja | 31-59% | 2-5 GB |
  | Rojo | ≤ 30% | < 2 GB |

  El almacenamiento **no** puede usar porcentajes: 20% libre puede ser correcto en un disco de 128 GB y crítico en uno de 16 GB.
- **El formateo a texto vive en `MenuViewModel`, no en el servicio.** El servicio devuelve números crudos porque XAML no puede comparar strings, y porque el umbral necesita la magnitud real. `FormatBytes()` y el mapeo a `StatusLevel` están en el VM.
- **`Core` no puede exponer colores de MAUI.** Por eso el VM expone el enum `StatusLevel` (agnóstico de plataforma) y el XAML lo traduce con `DataTrigger`; exponer `Color` desde Core rompería el build de los cuatro TFMs, igual que ocurrió con `MainThread`.
- **Se muestra solo el espacio libre**, no `usado / total`: la capacidad nominal de marketing (128 GB) no coincide con la partición real (~119 GB), y mostrar ambos invite a comparar con Ajustes y desconfiar. El total sigue disponible en `GetTotalStorageBytes()` por si se requiere.

### 6.9 Cronómetro (`StopwatchPage`)
- Iniciar/pausar/reiniciar con display `HH:mm:ss.mmm` (3 decimales) y **registro de marcas (vueltas)**.
- **Botones fijos** (no intercambian icono): `Play` (arranca; si ya corre, agrega una marca a la lista sin detener) y `Stop` (detiene; oprimido de nuevo limpia el cronómetro y la lista, dejando `00:00:00.000`).
- **Marcas**: `StopwatchLap` (Number, Split, Delta) en `ObservableCollection`; cada marca guarda el tiempo acumulado y la diferencia con la anterior, mostradas en una lista. Las marcas viven en `StopwatchService` (Singleton) y el VM las refleja en `Initialize()`.
- **Servicio Singleton en Core**: `StopwatchService` usa `System.Diagnostics.Stopwatch` + `PeriodicTimer` (intervalo 16 ms), thread-safe con lock. La UI se actualiza por evento `Tick` con `TimeSpan`.
- **Detención instantánea**: el ticker verifica cancelación antes de cada emisión y `Stop()` cancela antes de resetear, evitando que un tick residual "siga contando" tras pausar/reiniciar.
- **Marcas persistentes**: viven en el servicio Singleton (no en el VM Transient), por lo que persisten al salir y volver a la página y se limpian únicamente con el reset (segundo toque de Stop).
- **Estado persistente entre navegaciones**: al salir de la página el conteo continúa (patrón `FlashlightStateService`); `StopwatchViewModel.Initialize()` resincroniza al volver.
- **Borrado de una marca individual**: cada fila de la lista tiene un botón `icon_delete.png` al final que pide confirmación (`INavigationService.DisplayAlertConfirmAsync`, mismo patrón que Notas) y elimina solo esa marca.
- **Correlativos densos**: al borrar, `StopwatchService.RemoveLap(int index)` renumera para que no queden huecos y recalcula el delta de las marcas siguientes. `Number` es una propiedad almacenada e inmutable (`Number { get; init; }`), no un índice, y `StopwatchLap` no admite mutación, así que `RenumberLaps()` reconstruye las instancias. El delta es la distancia hasta la marca anterior **que existe** (`Split[i] - Split[i+1]`, la más antigua contra cero): borrar la marca 2 de [10 s, 25 s, 40 s] deja `2 · 00:00:40 · +30 s` y `1 · 00:00:10 · +10 s`.
- **El borrado opera por índice, no por referencia**: dentro de un `DataTemplate` el `BindingContext` es cada `StopwatchLap`, por lo que `CommandParameter="{Binding .}"` sí resuelve la marca, pero `Command="{Binding DeleteLapCommand}"` no encontraría el comando. Por eso el botón enlaza con `BindingContext.DeleteLapCommand` y `Source={x:Reference StopwatchPageRoot}`, igual que `NotesPage`.
- **Fondo de fila**: las filas usan `AppThemeBinding` con `MyPrimaryLight`/`MyPrimaryDark`, que es el fondo del estilo implícito de `Border` (`Styles.xaml`), y no `MyBackground`, que es un color fijo sin variación por tema.
- **Iconos**: botones fijos `icon_play.png` (Play/Marca) y `icon_stop.png` (Stop/Reset), sin `DataTrigger`. El asset `icon_stopwatch.png` se usa como icono del ítem del cronómetro en `MenuPage`.
- **Nota de dimensionado de íconos en `Button`**: según la documentación oficial de MAUI, los bitmaps **no se escalan** para ajustarse al `Button`; el tamaño recomendado del bitmap es de 32 a 64 unidades independientes del dispositivo. `Padding` solo define el espacio interior y `WidthRequest`/`HeightRequest` dimensionan el botón, ninguno redimensiona el ícono. Por eso el botón de borrar es de 44×44 con `Padding="10"`.
- **Nota de threading**: el `Tick` se dispara desde hilo background; validado en dispositivo, .NET MAUI refleja correctamente los cambios de propiedades bindables en la UI.

### 6.10 Guía del usuario (`GuidePage`)
- **Acceso**: desde `AboutPage` vía comando `OpenGuideCommand` (`INavigationService.PushAsync("GuidePage")`) y botón localizado `AboutOpenGuideText`.
- **Recurso multidioma**: assets `Resources/Raw/guide/USER_GUIDE.{es,en,sv}.md` (default español, fallback a `USER_GUIDE.es.md` si el idioma activo no existe). Se resuelven con `ILanguageService.GetCurrentLanguage()`. Los tres manuales mantienen la **misma numeración de secciones** (9 en total, la última es "Estado del dispositivo" con el semáforo del menú): al agregar una sección hay que actualizar el índice **y** los tres idiomas, porque el `Contenido` es un lista literal en cada archivo.
- **La sección 9 documenta los umbrales del semáforo** (batería por porcentaje, almacenamiento por GB libres absolutos) para que el manual de usuario y §6.8.1 no se desincronicen. La tabla de colores del manual es la versión legible para el usuario de la de §6.8.1, que además incluye los valores hexadecimales.
- **Render**: `IMarkdownToHtmlConverter` en Core con **Markdig 1.4.0** (`UseAdvancedExtensions`), imágenes embebidas como **data URI** (se leen de los assets y se inyectan en el HTML para que funcionen offline en el WebView), CSS de tablas para las dos columnas por feature y regex que captura tanto `![alt](archivo)` como `<img src="...">`.
- **Tema**: la guía era la única superficie visual sin soporte de tema, porque el WebView renderiza HTML plano y `AppThemeBinding` no aplica ahí. `ConvertToHtml(markdown, isDarkTheme, imageDataUris)` recibe el tema y elige entre dos paletas alineadas con `Resources/Styles/Colors.xaml` (`MyBackgroundLight/Dark`, `MyPrimaryTextLight/Dark`, `MyBackgroundMenuLight/Dark`); `Border` y `Muted` son las mezclas necesarias para tablas, citas y `hr`, que no existen en ese diccionario. **Descartado `prefers-color-scheme`**: ese media query refleja el modo oscuro del sistema operativo, no `Application.Current.UserAppTheme`, que la app gobierna con su propio toggle en `AboutPage`; con `prefers-color-scheme` la guía se desincronizaría del resto de la app al usar el toggle interno. La guía no usa enlaces ni bloques de código, así que no se estilan.
- **Recarga dinámica**: `GuidePage` se suscribe a `LanguageChanged` y a `ThemeChanged` en `OnNavigatedTo`, y se desuscribe de ambos en `OnNavigatingFrom`; al cambiar el idioma o el tema con la guía abierta, `LoadGuideAsync()` re-renderiza el HTML (`HtmlContent` del `GuideViewModel`). `ThemeChanged` lo emite `ThemeService.ApplyTheme` después de setear `UserAppTheme`, y el tema vigente se lee de `IThemeService.IsDarkTheme`.
- **Barras del sistema (Android)**: la responsabilidad vive en **el tema**, no en runtime. Decisión: **opt-out de edge-to-edge** con `<item name="android:windowOptOutEdgeToEdgeEnforcement">true</item>` en un style `Maui.MainTheme` (parent `Maui.MainTheme.Base`) en `Platforms/Android/Resources/values/styles.xml`, y el color `#243042` de ambas barras se define **como items del tema** (`android:statusBarColor`, `android:windowLightStatusBar=false`, `android:navigationBarColor`, `android:windowLightNavigationBar=false`): con el opt-out la app queda en modo legacy y el tema aplica los colores en todas las versiones (incluidas Android 15/16). **No se usan las llamadas runtime** `SetStatusBarColor`/`SetNavigationBarColor` (deprecadas desde API 35): su uso dispara en Google Play el aviso "la app usa APIs o parámetros obsoletos para la pantalla de borde a borde". El style `MauiAppBarLayout` (`android:background` `#243042`) se mantiene: colorea el toolbar superior. Causa del cambio: en Android 16 la barra inferior de navegación mostraba otro color (el edge-to-edge la hace transparente e ignora las llamadas). El archivo `styles.xml` estuvo excluido del build por una línea `AndroidResource Remove` en el `.csproj` (eliminada; el recurso compilado se verificó en `obj/.../res/values/styles.xml`). **Verificado en runtime** en emulador y en dos dispositivos Android 16 (Galaxy S22 y Pixel 7), más Galaxy A11 (Android 12): barras `#243042` y apariencia correcta. **Reverificado en emulador API 36** (verificación del usuario, 2026-10-10): las barras se mantienen `#243042` al pintarse vía tema, sin llamadas runtime.
- **Manejo de error**: si no se puede cargar, se muestra `GuideLoadErrorText` localizado.
- **DI**: `IMarkdownToHtmlConverter` (Singleton), `GuideViewModel` (Transient) y `GuidePage` (Singleton) registrados en `MauiProgram.cs`.
- **Identidad de app**: `ApplicationTitle` = "Navaja Suiza" y `ApplicationId` = `com.nefelin.navajasuiza` (consistente con `AndroidManifest.xml`; el README ya documentaba ese ID en el APK firmado).

### 6.11 Notas y tareas (`NotesPage`)
- **Dos conceptos separados**: una **nota** (`Note`: título + contenido) y una **lista de tareas** (`TaskGroup`: título + `CreatedAt` + ítems `TaskItem`). Cada uno tiene su propio modelo de dominio, entidad de persistencia, repositorio y ViewModel (SOLID), en lugar de una sola entidad "nota" con un flag `IsTask` y una colección de ítems serializada.
- **Dominio** (Core.Models): `Note`, `TaskGroup`, `TaskItem` y `TaskImportance` (Alta/Media/Baja). Cada `TaskItem` lleva `Id` propio para poder identificarlo y editarlo. Las listas de tareas no tienen campo de contenido.
- **Persistencia** (MAUI): `NotesDatabase` concentra la conexión `SQLiteAsyncConnection` (`sqlite-net-pcl`, archivo `navajasuiza.db3` en `FileSystem.AppDataDirectory`) y crea las tres tablas (`NoteEntity`, `TaskGroupEntity`, `TaskItemEntity`). `TaskItemEntity` referencia a su grupo con `TaskGroupId` (`[Indexed]`) y conserva `Position` para el orden. `SqliteNotesRepository` implementa `INotesRepository`; `SqliteTaskGroupsRepository` implementa `ITaskGroupsRepository`.
- **Guardado transaccional**: `SqliteTaskGroupsRepository.SaveAsync` corre dentro de `RunInTransactionAsync`: inserta/actualiza el grupo, borra los ítems que ya no están (comparando `Id`) y hace upsert de los ítems por `Id` reasignando `Position` según el orden de la lista. `DeleteAsync` borra los ítems del grupo y el grupo en la misma transacción (sin depender de FK en cascada de SQLite).
- **Sin migración legacy**: el esquema anterior (una tabla de notas con `IsTask`/`ItemsJson`) no se migró; se recrea la base desde cero. **No hay auto-borrado de la base en código**: un cambio de esquema requiere resetear `navajasuiza.db3` de forma explícita.
- **Read-models + selector**: `NotesPage` usa un `DataTemplateSelector` (`NotesItemTemplateSelector`) sobre read-models `NotesListItem` (`NoteListItem`/`TaskGroupListItem`), de modo que el dominio no se expone a la vista. `NotesViewModel` hace dos consultas (notas y grupos) y arma las `NotesSection` con **Tareas** primero y luego **Notas**, ordenadas por `CreatedAt` descendente.
- **Checklist interactivo**: los ítems de la tarjeta se envuelven en `TaskItemListItem` (ObservableObject); al marcar la casilla actualiza el `TaskItem` origen y dispara el guardado del grupo. La tarjeta muestra la fecha en formato `dd-MM-yyyy` (`CreatedAtText`) y solo navega al editor al tocar el encabezado, para no chocar con los checkboxes.
- **Búsqueda**: filtra notas por título/contenido y listas por título o por el texto de sus ítems.
- **Editores separados**: `NoteEditorViewModel`/`NoteEditorPage` y `TaskEditorViewModel`/`TaskEditorPage`. `NotesViewModel` navega pasando el read-model como parámetro (`INavigationService.PushAsync("TaskEditorPage", task)`, recuperado con `TakeNavigationParameter`).
- **Validaciones al guardar**: una nota requiere título **o** contenido (`NotesValidationNoteText`); una lista de tareas requiere el nombre del grupo (`NotesValidationTaskText`). Si falta, se muestra un aviso con título `NotesValidationTitleText` en vez de fallar en silencio.
- **Confirmación de borrado**: notas, listas de tareas y cada tarea dentro del formulario piden confirmación reutilizando el texto genérico `NotesDeleteTitleText`/`NotesDeleteConfirmationText` con `CommonYesText`/`CommonNoText`. El borrado de una tarea en `TaskEditorViewModel.DeleteTaskAsync` es asíncrono por este motivo.
- **i18n**: claves `NotesCreateNoteText`, `NotesEditTitleText`, `NotesCreateTaskText`, `NotesEditTaskTitleText`, `NotesSectionTasksText`, `NotesSectionNotesText`, `NotesDeleteTitleText`, `NotesDeleteConfirmationText`, `NotesValidationTitleText`, `NotesValidationNoteText` y `NotesValidationTaskText` en los tres `.resx`.
- **DI** (`MauiProgram.cs`): `NotesDatabase` (Singleton), `INotesRepository`→`SqliteNotesRepository` y `ITaskGroupsRepository`→`SqliteTaskGroupsRepository` (Singleton), y `NotesViewModel`/`NoteEditorViewModel`/`TaskEditorViewModel` (Transient).

### 6.12 Recordatorios de notas y listas de tareas
- **Alcance**: notas (`Note.ReminderAt`) y listas de tareas (`TaskGroup.ReminderAt`). Disparo **único** e **inexacto** (sin alarmas exactas). Se cancela automáticamente al borrar la nota o la lista. Tocar la notificación **abre la app** (sin deep link a la nota/lista concreta).
- **Implementación propia por plataforma** (sin NuGet): `IReminderScheduler` en Core; `ReminderScheduler` en MAUI con `#if ANDROID` (`AlarmManager.SetAndAllowWhileIdle` + receiver `NoteReminderReceiver` + `NotificationChannel`) / `#elif IOS || MACCATALYST` (`UNUserNotificationCenter`) / no-op en Windows. En Android las horas locales se convierten a UTC (`ToUniversalTime()`); iOS conserva las notificaciones pendientes entre reinicios.
- **Scope por tipo de entidad (`ReminderKind.Note` / `ReminderKind.TaskGroup`)**: las tablas `NoteEntity` y `TaskGroupEntity` son autoincrement independientes y comparten valores de `Id`. Sin scope, la nota Id=3 y la lista Id=3 usarían el mismo `requestCode` de `PendingIntent` (la igualdad de `PendingIntent` de Android ignora los extras y depende del `requestCode`) y la misma notificación en iOS (`identifier`), por lo que un recordatorio pisaría al otro. Solución: `ReminderScheduler.ToNotificationId(kind, id)` = `(kind << 24) | id` como requestCode/id de notificación en Android, y `"{kind}:{id}"` como identifier en iOS; el receiver recibe el id ya scopeado en el extra `notificationId`.
- **Permisos**: Android solicita `POST_NOTIFICATIONS` (API 33+) mediante `RequestPermissionAsync`; **no** se usa `SCHEDULE_EXACT_ALARM`.
- **Persistencia**: columna `ReminderAt` (`DateTime?`) agregada a `NoteEntity`/`Note` y a `TaskGroupEntity`/`TaskGroup`; sqlite-net la incorpora a bases existentes con `ALTER TABLE ADD COLUMN` al abrir (verificar en el emulador con una base de datos preexistente).
- **UI**: fila con `Switch` + `DatePicker` + `TimePicker` en `NoteEditorPage` **y** en `TaskEditorPage`; campana (`icon_bell_ring.png`) como indicador en la tarjeta de la nota. Una hora en el pasado bloquea el guardado con `NotesReminderPastText`; sin permiso de notificación también bloquea con `NotesReminderPermissionText`.
- **i18n**: `NotesReminderSectionText`, `NotesReminderNotificationTitleText`, `NotesReminderNotificationBodyText`, `NotesReminderPastText` y `NotesReminderPermissionText` en los tres `.resx`; para listas, `TasksReminderNotificationTitleText`/`TasksReminderNotificationBodyText` (nuevas en es/en/sv) reutilizando las claves genéricas de sección/pasado/permiso.
- **Limitación**: sin re-agendado tras reinicio (`BOOT_COMPLETED` diferido): las alarmas de Android se pierden al apagar el equipo.

---

## 7. Localización

### 7.1 Sistema implementado

Sistema de localización custom basado en archivos `.resx`:

- **Idiomas soportados**: Español (es-CL, default), Inglés (en-US), Sueco (sv-SE).
- **Archivos**: `AppResources.resx` (default), `AppResources.en.resx`, `AppResources.sv.resx`.
- **Persistencia**: Idioma guardado en `Preferences.Default` con key `app_language`.

### 7.2 Mecanismos

- **En XAML**: Markup extension `{extensions:Translate KeyText}` que vincula a `LocalizationResourceManager.Instance`.
- **En C#**: `LocalizationResourceManager.Instance["KeyText"]` o `ILanguageService.GetString("KeyText")`.
- **Cambio dinámico**: `LanguageService` dispara evento `LanguageChanged` que los ViewModels suscriben para actualizar UI.

### 7.3 Extensiones clave

- `LocalizationResourceManager`: Singleton que gestiona `CultureInfo` y accede a `AppResources.ResourceManager`.
- `TranslateExtension`: Markup extension XAML que crea un `Binding` al resource manager.

---

## 8. Modelos de datos

Ubicados en `NavajaSuiza.Core/Models/`:

### `InstrumentStringData`
```csharp
public class InstrumentStringData
{
    public string Note { get; set; }        // Nota musical (ej: "E2")
    public string AudioName { get; set; }   // Archivo WAV (ej: "GN_01_E2.wav")
    public string Description { get; set; } // Descripción (ej: "82.41 Hz")
    public int Thickness { get; set; }      // Grosor de la cuerda (para UI)
}
```

### `SupportedLanguages`
Constantes estáticas para códigos de idioma: `"es"`, `"en"`, `"sv"`.

### `AppConstants`
Constantes centralizadas agrupadas por dominio (Metronome, Instruments).

---

## 9. Componentes reutilizables

| Componente | Propósito |
|-----------|-----------|
| `InstrumentStringComponent` | Cuerda individual de instrumento con propiedades bindables (Note, AudioName, Description, Thickness), registro de audio y vibración |
| `InstrumentBody` | Cuerpo visual del instrumento (ContentView vacío, solo wrapper) |
| `LoadingComponent` | Indicador de carga |

---

## 10. Convertidores

| Converter | Función |
|-----------|---------|
| `BoolToColorConverter` | Convierte `bool` a color (TrueColor/FalseColor). Soporta `FalseColorLight`/`FalseColorDark` para theme-aware |
| `InvertedBoolConverter` | Invierte `bool` (true→false, false→true). Usado para `!IsBusy` en bindings de IsEnabled |
| `StringNotEmptyConverter` | `string` no vacío/no blanco → `true`. Usado para la visibilidad de mensajes (error, vacío, confirmación). `ConvertBack` lanza `NotSupportedException` |

---

## 11. Assets de audio

32 archivos WAV en `Resources/Raw/`:

| Prefijo | Instrumento | Cantidad |
|---------|-------------|----------|
| `GN_` | Guitarra Nylon | 6 |
| `GS_` | Guitarra Acero | 6 |
| `B_` | Bajo | 4 |
| `U_` | Ukulele | 4 |
| `V_` | Violín | 4 |
| `C_` | Charango | 6 |
| `tik_` | Metrónomo | 2 |

---

## 12. Plataformas y permisos

### Permisos Android (`AndroidManifest`)
- `CAMERA`
- `FLASHLIGHT`
- `ACCESS_COARSE_LOCATION` / `ACCESS_FINE_LOCATION` (posición bajo demanda, ver 6.5)
- `WRITE_EXTERNAL_STORAGE` con `android:maxSdkVersion="28"` (solo para exportar la pizarra en Android API 21–28; ver 18.1)

**Ubicación**: re-Agregada a propósito para la función "Mi posición" de la brújula (6.5), revirtiendo parte de la tarea 33. Se solicita en runtime solo al presionar el botón y únicamente mientras la app está en uso; no hay rastreo en background. Google Play requiere declarar el uso de ubicación en el Data safety del release.

**`INTERNET`**: lo re-inyecta `CommunityToolkit.Maui` en el manifest fusionado (`obj/.../AndroidManifest.xml`); permiso *normal*, se conserva.

**No declarados** (principio de mínimo privilegio, eliminados): `BATTERY_STATS` (protegido, no se usa; ver batería abajo), `ACCESS_NETWORK_STATE`, `INTERNET` (en el manifest fuente).

### Lectura de batería sin permisos
MAUI `Battery.Default` en Android exige `BATTERY_STATS` (permiso protegido `signature|privileged`, red flag en Play). `PlatformDeviceStatusSource.GetBatteryCapacity()` en Android usa `BatteryManager.GetIntProperty(Android.OS.BatteryProperty.Capacity)` (API 21+, síncrono, sin permiso); `Battery.Default` queda como fallback en otras plataformas.

### ABIs / empaquetado Android (`RuntimeIdentifiers`)
- `AndroidSupportedAbis` quedó **obsoleta** (warning XA0036) en .NET 10 / Android SDK 36; se reemplazó por `RuntimeIdentifiers` condicionados al target Android: `android-arm;android-arm64;android-x64` → `armeabi-v7a` (32-bit), `arm64-v8a`, `x86_64`. Un solo APK cubre todos los dispositivos; Play usará AAB.
- Dispositivos budget pueden correr Android **solo 32-bit** (caso real: Galaxy A11 `SM-A115M`, Android 12, `ro.product.cpu.abi=armeabi-v7a`); un APK sin `armeabi-v7a` falla con "app no compatible" (`INSTALL_FAILED_NO_MATCHING_ABIS`).
- Los builds **Debug** de MAUI apuntan a `x86_64` (emulador): no instalar en teléfonos reales. Validar ABI con `adb shell getprop ro.product.cpu.abi`.

### Soporte mínimo por plataforma
| Plataforma | Versión mínima |
|-----------|---------------|
| Android | API 21 (5.0) |
| iOS | 15.0 |
| macOS | 15.0 |
| Windows | 10.0.17763.0 |

---

## 13. Decisiones de diseño

| Decisión | Razón |
|----------|-------|
| MVVM con CommunityToolkit | Ecosistema MAUI estándar, source generators para boilerplate |
| Shell navigation | Navegación nativa MAUI con soporte para rutas y TabBar |
| Core + MAUI (separación) | Interfaces compartidas en Class Library, implementaciones en MAUI |
| Servicios Singleton vs Transient | Singleton para servicios sin estado mutable persistente (sensores, wrappers de APIs de plataforma); Transient para servicios con estado por instancia (audio de instrumentos, metrónomo, ViewModels) |
| Localización por .resx | Mecanismo nativo .NET, soporte XAML y C#, fallback automático |
| Audio via MediaElement | Componente nativo del CommunityToolkit.Maui con soporte multiplataforma |
| `StopwatchService` Singleton + UI por evento `Tick` | Lógica de cronómetro 100% pura (testeable) en Core; la VM Transient se suscribe/resincroniza en cada navegación |
| `allowBackup="false"` en Android | Las Notas son datos locales sensibles; sin respaldo automático ni transmisión (formulario Data Safety simple). Evaluado SQLCipher para cifrado en reposo, descartado por ahora: cifrar sin poder exportar la clave impide restaurar notas en otro dispositivo; respaldar la clave anula la protección |
| Separación Nota / lista de tareas (`Note`, `TaskGroup`, `TaskItem`) | Cada concepto con dominio, persistencia, repositorio y ViewModel propios, en vez de una sola entidad "nota" con flag `IsTask` e ítems serializados en JSON; más limpio, testeable y alineado con SOLID (§6.11) |

---

## 14. Plan de optimización

### Fase A — Corrección de issues de código (SENIOR)

| # | Issue | Archivo(s) | Severidad | Estado |
|---|-------|-----------|-----------|--------|
| 0 | Renombrar `PagesViewModel/` → `ViewModels/` | Carpeta + referencias | Baja | ✅ Completado |
| 1 | `CompassViewModel` no extiende `BaseViewModel` | `CompassViewModel.cs` | Alta | ✅ Completado |
| 2 | `ScreenLightViewModel.Cleanup()` oculta al padre sin `override` | `ScreenLightViewModel.cs` | Alta | ✅ Completado |
| 3 | Logs copy-paste en 5 ViewModels de instrumentos | `Instrument*ViewModel.cs` | Media | ✅ Completado |
| 4 | `ImageProcessingService.ProcessImageAsync` lanza `NotImplementedException` | `ImageProcessingService.cs` | Media | ✅ Completado (servicio eliminado) |
| 5 | Código muerto/comentado en múltiples archivos | Varios | Baja | ✅ Completado |
| 6 | Carpeta `Behaviors/` vacía | `.csproj` | Baja | ✅ Completado |
| 7 | ViewModels Singleton → Transient | `MauiProgram.cs` + ViewModels | Alta | ✅ Completado |
| 8 | `InstrumentStringComponent` resuelve DI manualmente | `InstrumentStringComponent.xaml.cs` | Media | ✅ Completado (AudioService via BindableProperty) |
| 9 | `MetronomeService` usa `System.Timers.Timer` | `MetronomeService.cs` | Baja | ✅ Completado (migrado a scheduler asíncrono con `Stopwatch` y `MetronomeScheduler`) |
| 10 | `B_00_B0.wav` eliminado | `Resources/Raw/` | Baja | ✅ Completado (commit 7248906) |
| 16 | CompassPage crash Android | `CompassPage.xaml.cs`, `CompassViewModel.cs` | Alta | ✅ Completado |
| 17 | Compass calibración automática | `CompassViewModel.cs`, `CompassPage.xaml` | Media | ✅ Completado |
| 18 | Audio de instrumento no se detiene al navegar fuera | `Instrument*Page.xaml.cs` | Alta | ✅ Completado |

### Fase B — Documentación

| # | Tarea | Archivo | Estado |
|---|-------|---------|--------|
| 11 | Actualizar `README.md` con estructura real | `README.md` | ✅ Completado |

### Fase C — Separación Core + MAUI

| # | Tarea | Archivo | Estado |
|---|-------|---------|--------|
| 12 | Crear proyecto `NavajaSuiza.Core` (Class Library) | `.csproj` + estructura | ✅ Completado |
| 13 | Migrar interfaces compartidas | Core | ✅ Completado |
| 14 | Migrar `SupportedLanguages` a Core | Core/Models | ✅ Completado |
| 15 | Migrar `BaseViewModel` a Core | Core/ViewModels | ✅ Completado |
| 16 | Eliminar duplicados en MAUI | MAUI/Services/Interfaces | ✅ Completado |
| 17 | Actualizar referencias en proyecto MAUI | `.csproj` + usings | ✅ Completado |
| 18 | Verificar build completo | `dotnet build` | ✅ Completado (0 errores) |
| 19 | Migrar ViewModels testables a Core | Core/ViewModels | ✅ Completado (12 ViewModels) |
| 20 | Crear INavigationService en Core | Core/Interfaces | ✅ Completado |
| 21 | Migrar IInstrumentAudioService/IMetronomeService a Core | Core/Interfaces | ✅ Completado (abstracted con object) |
| 22 | Migrar InstrumentStringData a Core | Core/Models | ✅ Completado |
| 23 | Crear AppConstants centralizado | Core | ✅ Completado |
| 24 | Crear NavigationService en MAUI | MAUI/Services | ✅ Completado |
| 25 | Crear proyecto de tests | NavajaSuiza.Test | ✅ Completado (81 tests) |

### Fase D — Enriquecimiento de SKILL.md

| # | Tarea | Archivo | Estado |
|---|-------|---------|--------|
| 26 | Agregar sección MAUI completa al SKILL (transversal) | `SKILL.md` | ✅ Completado |

### Fase E — Cierre de optimización

| # | Tarea | Archivo(s) | Estado |
|---|-------|-----------|--------|
| 27 | Renombrar constantes a UPPER_SNAKE y alinear `.editorconfig` | Core + tests | ✅ Completado |
| 28 | Consolidar `SupportedLanguages` en Core (eliminar duplicado MAUI) | Core/Models + MAUI | ✅ Completado |
| 29 | Eliminar dead code (asset `test.png`, botones Notes/Weather sin Command, typo "Hz Hz", botón TEST, botón "Acerca de" del menú) | Varios | ✅ Completado |
| 30 | Ampliar tests a servicios y ViewModels de instrumentos/tuner (`FlashlightStateService`, `Instrument*ViewModel`, `TunerViewModel`) | `NavajaSuiza.Test` | ✅ Completado (81 tests) |
| 31 | Corregir CI: rama disparadora `main` → `master` + ejecutar solo tests (build MAUI no viable en Windows) + actions `@v5` | `.github/workflows/build.yml` | ✅ Completado (run verde 81/81) |
| 32 | Alinear documentación con el código (lifetimes, conteo de ViewModels, bug #18/19) | `DEVELOPMENT.md`, `README.md`, `SKILL.md` | ✅ Completado |

**Cierre**: La fase de optimización del proyecto queda cerrada. Deuda técnica conocida y documentada: los servicios MAUI (`LanguageService`, `MetronomeService`, `InstrumentAudioService`, etc.) no tienen tests automatizados de forma deliberada (requeriría un test project MAUI de costo elevado para una app de este alcance). La verificación runtime fue realizada por el usuario en dispositivo y validada por los tests automatizados en CI.

### Fase F — Play Store readiness (release)

| # | Tarea | Archivo(s) | Estado |
|---|-------|-----------|--------|
| 33 | Reducir permisos Android a mínimo (quitar `BATTERY_STATS`, location, network, `INTERNET` del source) | `Platforms/Android/AndroidManifest.xml` | ⚠️ Parcialmente revertido: `ACCESS_FINE_LOCATION`/`ACCESS_COARSE_LOCATION` re-agregados para la posición bajo demanda de la brújula (6.5). `BATTERY_STATS` e `INTERNET` siguen fuera. `ACCESS_NETWORK_STATE` no se declara en el source, pero `CommunityToolkit.Maui.MediaElement` (ExoPlayer/androidx.media3) lo re-inyectaba en el manifest fusionado; se elimina con `tools:node="remove"` en `Platforms/Android/AndroidManifest.xml` (verificado: 0 ocurrencias en el fusionado). |
| 34 | Empaquetado multirarquitectura (RIDs arm/arm64/x64; A11 32-bit compatible) | `NavajaSuiza_.NET10.csproj` | ✅ Completado (APK Release fat 122,2 MB, 3 ABIs) |
| 35 | Batería sin `BATTERY_STATS` vía `BatteryManager` (Android) | `PlatformDeviceStatusSource.cs` | ✅ Completado |
| 36 | Cronómetro: marcas persisten entre navegaciones (servicio Singleton) | Core (`Stopwatch*`) + tests | ✅ Completado (144 tests) |
| 37 | Guía del usuario multi-idioma y multi-tema (Markdig, assets `USER_GUIDE.{es,en,sv}.md`, recarga al cambiar idioma o tema) | Core + MAUI (GuidePage) | ✅ Completado (214 tests) |
| 38 | Identidad de app para la tienda (`ApplicationId com.nefelin.navajasuiza`, título "Navaja Suiza") | `NavajaSuiza_.NET10.csproj` | ✅ Completado |

**Estado de release (2026-10-10)**: app **publicada en Google Play, en Internal testing y Closed testing** (pista `Prueba cerrada - Alpha`, release `1.1.97-prueba-cerrada`, AAB firmado aceptado; la vía de Internal testing está activa y se puede subir una versión nueva cuando haga falta). Privacy Policy **publicada** en `https://www.francisco-dev.cl/navaja-suiza/privacy-policy` (fuente en `PRIVACY_POLICY.md`, trilingüe + bloque Astro), **`allowBackup=false` decidido** (Notas solo locales, sin transmisión) y targetSdk 36 (cumple). **Siguiente paso**: completar los 14 días continuos de prueba cerrada con testers opted-in (al día 10, con 35 testers; el requisito de 12 testers ya se supera) y luego solicitar la revisión de producción.

- **Advertencia de DEX/ofuscación en Play Console**: la app la muestra (ofuscación ~1%) porque supera 10 MB de DEX sin comprimir. Es una **limitación estructural de .NET for Android** (R8 fijado en `-dontobfuscate`, issue `dotnet/android#12535`): no se corrige desde el proyecto, y el umbral de 25% rige recién en **feb-2027** (detalles y verificación en SKILL §11.18). No bloquea la subida de 1.10.0.
- **Release 1.10.0 (build 2)**: agregar recordatorios por notificación a listas de tareas, campana en tarjeta de lista, guía con imágenes `board_01/02`, `notes_03/04` y texto de recordatorios; `ApplicationDisplayVersion=1.10.0`, `ApplicationVersion=2` (máximo histórico 1).
- **Release 1.10.2 (build 3, actual)**: ajustes de espaciado, layout y tamaños para pantallas pequeñas (S10e); `ApplicationDisplayVersion=1.10.2`, `ApplicationVersion=3`. El próximo release usará `ApplicationVersion=4`.
- **Play Protect (minSdk)**: la primera subida de 1.10.0 fue rechazada por `minSdkVersion=21`; corregido a **24** en `SupportedOSPlatformVersion` (android) del csproj. Detalle y verificación en SKILL §11.19.

---

## 15. Hallazgos y deuda técnica

### 15.1 Bugs corregidos

1. **`CompassViewModel` no extiende `BaseViewModel`**: Corregido — ahora extiende `BaseViewModel` correctamente.
2. **Logs copy-paste en ViewModels de instrumentos**: Corregido — cada ViewModel ahora tiene su propio mensaje correcto.
3. **`ScreenLightViewModel.Cleanup()` oculta al padre sin `override`**: Corregido — ahora usa `override` y llama a `base.Cleanup()`.
4. **`InstrumentStringComponent` resuelve DI manualmente**: Corregido — ahora usa `BindableProperty AudioService` con binding desde XAML.
5. **Código muerto/comentado**: Eliminado en ThemeService, InstrumentNylonViewModel, MetronomeViewModel, MetronomeService, IMetronomeService, AppShell, FlashlightViewModel, MenuPage.
6. **`ImageProcessingService` e `IImageProcessingService`**: Eliminados completamente (servicio sin implementación funcional).
7. **SkiaSharp packages**: Eliminados (sin uso).
8. **Carpeta `Behaviors/` vacía**: Eliminada.
9. **Carpeta `PagesViewModel/` renombrada** a `ViewModels/`.
10. **UTF-8 encoding corregido** en archivos que tenían caracteres corruptos.
11. **FlashlightPage DataTrigger stuck**: DataTriggers no revertían estilo base al desactivarse. Reemplazados por `BoolToColorConverter` con Binding directo y soporte theme-aware (`FalseColorLight`/`FalseColorDark`).
12. **FlashlightViewModel Transient sin persistencia**: `IFlashlightStateService` (Singleton) ahora persiste estado `IsFlashOn` entre recreaciones de VM.
13. **NavigationService null warnings**: CS8602/CS8604 por desreferencias posiblemente null. Separado en dos pasos con null checks explícitos.
14. **TunerPage re-entrancy**: Clicks rápidos en botones de instrumentos creaban múltiples instancias. Solucionado con guard `IsBusy` + `InvertedBoolConverter` para deshabilitar botones durante navegación.
15. **FlashlightStateService sin thread-safety**: Agregado `lock` para proteger acceso concurrente a `IsFlashOn`.
16. **CompassPage crash en Android**: Navegar desde brújula a About y volver a Menú causaba `JavaProxyThrowable`. Causa: `async void OnNavigatedTo` con `await` de sensores + suscripciones duplicadas a eventos de sensores. Solución: `OnNavigatedTo` síncrono con fire-and-forget seguro, VM cacheado, unsubscribe antes de Stop().
17. **Compass calibración automática innecesaria**: Calibración se ejecutaba cada vez que se abría la brújula con `Task.Delay` de 7 segundos, causando UX deficiente. Solución: calibración manual con botón + feedback visual con mensajes localizados.
18. **Audio de instrumento no se detiene al navegar/cambiar de tab**: El `MediaElement` del Page Singleton podía retener audio al cambiar de tab Shell o al re-navegar a un instrumento. Se evaluó cambiar `InstrumentAudioService` a Singleton, pero se descartó (rompe el aislamiento de estado por instancia). **Solución final**: llamada a `TunerMediaElement.Stop()` en `OnNavigatedTo` de cada página de instrumento (antes de registrar el nuevo MediaElement) + limpieza en `OnDisappearing` (`StopAllStringAsync`, `ClearStringBorders`). El servicio permanece **Transient**.

19. **AboutPage navigation crash en Android**: `GoToAsync("//AboutPage")` causaba `JavaProxyThrowable` en Android. El botón interno del menú era redundante con el tab inferior. Se eliminó el botón, `NavigateToAboutCommand` y el workaround `IsDevelopment` asociado. El acceso a About queda por el tab inferior del TabBar.

20. **`TestingPage`/`TestingViewModel` vacíos**: Página de pruebas sin implementación, botón TEST oculto por `IsDevelopment`. Eliminada junto con sus registros DI, entry de `.csproj` y botón de menú.
21. **Almacenamiento del menú nunca mostraba el valor real**: `DeviceStatusService` consultaba `Environment.ExternalStorageDirectory` (`/storage/emulated/0`), que con **almacenamiento por ámbito** no es confiable, y el `catch` mudo devolvía `"N/A"` sin explicar la causa. Corregido — ahora usa `Environment.DataDirectory` (partición `/data`, la que el usuario ve en Ajustes) en Android y `FileSystem.Current.AppDataDirectory` + `DriveInfo` en iOS/MacCatalyst/Windows, donde antes devolvía siempre `"N/A"`. Los `catch` ahora loguean con `_logger.LogWarning(ex, ...)`.
22. **Batería del menú marcaba mal**: `Battery.Default.ChargeLevel` usaba `level > 0`, lo que excluía `0%` y mostraba `"N/A"` con la batería agotada. Corregido a `level >= 0`. Además el `int?` implícito de `GetIntProperty` ahora coalesce a `-1`.
23. **Valores por defecto mentirosos del menú**: `AvailableStorage` arrancaba en `"0 GB"` (afirmaba cero espacio libre) y `BatteryLevel` en `"0%"`. Ambos ahora `"N/A"` con `StatusLevel.Unknown`, que distingue "no lo sé" de "cero".

21. **Batería no visible tras la limpieza de permisos**: MAUI `Battery.Default` exige `BATTERY_STATS` en Android. Solución: lectura con `BatteryManager.GetIntProperty(BatteryProperty.Capacity)` (sin permiso). `BATTERY_STATS` NO se re-agrega (permiso protegido, red flag en Play).

22. **Cronómetro: las marcas se perdían al navegar**: `Laps` vivía en el ViewModel (Transient). Solución: persistencia en `StopwatchService` (Singleton); las marcas se limpian únicamente con el reset (segundo toque de Stop).

23. **Metrónomo: jitter y deriva acumulada del clic**: el scheduler usaba `PeriodicTimer` con salto al UI thread, lo que acumulaba deriva. Solución: scheduler de tiempos absolutos con `Stopwatch` (`Stopwatch.StartNew()` + `nextTick - stopwatch.Elapsed`) y `Android.Media.SoundPool` para la reproducción; `MediaElement` queda solo como fallback cuando `SoundPool` no está disponible. **Sin dependencias nuevas.** No se extrajo un `MetronomeClickService` por plataforma: la latencia quedó resuelta sin necesidad de una capa nueva. Referencia: jfversluis/Plugin.Maui.Audio#89 documenta latencia de 150-200 ms incluso con player precargado. **Verificado en runtime** por el usuario en emulador Android (arranque desde Visual Studio): clic normal y acentuado auditionados sin deriva.

24. **Despliegue en emulador desde Visual Studio se agotaba esperando el proceso**: el lanzador expiraba con "No se pudo obtener el id. de proceso para 'com.nefelin.navajasuiza'" durante el arranque en frío (~6 s) combinado con Fast Deployment (`monodroid-debug: Not starting the debugger as the timeout value has been reached`). **Diagnóstico anterior corregido**: la causa **no** era que `adb` estuviera fuera del PATH. Verificado en esta máquina: `adb` sigue fuera del PATH (ni en variables de sistema ni de usuario, y sin `ANDROID_HOME`/`ANDROID_SDK_ROOT`) y el despliegue funciona igual, porque Visual Studio resuelve el Android SDK por su cuenta. El fallo era **intermitente**, del mismo tipo que el bloqueo de Smart App Control. **Verificado**: la app despliega y arranca desde Visual Studio sin pasos manuales.

25. **Limpieza de código muerto, catches silenciosos y recursos huérfanos** (complementa el punto 5):
    - `FlashlightViewModel`: eliminados la propiedad `IsLightOn` y la dependencia única de `ILanguageService`, con su suscripción a `LanguageChanged` y su `Cleanup()` vacío. `FlashlightPage.xaml` ya no declara `BoolToStatusText` ni `BoolToActionText`.
    - `BoolToLocalizedStringConverter` eliminado: quedó huérfano al quitar esas dos declaraciones. Sus etiquetas de linterna tenían los valores **invertidos** (`FlashlightStatusOffText` = "Encendido") y `FramingModeFillText` era una etiqueta obsoleta, ya que el modo `AspectFill` se muestra con `FramingModeCoverText`.
    - Catches silenciosos con traza: `FlashlightViewModel` ahora recibe `ILogger<T>` para los fallos de apagado antes y después de Morse; `CompassPage.xaml.cs` y `ThemeService` usan `Debug.WriteLine`. Se conservan los `catch (OperationCanceledException)` y los fallbacks deliberados.
    - 8 claves sin uso eliminadas de `AppResources.resx`, `AppResources.en.resx` y `AppResources.sv.resx`: `FlashlightActionOnText`, `FlashlightActionOffText`, `FlashlightStatusOnText`, `FlashlightStatusOffText`, `FramingModeFillText`, `PdfReaderEmptyHintText`, `CompassCalibrationIconText` y `WeatherText`. Las 3 tablas quedan con paridad exacta entre idiomas, con BOM UTF-8 y CRLF preservados.

- **Ripple del cronómetro al registrar una vuelta**: cerrado en dispositivo físico. `AppConstants.Stopwatch.TICK_INTERVAL_MS` está en **16 ms** (~60 actualizaciones de `ElapsedText` por segundo). **Verificado por el usuario en un Android físico**: el contador va fluido y el síntoma de saltos visibles **no se reproduce**. Esto contradice la medición de laboratorio previa (el emulador daba peor con 16 ms que con 10 ms), y confirma que **el emulador no es representativo** para este síntoma porque renderiza por software y amplifica el efecto; las conclusiones de rendimiento del cronómetro deben tomarse en hardware real, no en emulador. El intervalo de 16 ms queda como el valor definitivo. Contexto para el registro: el síntoma solo aparecía en emulador y el contador nunca se atrasaba (el valor siempre era correcto), lo que descartaba un backlog de valores obsoletos. Se evaluó que la causa podría ser el `await` de `RunTickerAsync` (`StopwatchService.cs:147`) sin `ConfigureAwait(false)`, que dejaría el ciclo `Tick` → `OnTick` → `ElapsedText` en el hilo de UI; **no se aplicó** ni se midió porque en hardware real no hay problema que resolver. **No es una regresión del borrado de marcas** (el diff de `StopwatchService` solo agrega `RemoveLap`/`RenumberLaps`, fuera de la ruta del tick).

- **Metrónomo: pulso desordenado con latidos saltados a alta velocidad, solo en dispositivo físico**: reportado por el usuario en todas las firmas de tiempos, con mayor incidencia entre 200-280 BPM, en forma de clics mezclados y deshilachados. **Causa estructural: el metrónomo se temporizaba con `Task.Delay` y disparaba un clic por latido**, lo que ata el tempo al scheduler del sistema. Ese enfoque tiene tres defectos estructurales que el análisis inicial no cerró: (1) `Task.Delay` no garantiza precisión y su jitter es del orden de los milisegundos, que a 300 BPM (200 ms de intervalo) es comparable al propio intervalo; (2) `StartAsync`/`StopAsync` no estaban serializados, así que dos llamadas concurrentes podían sobrescribir los campos `_cts`/`_timerTask` y dejar **bucles huérfanos** que nadie cancelaba y que seguían sonando; (3) la capa de audio tenía **dos fuentes simultáneas** (`SoundPool` como ruta principal y `MediaElement` como fallback) que podían solaparse en el mismo latido. El arreglo inicial de la rama de recuperación de `MetronomeScheduler.GetTick` (`MetronomeScheduler.cs:19`), que reancla el calendario en `elapsed + interval` en vez de `elapsed + 2 * interval`, **mejoró el síntoma pero no lo eliminó**: el usuario confirmó la mejoría y luego la reaparición tras un rato de uso, lo que descartó el scheduler como causa raíz. **Solución definitiva**: reconstruir el motor sobre el reloj de audio. En Android, `AudioTrackMetronomePlayer` mantiene un stream PCM continuo y `MetronomeSampleClock` coloca cada clic en la muestra exacta que le toca, con el hilo de render en prioridad `URGENT_AUDIO`; el tempo deja de depender del scheduler y el cambio de tempo conserva la fase. El clic se sintetiza en `MetronomeClick` (PCM, sin archivos WAV), con la cola de un clic que se parte contra el borde del buffer arrastrada al siguiente para que no suene truncada. La ruta `SoundPool` y su fallback se eliminaron por completo: hay **una sola fuente de audio**. `MetronomeEngine` serializa inicio/fin con un semáforo y garantiza que cada arranque vaya precedido de un stop, con lo que nunca coexisten dos sesiones. En las plataformas sin `AudioTrack` se usa `MediaElementMetronomePlayer` con el `MetronomeScheduler` ya corregido. **Sin dependencias nuevas**: `Android.Media.AudioTrack` pertenece al SDK de Android. **Verificación**: 350 tests pasan, incluidos los nuevos de `MetronomeSampleClock` (espaciado constante a alta velocidad, acento en el primer tiempo de cada compás, fase conservada al cambiar tempo), `MetronomeClick` y `MetronomeEngine` (toda llamada `Start` va inmediatamente precedida de un `Stop`, incluso con `Start`/`Stop` concurrentes); builds Windows y Android sin errores. **Verificado en runtime** por el usuario en un **dispositivo físico**: el pulso suena correcto, sin latencia audible, que es donde el defecto se manifestó originalmente. El emulador no es representativo para este síntoma. Nota de API: en .NET for Android 36 los tipos del binding se llaman `Android.Media.ChannelOut` y `Android.Media.Encoding`; los antiguos `AudioChannelOut`/`AudioEncoding` ya no existen, y `Android.Media.Stream` choca con `System.IO.Stream`, por lo que el player usa un alias.

- **Status bar naranja en Android 16 y botones OK/Cancel de los diálogos de fecha/hora con color equivocado**: dos síntomas con causa común en `colorPrimary`/`colorAccent` = `#FF990A` (`values/colors.xml`). (1) Los botones de `DatePicker`/`TimePicker` se pintaban con `colorAccent`; cambiarlo afectaría a todos los controles de la app, así que se crearon `Platforms/Android/Handlers/NavajaDatePickerHandler.cs` y `NavajaTimePickerHandler.cs` (override de `CreateDatePickerDialog`/`CreateTimePickerDialog`, pintado con `GetButton(...).SetTextColor("#FF990A")` en `ShowEvent`), registrados en `MauiProgram.cs` con `ConfigureMauiHandlers` bajo `#if ANDROID`. (2) En Android 16 la status bar quedaba naranja porque el edge-to-edge forzado ignora `SetStatusBarColor` y la franja mostraba `MauiAppBarLayout` con `?attr/colorPrimary`; primero se sobrescribió ese style con `#243042` en `values/styles.xml` (archivo que estaba excluido del build por una línea `AndroidResource Remove` en el `.csproj`, eliminada). Después se fue a la raíz desactivando el edge-to-edge en el tema (`Maui.MainTheme` con `windowOptOutEdgeToEdgeEnforcement=true`) y el color `#243042` de ambas barras se define como items del tema — ver "Barras del sistema (Android)" y SKILL §11.16 —: la franja naranja deja de existir porque la status bar vuelve a ser opaca. **Verificado en runtime** por el usuario en emulador, Galaxy S22 y Pixel 7 (Android 16) y Galaxy A11 (Android 12). Detalle del diagnóstico: por inspección de IL, el único `Window.SetStatusBarColor` de `Microsoft.Maui.Controls` está en `ModalFragment.OnCreateDialog` (páginas modales, no usadas), así que nadie re-pinta la barra en reposo.

26. **`TextReaderPage` se cerraba al abrir un archivo de texto**: el `Editor` declaraba `FontFamily="Courier New"`, que no está incluida como asset; MAUI lanzaba `Java.Lang.RuntimeException: Font asset not found Courier New` (`Android.Graphics.Typeface.createFromAsset`) y la app se cerraba. Se detectó porque quedó en `NavajaSuiza.log` como `[Warning] [Microsoft.Maui.FontManager]` (las caídas managed no controladas sí se registran como `[Critical]`; esta no apareció así). Corregido quitando la fuente (queda la por defecto).

---

### 15.2 Issues pendientes (Backlog)

- ~~**Disposición del `CancellationTokenSource` del ticker**~~ **Resuelto**: `StopwatchService` liberaba el `cts` en `CancelTicker` mientras el `PeriodicTimer` podía tener un `WaitForNextTickAsync` pendiente (riesgo de `ObjectDisposedException` en el lazo fire-and-forget). Ahora el `cts` lo libera el `finally` de `RunTickerAsync` (dueño de su ciclo de vida) y `CancelTicker` solo cancela y anula la referencia bajo lock. La excepción original no se logró reproducir (el `WaitForNextTickAsync` corta por `IsCancellationRequested` antes de registrar el token); el cambio es un endurecimiento de corrección sin efecto observable.
- ~~**Pruebas sin poder ejecutar localmente por Smart App Control**~~ **Resuelto** al migrar a xUnit.net v3 (ver §19). El bloqueo era `Code Integrity` contra `xunit.runner.visualstudio.testadapter.dll`, que venía sin firma digital en todas las versiones publicadas (verificado en 4.0.0 y 3.1.5, con `Get-AuthenticodeSignature`). xUnit v3 usa un runner in-process que no carga ese assembly sin firmar, por lo que la suite ahora corre local y en CI con el mismo comando. Nota: `dotnet remove package` solo borra la referencia del `.csproj`; la `PackageVersion` centralizada en `Directory.Packages.props` hay que eliminarla a mano, y el archivo queda sin salto de línea final.
- ~~**Sin pruebas directas de `DeviceStatusService`**~~ **Resuelto**: las lecturas de plataforma se extrajeron a `IDeviceStatusSource` (`PlatformDeviceStatusSource` en MAUI) y la lógica de validación/fallback se movió a `NavajaSuiza.Core/Services/DeviceStatusService.cs`, ahora con cobertura directa en `NavajaSuiza.Test/DeviceStatusServiceTests.cs` (mapeo batería/fallback de nivel, storage y `-1` ante excepciones).
- ~~**Inconsistencia de wrapping en el export de la Pizarra**~~ **Resuelto por decisión**: el export ya respeta el tamaño del lienzo (mismo encuadre que la pantalla) y el texto se dibuja a tamaño pleno; el desborde a la derecha es el comportamiento esperado, así que no se envuelve ni se encoge en el export. Detalle en §18.1.
- ~~**Metrónomo: cierre de la app al reproducir, solo en un Motorola One Fusion (Android 11)**~~ **Resuelto**: el **log a archivo de §5.3** capturó un `System.IndexOutOfRangeException` en `AudioTrackMetronomePlayer.Accumulate`, llamado desde `FillBuffer` en el hilo de render (crash **managed**, no nativo). Causa raíz: el clic sintetizado dura `MetronomeClick.DURATION_MS` (50 ms → 2400 muestras a 48 kHz), mayor que el buffer de `AudioTrack` (1928 frames en ese dispositivo); la cola pendiente que se parte contra el borde del buffer desbordaba el siguiente. Fix: `bufferFrames = max(GetMinBufferSize, MetronomeClick.SampleCount(DURATION_MS))`, que garantiza que el buffer nunca sea menor que un clic. Se agregó además la instrumentación `ILogger` en `Start`/`RenderLoop` y el refactor de concurrencia por sesión (§6.4). **Verificado en runtime** por el usuario en el dispositivo que fallaba; el build 5 (AAB) se subió a Play Console.

---

## 16. Referencias

- **SKILL.md**: Guía transversal de patrones .NET Senior (APIs REST + MAUI).
- **AGENTS.md**: Reglas de operación para OpenCode en este proyecto.
- **README.md**: Documentación general del proyecto (estructura, arquitectura y uso).
- **NavajaSuiza.Core**: Class Library con interfaces y modelos compartidos.

---

## 17. Publicación en Google Play

Pasos para publicar `NavajaSuiza` en Google Play (proceso de mantenedor, no documentación de usuario):

1. **Redactar la política de privacidad**: texto trilingüe (es/en/sv) en `PRIVACY_POLICY.md`. **`allowBackup=false` decidido** (19/09/2026): las Notas solo viven en el dispositivo; no hay transmisión que declarar por respaldo. Hacer lo mismo para Data Safety.**✅ Hecho**
2. **Publicar la política en la web**: subir el texto a una página pública de `francisco-dev.cl` (ej. `.../privacy-policy`) y obtener la URL. **✅ Publicado en `https://www.francisco-dev.cl/navaja-suiza/privacy-policy`**
3. **Pegar la URL en Play Console**: en el listing, campo "Política de privacidad" → la URL pública (Play solo recibe el link, no archivos).
4. **Completar el formulario Data Safety**: dentro de Play Console, responder casillas coherentes con el comportamiento real (Notas = datos del usuario solo locales; cámara = solo linterna, sin captura; batería/sensores = lectura local; sin anuncios/analytics/servidores).
5. **Subir assets del listing**: ícono 512×512, screenshots (mín. 2, recomendado 6–8), textos trilingües ES/EN/SV.
6. **Cargar el Release AAB firmado**: subir el `.aab` (ver README §Release) → Internal testing → Closed testing → Production.

Pasos 1–6 completados: la app está publicada en Internal testing y Closed testing. Estado actual y siguiente paso en §14 Fase F.

---

## 18. Features planadas (backlog de desarrollo)

### 18.1 Pizarra (dibujo)

Entregado (menú lateral):
- **Se eliminó la fila superior de botones.** Las acciones viven en un **menú lateral derecho** que se abre con el botón **☰** (junto al slider de grosor, en `Grid` `Auto,*`): filas con **ícono + texto** (no botones), animación `TranslateToAsync` (200 ms abrir / 160 ms cerrar) y scrim que cierra al tocar.
- Filas: **Lápiz** (desactiva el modo texto), **Texto** (lo activa), **Colores**, **Deshacer**, **Limpiar**, **Guardar** y **Tablero**. El toggle de texto de la barra se conserva en el ViewModel.
- El menú se cierra al salir de la página (`OnDisappearing`).
- Overlay del selector de color con `FallbackValue=False`: antes de que exista el `BindingContext`, `IsVisible` vale `true` por defecto y causaba un destello al entrar.
- Clave nueva `BoardPenText` (es/en/sv); `icon_edit.png` para la fila Lápiz.

Estado: **Fases 1, 2 y 3 implementadas y verificadas** (suite total 375 tests; builds de Android y Windows sin errores, con warnings XamlC no bloqueantes). Fase 2 = export WebP a galería, ahora **transversal vía SkiaSharp** (verificado en emulador Android y en Windows). Fase 3 = texto sobre el lienzo. **Goma descartada**: Deshacer (LIFO) + Limpiar cubren el caso de esta app.

Entregado (Fase 1):
- Lienzo a máximo espacio (`Grid` `Auto,Auto,*`), **sin `ScrollView`** (interceptaba los gestos verticales del dibujo).
- Herramientas: lápiz con grosor inline (slider 1–18), **limpiar todo** y **deshacer** (botones en fila junto a Colores/Pizarra).
- **Paleta de 9 colores en diálogo** overlay (sin fila inline → sin overflow de su ancho), abierto desde el botón "Colores".
- Selector de fondo de pizarra **Dark/Light** (action sheet) desde el botón "Pizarra".
- **Adaptación automática de contraste del lápiz** al cambiar de pizarra (WCAG ≥ 2.5:1): negro sobre oscura → amarillo; blanco sobre clara → negro; rojo (default) se conserva visible en ambas.
- `BoardStroke`/`BoardPoint` y `BoardViewModel` en Core (comandos testables: `Clear`, `Undo`, `SetBoardColor`, `OpenColorPicker`/`CloseColorPicker`/`SelectColor`); `StrokeDrawable` (`IDrawable`) y `BoardPage` en MAUI.
- Ruta `"BoardPage"`, ítem de menú con `icon_board.png`, localización es/en/sv.

Entregado (Fase 2 — Guardar/export a galería):
- **Decisión**: se descartó la persistencia JSON propuesta originalmente (generaba archivos grandes y opacos para el usuario; "no todos saben qué es un JSON"). `Guardar` **exporta el dibujo como imagen WebP a la galería** (comprensible y borrable por el usuario). La pizarra **abre siempre en blanco** (sin restauración).
- **SkiaSharp 4.153.1** (única dependencia nueva, instalada por el usuario): `IBoardImageExporter` (Core) + `BoardImageExporter` (MAUI) con **raster + encode transversal** — una sola implementación para todas las plataformas usando `SKBitmap`/`SKCanvas`/`SKPathBuilder`/`SKPaint` (caps/joins redondos, antialias, mismo estilo que `StrokeDrawable`) y `SKImage.Encode(Webp, 95)`. Reemplaza el raster nativo de Android (`Bitmap`/`Canvas`/`Paint`) y corrige de paso un bug: las coordenadas de trazo ahora **se escalan** junto con el grosor (antes solo se escalaba el grosor).
- Layout de la imagen: **mismo tamaño que el lienzo** (`GraphicsView`) en DIP × densidad de pantalla; sin reencuadre por contenido ni padding. El texto se dibuja a tamaño pleno (sin encoger); si desborda a la derecha, se recorta contra el borde. **Verificado en runtime** por el usuario.
- Guardado por plataforma: **Android** vía `MediaStore.Images` → `Pictures/board.webp` (API 29+ sin permiso; API 21–28 pide `WRITE_EXTERNAL_STORAGE` en runtime, declarado en manifest con `maxSdkVersion="28"`); **Windows** → archivo WebP en Carpeta de imágenes (nombre único con fecha+guid); iOS/MacCatalyst `NotAvailable`.
- El VM expone `BoardExportResult` (`Saved`/`NotAvailable`/`Failed`) y la página muestra el mensaje correspondiente (resx ×3).

Entregado (Fase 3 — Texto):
- **Botón "Agregar texto"** al inicio de la fila de herramientas, con `icons_text.png` (placeholder, el usuario proveerá el icono definitivo). La fila ya tenía `ScrollView Orientation="Horizontal"`, así que el scroll con muchos botones no requirió trabajo.
- **Modo texto por comando**: el botón alterna `IsTextModeActive` y se pinta de `MyAccentOrange` para signaling estado activo, con un `DataTrigger` y un aviso en la fila del slider. Con el modo activo, `StartStroke`/`AddPoint` no dibujan, de modo que el toque en el lienzo abre `DisplayPromptAsync` y escribe el texto en esa posición.
- `BoardText` (contenido, X, Y, `FontSize`, `ColorHex`) y `BoardDefaults.FontSize` (28) en Core, agnósticos de plataforma. El tamaño es **fijo** por decisión del usuario y el texto hereda el color del lápiz activo.
- **Contraste aplicado también a los textos ya creados**: `ApplyContrastToTexts` recorre `Texts` cuando cambia el fondo, con el mismo umbral WCAG 2.5:1 del lápiz. Sin esto el texto quedaba invisible al pasar a pizarra oscura.
- **Historial de undo unificado**: `BoardUndoEntry` (record struct con `Stroke`/`Text`) registra cada elemento en orden cronológico, así que `Undo` saca el último creado sea trazo o texto. La alternativa de comparar timestamps entre colecciones se descartó por más frágil. `Clear` vacía trazos, textos e historial.
- `IBoardImageExporter.ExportAsync` recibe `(strokes, texts, boardColorHex, canvasWidth, canvasHeight, renderScale)`. Se mantiene el enfoque de agregar parámetros en vez de un tipo base `BoardElement` para no refactorizar los trazos que ya funcionaban.
- `BoardImageExporter` dibuja el texto con `SKFont` + `SKTextAlign.Left` (SkiaSharp 4.153.1 ya no expone `SKPaint.TextSize` ni `DrawText(string,...)`), alineado arriba como la pantalla (se compensa la métrica: `y = text.Y·escala − metrics.Ascent`). El export **respeta el tamaño del lienzo**: `BoardViewModel` recibe `CanvasWidth`/`CanvasHeight`/`RenderScale` de `BoardPage` (que los toma del `GraphicsView` y de `DeviceDisplay`), y `IBoardImageExporter.ExportAsync` los usa para rasterizar el bitmap al tamaño del lienzo (DIP × densidad), con trazos y texto en sus coordenadas 1:1. Una pizarra solo con texto exporta igual (`SaveCommand` solo falla si no hay ningún elemento).
- 4 claves i18n nuevas en es/en/sv (`BoardAddTextText`, `BoardTextModeHintText`, `BoardEnterTextTitle`, `BoardEnterTextPrompt`); el total actual es de 153 claves por idioma, con paridad exacta.
- 13 tests nuevos: modo texto, alta con color del lápiz, contenido vacío/en blanco, rechazo con el modo apagado, trazos bloqueados en modo texto, undo en ambos sentidos (texto sobre trazo y trazo sobre texto), limpieza de historial, y contraste del texto al cambiar de pizarra.

Correcciones de render detectadas en dispositivo (Android, emulador):
- **`StrokeDrawable` pasaba `text.X` y `text.Y` como `width`/`height` de `DrawString`** (el 4º y 5º parámetro son dimensiones, no coordenadas). Como el ancho del rectángulo dependía de la coordenada del toque, el corte de línea caía en puntos arbitrarios y el texto se envolvía en vertical al pegarse a la izquierda.
- Se volvió al overload de 8 parámetros calculando el espacio real con `dirtyRect` (el área que MAUI pasa a `Draw`): `availableWidth = dirtyRect.Width - text.X`, `availableHeight = dirtyRect.Height - text.Y`. Con `TextFlow.OverflowBounds` el texto que excede se dibuja en vez de recortarse, así el salto cae en los espacios.
- **El overload de 4 argumentos no sirve para esto**: en Skia delega a `DrawText(value, x, y, ...)`, donde `y` es la **línea base**, no el borde superior. Por eso el texto se salía por arriba de la pizarra y se veía bien solo en la parte de abajo. Con el overload de 8 parámetros + `VerticalAlignment.Top`, `text.Y` vuelve a ser el borde superior.
- ~~**Pendiente**: `SkiaTextLayout` no parte palabras sin espacios (URL, identificadores largos), que pueden desbordar.~~ **Descartado por decisión del usuario**: no se encoge el texto. Se dibuja a tamaño fijo y, si desborda a la derecha, se recorta contra el borde (comportamiento esperado). Con el export a tamaño del lienzo, lo dibujado no se recorta ni se reencuadra.
- El hint de modo texto se envuelve en un `Grid` con `HeightRequest="20"` para reservar el alto: con `IsVisible` directo, el `Label` empujaba la pizarra y reducía su altura al activarse.
- El control de grosor pasó a disposición **inline** (`Grid` de 2 columnas, texto a la izquierda y slider a la derecha) en lugar de apilado vertical.
- **`BoardViewModel` cambió de `AddTransient` a `AddSingleton`** en `MauiProgram.cs`: con Transient, al navegar fuera y volver se resolvía una instancia nueva y el dibujo se perdía. La página ya era Singleton; el estado vive en el VM.
- El label del botón se acortó a "Texto" (`BoardAddTextText` en los tres idiomas).

Fase 4 **descartada por decisión del usuario** (2026-09-30): no habrá botón de compartir, porque la imagen se guarda localmente en la galería y eso ya cubre el caso de uso. Tampoco se implementa el guardado en Photos de iOS, ya que el proyecto no cubre iOS por no disponer de Mac para compilar.

Enfoque técnico de export (referencia):
- **MAUI no exporta `GraphicsView` a archivo**: se re-rasterizan los trazos desde el modelo. Ahora con **SkiaSharp** (una dependencia, raster + WebP transversal para todas las plataformas). Se evaluó un rasterizador propio en Core + encoder PNG (0 dependencias) pero se descartó: más líneas de gráficas que mantener y se perdía el WebP liviano.
- **`MediaSaver`/`FileSaver` de CommunityToolkit no existen en v15.0.1** (verificado en el cache del paquete), por lo que la escritura a galería usa `MediaStore` nativo (solo esa parte es de plataforma).
- SkiaSharp habilita además: export a imagen de futuros dibujos, herramientas de figuras/texto en la Pizarra y gráficos propios (ej. historial del Contador de pasos).

### 18.2 Contador de pasos

Estado: **postergada / fuera de la versión actual** — el usuario confirmó que le serviría, pero no es prioritario y queda fuera del alcance de esta versión. Enfoque definido; pendiente confirmar alcance y autorización para implementar.

Referencia de cómo funciona (contexto técnico):
- El conteo real **no usa GPS**; usa sensores inerciales:
  - **Android `TYPE_STEP_COUNTER`** (API 19+): el SoC/coprocesador de movimiento detecta pasos; entrega cuenta acumulada desde el último reboot. **Sin permiso** y batería mínima; funciona con la app cerrada (lo usan Google Fit/Samsung Health).
  - Base del mecanismo: acelerómetro con detección de picos de la marcha (~1–3 Hz) filtrada con umbrales/suavizado.
  - **iOS:** `CMPedometer`/HealthKit sobre el coprocesador de movimiento; requiere `NSMotionUsageDescription`.
  - **Windows:** sin sensor de pasos nativo → mostrar "no disponible".
- Precisión: buena con sensor dedicado; el error sube con heurísticas (brazos, vehículo).

Enfoque en esta app:
- Servicio interno primero (patrón `Core/Interfaces` + `Services/Implementations`), Android `STEP_COUNTER` como primera iteración; iOS `CMPedometer` después.
- Respaldo del conteo en `Preferences`/JSON local (permite conteo diario con `allowBackup=false`).
- **No crear NuGet por ahora**: el paquete comunitario sería un proyecto aparte (nuevo), solo tras validar el servicio en dispositivos reales (decisión en §13).

Pendiente de definir: ¿conteo solo en primer plano o en segundo plano/cerrada?; ¿historial de días?; ¿reset a medianoche?; ¿dónde se muestra (página propia o dentro de otra)?

### 18.4 Visor de PDF (Syncfusion SfPdfViewer)

Entregado (pestaña Visor):
- **Visor propio en la pestaña "Visor"** (`AppShell`: Menú · Visor · Acerca de). `ViewerPage` + `ViewerViewModel` (Core): lupa "Abrir archivo" (`IFilePickerService`), muestra PDF (`SfPdfViewer`), texto (Editor) u Office/CSV convertido (`IDocumentPdfConverter`) con overlay; sin nombre de archivo. El `SfPdfViewer` se crea de forma diferida (solo cuando hay documento) para que la pestaña vacía abra rápido.
- **Caché de conversiones**: `IDocumentCache` (Core) + `DocumentCacheKey` (SHA-256 del contenido) + `FileDocumentCache` (MAUI; directorio de caché del sistema, tope 25 MB, 7 días, desalojo LRU). `ViewerViewModel` consulta antes de convertir Office/CSV y guarda el PDF resultante. Medido en A11: la segunda apertura del mismo Excel pasó de ~62 s a ~0,3 s.
- **Estado de render**: `IsRendering` se activa al entregar el stream y se apaga con `SfPdfViewer.DocumentLoaded` (o `DocumentLoadFailed`, que muestra error); `IsBusyView` mantiene el spinner durante conversión y render. La lupa aparece solo con el documento cargado.
- **Tiempos medidos (A11, Release)**: carga de PDF en el visor 6–10 s; conversión XLSX ~62 s; copia de un archivo entrante 1–2 s.
- **"Abrir con"**: `MainActivity` declara `IntentFilter` `ACTION_VIEW` (PDF/DOC/DOCX/XLS/XLSX/CSV/texto), copia el `content://` a caché (límite 50 MB, nombre saneado) y lo entrega a `IncomingDocumentService`; luego navega a `//ViewerPage`. En una recreación se ignora el intent (`savedInstanceState`).
- **Visor anterior eliminado**: `PdfReaderPage`, `PdfReaderViewModel`, `PdfReaderPayload`, su botón del menú, el overlay de conversión y sus tests. `TextReaderPage` se mantiene (lo usa el diagnóstico de Acerca de).

Estado: **implementada y verificada en dispositivo real** (Android/Windows build 0 errores; suite total 375 tests; **todas las conversiones y los visores probados en runtime en dispositivo físico**: PDF directo, DOCX, XLSX, CSV→PDF, texto plano y DOC/XLS legacy).

Decisión de alcance:
- **Visor real de PDF mediante Syncfusion `SfPdfViewer`** (paquetes `Syncfusion.Maui.PdfViewer` 34.2.9 + `Syncfusion.Licensing` 34.2.9). Sustituye al visor propio con `#if ANDROID`/`#if WINDOWS` (`Android.Graphics.Pdf.PdfRenderer` + `Windows.Data.Pdf`) que se descartó por decisión del usuario tras probarla en emulador (sept 2026): no se comportaba como un visor real (scroll discreto por página rasterizada, sin búsqueda ni selección de texto).
- **Licencia**: componente comercial; aplica la **Community License** gratuita (empresas y personas: organizaciones <US$1M de ingresos anuales, ≤5 desarrolladores, ≤10 empleados). La clave se **inyecta en build como `AssemblyMetadata`** (`MauiProgram.cs` lee el atributo y llama `SyncfusionLicenseProvider.RegisterLicense` solo si trae valor): se obtiene de la variable de entorno `SYNC_FUSION_LICENSE_KEY` o de la property MSBuild `-p:SyncfusionLicenseKey=...` (definida en el csproj con fallback a vacío). **La clave nunca se hardcodea ni se versiona** en el repositorio. Sin clave configurada el proyecto compila igual (sin registro; el visor mostraría advertencia trial en runtime). El `Syncfusion.Maui.Toolkit` 1.0.11 ya presente es un producto distinto (free) y coexiste sin conflicto.
- El control cubre las 4 TFMs del csproj: Android, iOS, MacCatalyst y Windows (net10). Build verificado en Android y Windows. **iOS y MacCatalyst no son objetivo del proyecto**: no se compilan ni se prueban porque no hay Mac disponible, y su estado es de mejor esfuerzo (código presente por el control de Syncfusion, sin verificación).

Entregado:
- **Router multipropósito (botón único; Fases 1-3)**: `MenuViewModel.NavigateToPdfReader` usa `IFilePickerService.PickDocumentAsync` (PDF/DOCX/XLSX/DOC/XLS/CSV/texto) y detecta el **tipo real por contenido** (`DocumentTypeDetector`: firma `%PDF-` → PDF; entradas ZIP canónicas `word/document.xml` vs `xl/workbook.xml` → DOCX/XLSX; firma OLE `D0CF11E0` → contenedor legacy, resuelto **por extensión** `.doc`/`.xls` → DOC/XLS (Fase 3, límite documentado: renombrados no se detectan); si no hay firma, lee muestra UTF-8 y decide **CSV** si ≥90% de las líneas comparten el mismo conteo de delimitadores `,`, `;` o tab (`GetBestCsvDelimiter`) o **Texto plano** en caso contrario; presencia de byte de control → `Unknown`). El router enruta: **PDF** → se pasa el `path`; **DOCX/DOC/XLSX/XLS/CSV** → `IDocumentPdfConverter.ConvertToPdfAsync` (DocIO `FormatType.Docx`/`Doc`, XlsIO; para CSV `DocumentTypeDetector.DetectDelimiter(path)` detecta el separador real que se pasa a `Workbooks.Open(path, delimitador)`) y se pasa un `MemoryStream`; **Texto plano** → `PushAsync("TextReaderPage", path)` con el path como parámetro; formato no soportado (`Ole`, `Unknown`) → se ignora; error de conversión → alert localizado (`PdfReaderOpenErrorText` + `CommonOkText`). Navegación PDF mediante objeto `PdfReaderPayload` (`Path` o `Stream` + `FileName`). El botón usa el icono `icon_file.png`.
- Core: `PdfReaderViewModel` — overloads `Load(path)` y `Load(Stream, fileName)`; `PdfDocumentStream`, `FileName`, `HintText`, `IsFileLoaded`; `Unload()` libera el stream y resetea el estado. `TextReaderViewModel` (Fase 2) — visor de texto plano: `Content`, `FileName`, `IsFileLoaded`, `Message`; `Load(path)` lee con StreamReader UTF-8 (hasta 2 MB por `MaxBytesToRead`), `Unload()` resetea el estado; error → `TextReaderOpenErrorText` localizado vía `ILanguageService`.
- MAUI: `PdfReaderPage.xaml` con `<syncfusion:SfPdfViewer>` (`DocumentSource="{Binding PdfDocumentStream}"`; el control aporta toolbar, navegación, zoom, búsqueda y selección de texto) + Label de hint cuando no hay documento; `PdfReaderPage.xaml.cs` resuelve el VM en `OnNavigatedTo`, lee `PdfReaderPayload`, y en **`OnDisappearing`** llama `PdfViewer.UnloadDocument()` + `viewModel.Unload()` para liberar memoria del documento. `TextReaderPage.xaml` (Fase 2): `<Editor>` de solo lectura con `FontFamily="Courier New"` y mensaje de error visible cuando `IsFileLoaded=false`; `TextReaderPage.xaml.cs` resuelve el VM en `OnNavigatedTo` con el path como parámetro (`INavigationService.TakeNavigationParameter()` devuelve `string`), `OnDisappearing` → `Unload()`. `DocumentPdfConverter` y `TextReaderPage`/`TextReaderViewModel` registrados en DI. **Indicador de conversión**: `MenuViewModel.IsConverting` (observable) activa un overlay a pantalla completa en `MenuPage` con `ActivityIndicator` (color `MyAccentBlue` para visibilidad en tema claro/oscuro) + texto `PdfReaderConvertingText` ("Convirtiendo a PDF...") durante DOCX/XLSX/CSV; solo PDF y texto directos no lo activan. resx ×3 (claves `PdfReader*` y `TextReaderOpenErrorText`; se eliminaron `PdfReaderEmptyText` y `PdfReaderPageCountText` por quedar sin uso).
- Tests: `PdfReaderViewModelTests` (4), `DocumentTypeDetectorTests` (18: firma PDF, DOCX/XLSX por entrada ZIP canónica, `Unknown` para ZIP sin entrada esperada/bytes inválidos/stream vacío, OLE→`Ole` + por extensión `.doc`/`.xls`/otra, CSV coma/punto-y-coma/tab, texto de una línea→Texto, texto plano y código→Text, preserva posición, lectura por path, `DetectDelimiter` coma/punto-y-coma/tab/default), `MenuViewModelTests` con router (PDF directo, DOCX convertido, CSV convertido, DOC/XLS convertido, texto→`TextReaderPage`, cancelación del picker, `IsConverting` activo durante la conversión y reseteado en éxito/error).

Límites conocidos (no resueltos a propósito):
- **En la build de release el visor va licenciado y no muestra trial**: la clave se inyecta en build desde `SYNC_FUSION_LICENSE_KEY`, por lo que el aviso de trial **no aparece**. La advertencia trial solo surgiría si se compila sin clave.
- Documentos muy grandes: carga y memoria las maneja el control; validar comportamiento en emulador/dispositivo.
- iOS/MacCatalyst: fuera del alcance del proyecto (sin Mac para compilar/probar); el código queda tal cual por el control de Syncfusion, sin verificación de build ni runtime.
- El visor se unload automáticamente al salir de la página (`OnDisappearing`): al volver hay que volver a abrir el archivo.
- Visor de texto plano (Fase 2): sin resaltado de sintaxis; archivos >2 MB se rechazan con `TextReaderOpenErrorText`; CSV también es convertible a PDF, por lo que la detección prioriza CSV cuando hay alineación de columnas (texto libre de datos con comas puede clasificarse como CSV).
- DOC/XLS legacy (Fase 3): la distinción DOC vs XLS usa la **extensión** del archivo una vez confirmado el contenedor OLE por contenido; un `.doc` o `.xls` mal nombrado (extensión distinta) no se detectaría. La conversión a PDF es la misma que DOCX/XLSX (DocIO `FormatType.Doc` / XlsIO).

#### Problemas detectados en runtime (emulador Android, sept 2026)

- **PDF en blanco al volver a la página**: con las páginas registradas como **Singleton**, salir a cargar otro documento (`OnDisappearing` → `PdfViewer.UnloadDocument()` + `viewModel.Unload()`) y volver/reabrir dejaba el visor en blanco. Referencia: Syncfusion Feedback #59237 / Foro de Syncfusion #189392 (reutilizar una instancia de `SfPdfViewer` tras `UnloadDocument` no soporta cargar documentos posteriores). **Fix aplicado (build 0 errores)**: `PdfReaderPage` ahora es **Transient** (página y control `SfPdfViewer` nuevos por navegación; el VM ya era Transient y se resuelve en `OnNavigatedTo`). **Verificado en runtime**: el flujo abrir PDF → menú → reabrir PDF funciona correctamente.
- **Cancelación de la carga del PDF sin peligro**: verificado en runtime. No es un bug: el visor PDF funciona correctamente. El "cuelgue al cancelar el picker" observado antes en el emulador se debía a que el **emulador no tiene botón "volver"** para cancelar la carga; en **dispositivos físicos el botón volver del sistema cancela correctamente** el picker. Descartada la hipótesis de bug de MAUI (dotnet/maui #33706) y el fix propuesto de timeout en `FilePickerService`.

- BUILD REAL: 0 errores (400 warnings XamlC no bloqueantes); TEST REAL: 375/375 verdes (corrida local con los fixes de los issues 1 y 2, el export de la Pizarra a tamaño de lienzo y el logging de diagnóstico a archivo).
## 19. GUÍA de reconstrucción (build desde cero)

Repositorio real: D:\Repo\.NET\NavajaSuiza_.NET10 (sin tildes; git rev-parse y Test-Path OK - verificado §11.6-1).
Convenciones de archivos:
- Markdown planos en UTF-8. No usar oldString byte-exacto en líneas con acentos/CRLF (§11.5);
  preferir anexar secciones al final o verificar por el canal git (§10.3).
- Git: commits los hace el usuario (§11.2). No tocar Git, .env ni dependencias sin autorización (§10-14).

Prerrequisitos:
- .NET 10 SDK con workload MAUI: dotnet workload install maui-android maui-windows
- VS Community 2026 con cargas de trabajo .NET MAUI (Android + Windows)
- Android SDK (API 35+ / JDK 17+) administrado por VS.

Restaurar:
  dotnet restore NavajaSuiza_.NET10/NavajaSuiza_.NET10.csproj

Build (Android Debug):
  dotnet build NavajaSuiza_.NET10/NavajaSuiza_.NET10.csproj -f net10.0-android -c Debug

Suite de tests (esperado: 383 superados / 0 fallos):
  dotnet run --project NavajaSuiza.Test/NavajaSuiza.Test.csproj
La suite usa xUnit.net v3 (4.0.1) con runner **in-process**: el proyecto de tests es un
ejecutable y no requiere `dotnet test`. `dotnet test` ya no es compatible: el SDK de .NET 10
rechaza el target de VSTest con Microsoft.Testing.Platform
("Testing with VSTest target is no longer supported"). El CI ejecuta el mismo `dotnet run`.
xUnit v3 trae analyzers propios: `xUnit1051` pide pasar `TestContext.Current.CancellationToken`
a los tests que esperan un `CancellationToken`. Resuelto en
`StopwatchServiceTests.cs`: ahora pasa `TestContext.Current.CancellationToken` (0 avisos del analyzer).

Release Android: el csproj fija `AndroidPackageFormat=apk`, así que el Release genera APK por defecto.
  dotnet clean NavajaSuiza_.NET10/NavajaSuiza_.NET10.csproj -f net10.0-android -c Release
  dotnet build NavajaSuiza_.NET10/NavajaSuiza_.NET10.csproj -f net10.0-android -c Release
Para el AAB de Google Play, agregar -p:AndroidPackageFormat=aab al comando anterior.
  Ante "Error de proceso de archivado" (lista de errores vacía): limpiar obj/bin y reconstruir;
  no conservar builds previos con encoding dañado (§24).
Licencia Syncfusion: se inyecta con la variable de entorno SYNC_FUSION_LICENSE_KEY antes del build
  (detalles en §18.4); nunca va hardcodeada ni versionada.

Release Windows:
  dotnet build NavajaSuiza_.NET10/NavajaSuiza_.NET10.csproj -f net10.0-windows10.0.19041.0 -c Release

Prueba en dispositivos físicos: instalar APK/MSIX, validar Visor de PDF (§18.4) y herramientas conservadas.
Cuidado §16: no eliminar datos compartidos; aislamiento en tests.

Nota de estado (§15.2): la sección §18.4 quedó deduplicada en esta fase (una sola ocurrencia; antes figuraba duplicada 4 veces).

---

## 20. Códigos 2FA (TOTP)

Feature accesible desde Menú → Códigos 2FA (`TotpPage`), en desarrollo.

- **Motor**: `TotpService` (RFC 6238 sobre HOTP RFC 4226) con HMAC-SHA1/256/512, truncado dinámico y `SecondsRemaining`; `Base32` (RFC 4648) sin dependencias. Validado con los vectores oficiales de ambos RFC.
- **Modelo**: `TotpAccount` (emisor, cuenta, secreto Base32, algoritmo, dígitos, periodo) y `TotpAlgorithm`.
- **Almacenamiento**: `ISecureStorageService`/`SecureStorageService` (`SecureStorage`, Keystore en Android); `TotpAccountRepository` guarda la lista como JSON bajo `totp_accounts`. Un JSON corrupto lanza excepción en vez de pisarse con vacío.
- **Deduplicación**: `AddAsync` devuelve `false` si ya existe una cuenta con el mismo secreto.
- **UI**: `TotpViewModel`/`TotpAccountItem` (lista con código y cuenta atrás por segundo, refresco con `PeriodicTimer` + `SynchronizationContext`, recargas serializadas con `SemaphoreSlim`); `TotpPage` (lista y botón +) y `TotpEditorPage`/`TotpEditorViewModel` (alta con vista previa del código).
- **Importación**: `OtpauthUri.TryParse` lee `otpauth://totp/...`; `MainActivity` registra el esquema `otpauth` para que un QR escaneado con la cámara abra la cuenta.
- **Pendiente**: escáner QR dentro de la app (requiere una librería de códigos de barras) y respaldo cifrado (exportar/importar).
- **Tests**: vectores RFC de TOTP y Base32, `OtpauthUri`, repositorio, `TotpViewModel` y `TotpEditorViewModel`.
