# NavajaSuiza .NET10

Navaja suiza digital - app multiplataforma (.NET MAUI) con herramientas de uso diario: linterna, luz de pantalla, afinador de instrumentos, metrónomo, brújula y más.

[Navaja Suiza App](https://play.google.com/store/apps/details?id=com.nefelin.navajasuiza)

<!-- MANUAL:INICIO - generado por .github/scripts/sync-manual.py, no editar a mano -->

## Manual de usuario — Navaja Suiza

Bienvenido a la Navaja Suiza. Este manual te explica, paso a paso, cómo usar cada herramienta de la aplicación.

> Este manual es un documento vivo: se actualiza a medida que la aplicación suma funciones.

---

### Contenido

1. Pizarra
2. Afinador
3. Metrónomo
4. Cronómetro
5. Linterna
6. Brújula
7. Notas
8. Lector de documentos
9. Códigos 2FA
10. Estado del dispositivo

---

### 1. Pizarra

La pizarra te permite dibujar a mano alzada sobre una superficie blanca y guardar tu dibujo como imagen.

| | |
|---|---|
| ![Pizarra](NavajaSuiza_.NET10/Resources/Raw/guide/board_01.jpg) | ![Pizarra](NavajaSuiza_.NET10/Resources/Raw/guide/board_02.jpg) |

#### Cómo se usa

- Abre el menú ☰ (junto al control de grosor) para elegir la acción:
  - **Lápiz**: vuelve a dibujar.
  - **Texto**: agrega texto tocando el lienzo.
  - **Colores**: elige el color del trazo.
  - **Deshacer**: quita el último trazo o texto.
  - **Limpiar**: borra toda la pizarra.
  - **Guardar**: exporta el dibujo como imagen.
  - **Tablero**: cambia el fondo (claro/oscuro).
- Dibuja arrastrando el dedo sobre la superficie blanca.
- Ajusta el grosor del trazo con el control deslizante.

#### Consejos

- El grosor del trazo se ajusta con el control deslizante, junto a la etiqueta de grosor.
- La pizarra se adapta al tema claro y oscuro de la aplicación.
- Si cambias el color del fondo, el lápiz ajusta su contraste automáticamente para que siempre se vea.

---

### 2. Afinador

El afinador te permite reproducir las notas de varios instrumentos para afinar el tuyo de oído. Están disponibles:

- Guitarra y guitarra criolla (nylon).
- Guitarra steel (acero).
- Bajo.
- Ukelele.
- Violín.
- Charango.

| | |
|---|---|
| ![Afinador](NavajaSuiza_.NET10/Resources/Raw/guide/tuner_01.jpg) | ![Afinador](NavajaSuiza_.NET10/Resources/Raw/guide/tuner_02.jpg) |

#### Cómo se usa

1. Elige el instrumento desde la lista.
2. Toca la cuerda que quieras escuchar: suena la nota de referencia.
3. Ajusta tu instrumento hasta que el sonido coincida con el de la cuerda.

#### Notas de referencia por instrumento

| Instrumento | Notas (de grave a agudo) |
|---|---|
| Guitarra nylon | E2 · A2 · D3 · G3 · B3 · E4 |
| Guitarra steel | E2 · A2 · D3 · G3 · B3 · E4 |
| Bajo | E1 · A1 · D2 · G2 |
| Ukelele | G4 · C4 · E4 · A4 |
| Violín | G3 · D4 · A4 · E5 |
| Charango | G4 · C5 · E5 · E4 · A4 · E5 |

#### Consejos

- Usa un lugar silencioso para escuchar bien la nota.
- En el charango algunas cuerdas son dobles (x2): reproducen la misma nota dos veces.

#### Afinador analógico (por micrófono)

Además del afinador de referencia, la app incluye un afinador que **escucha** tu instrumento con el micrófono y detecta la nota que está sonando.

| | |
|---|---|
| ![Afinador analógico](NavajaSuiza_.NET10/Resources/Raw/guide/tuner_analog_01.jpg) | ![Afinador analógico](NavajaSuiza_.NET10/Resources/Raw/guide/tuner_analog_02.jpg) |

##### Cómo se usa

1. Entra a **Afinador analógico** desde el menú principal.
2. Acepta el permiso de micrófono cuando lo pida.
3. Toca una cuerda y deja que suene.
4. Lee la nota detectada y la aguja: verde si está afinada (±5 cents), naranja si está cerca (±15) y rojo si está lejos.
5. Gira la clavija hasta que la aguja quede centrada.

##### Consejos

- El audio se procesa en el dispositivo: no se guarda ni se envía.
- Si no detecta el instrumento, toca más fuerte o acércate al micrófono.
- Ajusta la **sensibilidad** con las flechas ‹ › si no detecta notas suaves (−40 dBFS recomendado; más negativo = más sensible).
- La nota se muestra con su octava (por ejemplo E2, A2, G3).

---

### 3. Metrónomo

El metrónomo te ayuda a mantener un ritmo constante mientras estudias o tocas.

| | |
|---|---|
| ![Metrónomo](NavajaSuiza_.NET10/Resources/Raw/guide/metronome_01.jpg) | ![Metrónomo](NavajaSuiza_.NET10/Resources/Raw/guide/metronome_02.jpg) |

#### Cómo se usa

1. Ajusta la velocidad con el slider de BPM o con las flechas ‹ › junto al número (de 1 en 1); tocar el número permite escribir un BPM exacto.
2. Elige el compás con las flechas del carrusel: 2/4, 3/4, 4/4, 5/4, 6/8, 7/8, 9/8, 11/8 o 12/8.
3. Toca **Play** para comenzar y **Stop** para detenerlo.

#### Consejos

- Comienza lento (60–80 BPM) y aumenta la velocidad de a poco.
- En los compases con acento (por ejemplo 4/4), el primer pulso suena más marcado.

---

### 4. Cronómetro

El cronómetro mide tiempos con vueltas (laps), ideal para entrenamientos o mediciones de precisión.

| | |
|---|---|
| ![Cronómetro](NavajaSuiza_.NET10/Resources/Raw/guide/stopwatch_01.jpg) | ![Cronómetro](NavajaSuiza_.NET10/Resources/Raw/guide/stopwatch_02.jpg) |

#### Cómo se usa

- Toca el botón de **play** para comenzar a medir.
- Mientras corre, el mismo botón de play registra una **vuelta** (muestra tiempo acumulado y parcial).
- Toca el botón de **stop** para pausar.
- Toca el botón de **stop** por segunda vez (cuando está detenido) para resetear: vuelve a cero y borra las vueltas.

#### Consejos

- Las vueltas se muestran en la lista de la parte de abajo, de la más reciente a la más antigua.
- El cronómetro guarda el estado mientras vuelvas a entrar a la herramienta en la misma sesión.

---

### 5. Linterna

La linterna convierte la cámara del teléfono en una fuente de luz y además incluye luz de pantalla y señales de emergencia en código Morse.

| | |
|---|---|
| ![Linterna](NavajaSuiza_.NET10/Resources/Raw/guide/flashlight_01.jpg) | ![Linterna](NavajaSuiza_.NET10/Resources/Raw/guide/flashlight_02.jpg) |

#### Cómo se usa

- Toca el botón de **flash** para encender o apagar la luz de la cámara.
- Toca **luz de pantalla** para usar la pantalla blanca como luz (ideal para lectura).
- Usa **SOS** para emitir la señal de socorro SOS en Morse.
- Usa **HELP** para emitir la señal de ayuda HELP en Morse.

#### Consejos

- Apaga la luz de pantalla al salir: la app restaura el brillo original de tu dispositivo.
- Las señales Morse se reproducen con la luz del flash; toca el mismo botón para detenerlas.

---

### 6. Brújula

La brújula te indica el norte magnético y el ángulo exacto en grados, con lecturas suavizadas para mayor estabilidad.

| | |
|---|---|
| ![Brújula](NavajaSuiza_.NET10/Resources/Raw/guide/compass_01.jpg) | ![Brújula](NavajaSuiza_.NET10/Resources/Raw/guide/compass_02.jpg) |

#### Cómo se usa

- Mantén el teléfono en horizontal: la aguja indica el norte y el ángulo se muestra en grados.
- La dirección se muestra en texto (N, NE, E, SE, S, SO, O, NO).
- El indicador de inclinación te avisa cuándo el teléfono no está plano.
- Toca **Mi ubicación** para ver dónde estás: la app pide permiso de ubicación y muestra latitud, longitud, altitud y precisión aproximada.

#### Calibración

- Toca **Calibrar** y mueve el dispositivo en forma de 8 en el aire mientras la app mide.
- La calibración toma unos segundos y mejora la precisión de la lectura.

#### Ubicación

- La posición se lee **solo cuando pulsas el botón**: la app no rastrea tu ubicación en segundo plano.
- Las coordenadas se muestran en grados y minutos decimales con el hemisferio, por ejemplo `S 47° 23.434'`.
- La precisión se indica como `≈8 m`, es decir, el radio probable del error, no un intervalo.
- Si la altitud o la precisión no están disponibles, se muestra "no disponible".
- Puedes desactivar el sensor de ubicación con el interruptor de la parte superior; mientras esté apagado, el botón no hace nada.

---

### 7. Notas

La herramienta de notas te permite anotar ideas o cualquier texto y también crear **listas de tareas** con casillas. Todo queda ordenado y buscable.

| | |
|---|---|
| ![Notas](NavajaSuiza_.NET10/Resources/Raw/guide/notes_01.jpg) | ![Notas](NavajaSuiza_.NET10/Resources/Raw/guide/notes_02.jpg) |
| ![Notas](NavajaSuiza_.NET10/Resources/Raw/guide/notes_03.jpg) | ![Notas](NavajaSuiza_.NET10/Resources/Raw/guide/notes_04.jpg) |

#### Cómo se usa

- La pantalla muestra dos secciones: **Tareas** y **Notas**.
- Toca el botón **nueva nota** para crear una nota con título y contenido.
- Toca el botón **nueva tarea** para crear una lista de tareas: ponle un nombre a la lista y agrega los ítems con su casilla.
- Toca **guardar** para guardar o **atrás** para cancelar sin guardar.
- Toca una nota o una lista de tareas existente para editarla.
- En una lista de tareas, marca la casilla de cada ítem para completarlo; el cambio se guarda al instante.
- Usa la lupa para buscar por título o contenido (en las listas, también por el texto de sus ítems).
- Toca el botón de borrar (papelera) para eliminar una nota o una lista; la app te pide confirmación.
- Puedes agregar un **recordatorio** a una nota o a una lista de tareas: ábrela, activa el interruptor de *recordatorio* y elige la fecha y la hora. La app te avisará con una notificación en ese momento, aunque no esté abierta.
- El recordatorio se cancela automáticamente si borras la nota o la lista.

#### Consejos

- Las notas y las listas se ordenan de la más reciente a la más antigua.
- Si una nota no tiene título ni contenido, no se guarda.

---

### 8. Lector de documentos

El lector de documentos abre y muestra archivos de todo tipo sin salir de la app.

| | |
|---|---|
| ![Lector de documentos](NavajaSuiza_.NET10/Resources/Raw/guide/viewer_01.jpg) | ![Lector de documentos](NavajaSuiza_.NET10/Resources/Raw/guide/viewer_02.jpg) |

#### Formatos soportados

| Tipo | Descripción |
|---|---|
| PDF | Se muestra directamente. |
| DOCX / XLSX / DOC / XLS | Se convierten a PDF en segundo plano y se muestran. |
| CSV | Se detecta el delimitador (coma, punto y coma o tabulación) y se convierte. |
| Texto (.txt) | Se muestra como texto plano con su nombre de archivo. |

#### Cómo se usa

1. Entra a la pestaña **Visor**.
2. Toca la lupa **Abrir archivo** y elige el documento en el selector del sistema.
3. El documento se abre en la misma página (PDF, Excel convertido o texto).
4. También puedes abrirlo desde el explorador de archivos del dispositivo eligiendo **Navaja Suiza** en "Abrir con".

#### Consejos

- Los archivos de Office pasan por una conversión; aparece un indicador de progreso mientras se prepara.
- Los archivos de texto muy grandes no se abren (límite de tamaño para cuidar el rendimiento).

---

### 9. Códigos 2FA

Genera códigos de verificación de 6 dígitos (TOTP) para servicios que piden doble factor, como GitHub o Zoho. Todo ocurre **sin conexión**: los secretos se guardan cifrados en el dispositivo.

| | |
|---|---|
| ![2FA](NavajaSuiza_.NET10/Resources/Raw/guide/totp_01_menu.jpg) | ![2FA](NavajaSuiza_.NET10/Resources/Raw/guide/totp_02_scan.jpg) |
| ![2FA](NavajaSuiza_.NET10/Resources/Raw/guide/totp_03_editor.jpg) | ![2FA](NavajaSuiza_.NET10/Resources/Raw/guide/totp_04_list.jpg) |

#### Cómo se usa

1. Entra a **2FA** desde el menú.
2. Para agregar una cuenta:
   - **Agregar**: escribe el servicio, la cuenta y el secreto Base32.
   - **Escanear QR**: coloca el código dentro del marco; el botón **Linterna** ayuda con poca luz, o usa **Escanear desde imagen** con una captura.
3. En **Ver códigos** verás el código de cada cuenta y su cuenta atrás; se renueva cada 30 segundos. Debajo de la lista están **Agregar cuenta**, **Exportar** e **Importar**.
4. Usa **Modificar** para cambiar el servicio o la cuenta y **Eliminar** para quitarla.

#### Seguridad y bloqueo

- En **Acerca de → Seguridad** puedes crear un **PIN** (mínimo 4 dígitos) y, si tu teléfono tiene huella enrolada, activar **Habilitar biometría**. Al activar la biometría se te pide verificar la huella. Puedes usar PIN, biometría o ambos a la vez.
- Con algún factor activo, al entrar a **Ver códigos** o a **Seguridad** aparece la pantalla de bloqueo y muestra **solo** los métodos que activaste: PIN, huella o ambos. No se puede cambiar ni quitar el PIN ni desactivar la biometría sin desbloquear primero.
- Si no configuraste ningún factor, el menú de 2FA muestra un aviso en rojo y la lista ofrece **Continuar sin seguridad**: tus secretos quedan accesibles sin protección hasta que configures PIN y/o biometría.
- **Bloqueo progresivo**: tras fallar el PIN varias veces, el acceso se castiga 30 s, luego 5 min, 30 min y finalmente 1 h; el tiempo restante se muestra en pantalla y se conserva aunque cierres la app.
- Al cambiar desde la lista a **Visor** o **Acerca de**, los códigos se ocultan y vuelves al hub; al regresar a Menú, abre **Ver códigos** y se mostrará el aviso o el bloqueo según los factores configurados. Al pasar la app a segundo plano o cerrarla, se vuelve a bloquear.

#### Consejos

- Si vas a desinstalar la app o formatear el teléfono, **exporta un respaldo** (**Exportar**, dentro de Ver códigos) con contraseña: sin él perderás los secretos. **Importar** los restaura. La contraseña del respaldo es independiente del PIN y cifra el archivo JSON (AES-GCM-256 con PBKDF2).
- Guarda también los códigos de recuperación que te da cada servicio al activar el doble factor.
- Un código que no es de 2FA se avisa como tal y no se agrega.

---

### 10. Estado del dispositivo

El menú superior muestra dos indicadores con un punto de color: **batería** y **almacenamiento**. El punto resume el estado y el número a la derecha te da el valor exacto, así que el color nunca es la única información.

#### Qué significan los colores

| Color | Significado |
|---|---|
| Azul | Estado normal |
| Naranja | Estado de alerta |
| Rojo | Estado crítico |
| Gris | No se pudo leer el valor |

Un punto gris significa que el sistema no entregó la lectura. Si el teléfono lo mantiene en gris mucho tiempo, la app puede no tener permiso para esa información.

#### Batería

| Color | Porcentaje de carga |
|---|---|
| Azul | 60% o más |
| Naranja | Entre 31% y 59% |
| Rojo | 30% o menos |

#### Almacenamiento

| Color | Espacio libre |
|---|---|
| Azul | 5 GB o más |
| Naranja | Entre 2 GB y 5 GB |
| Rojo | Menos de 2 GB |

El almacenamiento se mide en GB libres, no en porcentaje.

Los valores se actualizan cada vez que abres el menú, así que no es un monitoreo en tiempo real.

#### Consejos

- El número mostrado es el espacio **disponible**, no el usado. Si necesitas el total, lo verás en los ajustes de tu teléfono.
- La capacidad que muestra el sistema (por ejemplo 128 GB) suele ser mayor que el espacio realmente utilizable, porque una parte se reserva para el sistema. Por eso los números de la app y los de los ajustes no siempre coinciden.

---

En **Acerca de** también está **Buscar actualización** (solo Android, si instalaste la app desde Google Play): la app comprueba si hay una versión nueva al abrirse y descarga la actualización en segundo plano sin interrumpirte; Google Play pedirá tu confirmación para instalarla.

---

*Fin del manual. ¿Necesitas ayuda con algo más? Usa la sección **Acerca de** para ver la versión de la app o contactar al desarrollador.*

<!-- MANUAL:FIN -->

## Dependencias

| Paquete | Versión |
|---------|---------|
| CommunityToolkit.Maui | 15.0.1 |
| CommunityToolkit.Maui.MediaElement | 10.0.0 |
| CommunityToolkit.Mvvm | 8.4.2 |
| Microsoft.Extensions.Logging.Abstractions | 10.0.12 |
| Microsoft.Extensions.Logging.Debug | 10.0.12 |
| Microsoft.Maui.Controls | 10.0.110 |
| SkiaSharp | 4.153.1 |
| sqlite-net-pcl | 1.11.285 |
| Syncfusion.Maui.Toolkit | 1.0.11 |
| Syncfusion.Maui.PdfViewer | 34.2.9 |
| Syncfusion.DocIORenderer.NET | 34.2.9 |
| Syncfusion.XlsIORenderer.NET | 34.2.9 |
| Syncfusion.Licensing | 34.2.9 |
| Markdig | 1.4.0 |

## Permisos Android (AndroidManifest)

- `CAMERA`
- `FLASHLIGHT`
- `ACCESS_COARSE_LOCATION` / `ACCESS_FINE_LOCATION` (posición bajo demanda de la brújula; se piden en runtime solo al pulsar "Mi ubicación")
- `POST_NOTIFICATIONS` (recordatorios de notas y listas de tareas)
- `WRITE_EXTERNAL_STORAGE` con `android:maxSdkVersion="28"` (solo para exportar la pizarra en Android API 21–28)

`ACCESS_NETWORK_STATE` lo re-inyectaba `CommunityToolkit.Maui.MediaElement` (ExoPlayer/androidx.media3) y ahora se elimina del manifest fusionado con `tools:node="remove"`. `BATTERY_STATS` no se declara y `INTERNET` no está presente en el manifest fusionado.

## Estructura

```
NavajaSuiza_.NET10.slnx
│
├── NavajaSuiza.Core/                    # Class Library (net10.0 puro, sin dependencias MAUI)
│   ├── Interfaces/                      # 27 interfaces
│   │   ├── IAppInfoService.cs
│   │   ├── ICompassPositionService.cs
│   │   ├── ICompassService.cs
│   │   ├── IDeviceDisplayService.cs
│   │   ├── IDeviceStatusService.cs
│   │   ├── IDeviceStatusSource.cs
│   │   ├── IDocumentPdfConverter.cs
│   │   ├── IFilePickerService.cs
│   │   ├── IFlashlightService.cs
│   │   ├── IFlashlightStateService.cs
│   │   ├── IAudioCaptureService.cs
│   │   ├── IPitchDetector.cs
│   │   ├── IInstrumentAudioService.cs
│   │   ├── ILanguageService.cs
│   │   ├── ILauncherService.cs
│   │   ├── IMarkdownToHtmlConverter.cs
│   │   ├── IMetronomePlayer.cs
│   │   ├── IMetronomeService.cs
│   │   ├── IMorseSignalService.cs
│   │   ├── INavigationService.cs
│   │   ├── INotesRepository.cs
│   │   ├── ITaskGroupsRepository.cs
│   │   ├── IOrientationService.cs
│   │   ├── IBoardImageExporter.cs
│   │   ├── IScreenBrightnessService.cs
│   │   ├── IStopwatchService.cs
│   │   ├── IThemeService.cs
│   │   └── ITimeSource.cs
│   ├── Models/
│   │   ├── SupportedLanguages.cs
│   │   ├── InstrumentStringData.cs
│   │   ├── BoardStroke.cs
│   │   ├── BoardText.cs
│   │   ├── BoardDefaults.cs
│   │   ├── StopwatchLap.cs
│   │   ├── StatusLevel.cs
│   │   ├── PositionReading.cs
│   │   ├── DocumentType.cs
│   │   ├── MorseSignalSequence.cs
│   │   ├── NoteInfo.cs
│   │   ├── PitchResult.cs
│   │   ├── TuningState.cs
│   │   ├── Note.cs
│   │   ├── TaskGroup.cs
│   │   ├── TaskItem.cs
│   │   └── TaskImportance.cs
│   ├── Services/
│   │   ├── FlashlightStateService.cs
│   │   ├── DeviceStatusService.cs
│   │   ├── MetronomeClick.cs
│   │   ├── MetronomeEngine.cs
│   │   ├── MetronomeSampleClock.cs
│   │   ├── MetronomeScheduler.cs
│   │   ├── MetronomeTempo.cs
│   │   ├── StopwatchService.cs
│   │   ├── MarkdownToHtmlConverter.cs
│   │   ├── MorseSignalService.cs
│   │   ├── DocumentTypeDetector.cs
│   │   ├── Fft.cs
│   │   ├── NoteMapper.cs
│   │   ├── PitchSmoother.cs
│   │   ├── YinPitchDetector.cs
│   │   └── FileLoggerProvider.cs
│   ├── ViewModels/                       # 30 archivos (testables, sin dependencias MAUI)
│   │   ├── BaseViewModel.cs
│   │   ├── AboutViewModel.cs
│   │   ├── CompassViewModel.cs
│   │   ├── FlashlightViewModel.cs
│   │   ├── MicTunerViewModel.cs
│   │   ├── GuideViewModel.cs
│   │   ├── MenuViewModel.cs
│   │   ├── MetronomeViewModel.cs
│   │   ├── NoteEditorViewModel.cs
│   │   ├── NotesViewModel.cs
│   │   ├── NotesListItem.cs
│   │   ├── NoteListItem.cs
│   │   ├── TaskGroupListItem.cs
│   │   ├── TaskItemListItem.cs
│   │   ├── NotesSection.cs
│   │   ├── TaskEditorViewModel.cs
│   │   ├── ViewerViewModel.cs
│   │   ├── TextReaderViewModel.cs
│   │   ├── BoardViewModel.cs
│   │   ├── ScreenLightViewModel.cs
│   │   ├── StopwatchViewModel.cs
│   │   ├── TunerViewModel.cs
│   │   ├── InstrumentViewModelBase.cs
│   │   ├── InstrumentBassViewModel.cs
│   │   ├── InstrumentCharangoViewModel.cs
│   │   ├── InstrumentNylonViewModel.cs
│   │   ├── InstrumentSteelViewModel.cs
│   │   ├── InstrumentUkuleleViewModel.cs
│   │   └── InstrumentViolinViewModel.cs
│   └── AppConstants.cs
│
├── NavajaSuiza_.NET10/                  # Proyecto MAUI
│   ├── Pages/
│   │   ├── Components/
│   │   │   ├── InstrumentBody.xaml/cs
│   │   │   ├── InstrumentStringComponent.xaml/cs
│   │   │   ├── LoadingComponent.xaml/cs
│   │   │   ├── TunerGaugeView.cs
│   │   │   └── TunerPalette.cs
│   │   └── *.xaml/cs
│   ├── Components/                       # StrokeDrawable.cs (IDrawable de la pizarra)
│   ├── Diagnostics/                      # DiagnosticsPaths.cs (ruta del log de diagnóstico)
│   ├── ViewModels/                       # Vacío — todas las VMs están en Core
│   ├── Services/
│   │   └── Implementations/             # 27 implementaciones (APIs de plataforma + repos de datos)
│   │       ├── AppInfoService.cs
│   │       ├── AudioTrackMetronomePlayer.cs
│   │       ├── CompassPositionService.cs
│   │       ├── CompassSensorService.cs
│   │       ├── DeviceDisplayService.cs
│   │       ├── PlatformDeviceStatusSource.cs
│   │       ├── DocumentPdfConverter.cs
│   │       ├── FilePickerService.cs
│   │       ├── FlashlightService.cs
│   │       ├── AudioRecordCaptureService.cs
│   │       ├── InstrumentAudioService.cs
│   │       ├── LanguageService.cs
│   │       ├── LauncherService.cs
│   │       ├── MediaElementMetronomePlayer.cs
│   │       ├── MetronomeService.cs
│   │       ├── NavigationService.cs
│   │       ├── NoteEntity.cs
│   │       ├── NotesDatabase.cs
│   │       ├── OrientationSensorService.cs
│   │       ├── BoardImageExporter.cs
│   │       ├── RealtimeTimeSource.cs
│   │       ├── ScreenBrightnessService.cs
│   │       ├── SqliteNotesRepository.cs
│   │       ├── SqliteTaskGroupsRepository.cs
│   │       ├── TaskGroupEntity.cs
│   │       ├── TaskItemEntity.cs
│   │       └── ThemeService.cs
│   ├── Converters/
│   ├── Selectors/                        # NotesItemTemplateSelector.cs
│   ├── Extensions/
│   ├── Resources/
│   │   ├── Languages/
│   │   │   ├── AppResources.resx       # Default (es-CL)
│   │   │   ├── AppResources.en.resx    # Inglés
│   │   │   └── AppResources.sv.resx    # Sueco
│   │   ├── Raw/
│   │   │   ├── Audio/                   # Assets de audio WAV (32 archivos)
│   │   │   └── guide/                   # Guía del usuario (USER_GUIDE.{es,en,sv}.md + imágenes)
│   │   └── Styles/
│   ├── Platforms/
│   ├── App.xaml/cs
│   ├── AppShell.xaml/cs
│   └── MauiProgram.cs
│
├── NavajaSuiza.Test/                    # Proyecto de tests (net10.0 puro)
│   ├── AboutViewModelTests.cs
│   ├── AppConstantsTests.cs
│   ├── BaseViewModelTests.cs
│   ├── CompassViewModelTests.cs
│   ├── DocumentTypeDetectorTests.cs
│   ├── FileLoggerProviderTests.cs
│   ├── FlashlightStateServiceTests.cs
│   ├── FlashlightViewModelTests.cs
│   ├── MicTunerViewModelTests.cs
│   ├── PitchDetectionTests.cs
│   ├── InstrumentStringDataTests.cs
│   ├── InstrumentViewModelTests.cs
│   ├── MarkdownToHtmlConverterTests.cs
│   ├── MenuViewModelTests.cs
│   ├── MetronomeClickTests.cs
│   ├── MetronomeEngineTests.cs
│   ├── MetronomeSampleClockTests.cs
│   ├── MetronomeSchedulerTests.cs
│   ├── MetronomeTempoTests.cs
│   ├── MetronomeViewModelTests.cs
│   ├── MorseSignalSequenceTests.cs
│   ├── MorseSignalServiceTests.cs
│   ├── NoteEditorViewModelTests.cs
│   ├── NotesViewModelTests.cs
│   ├── TaskEditorViewModelTests.cs
│   ├── TaskItemListItemTests.cs
│   ├── ViewerViewModelTests.cs
│   ├── BoardViewModelTests.cs
│   ├── ScreenLightViewModelTests.cs
│   ├── StopwatchServiceTests.cs
│   ├── StopwatchViewModelTests.cs
│   ├── DeviceStatusServiceTests.cs
│   └── TunerViewModelTests.cs
│
├── .editorconfig                        # Convenciones de código
└── .github/workflows/build.yml          # CI/CD: build + test en push/PR
```

## Release App

> **Antes de publicar**: registra tu clave de licencia Syncfusion (**Community License**, gratuita y definitiva; la *trial* dura 30 días y genera aviso en el visor de PDF — confirma el tipo en tu panel de cuentas de Syncfusion antes de publicar). La clave se configura **una sola vez** como variable de entorno de Windows: Inicio → "Variables de entorno" → **Nueva** en *Variables de usuario* → nombre `SYNC_FUSION_LICENSE_KEY`, valor la clave → reiniciar Visual Studio. En build se inyecta como `AssemblyMetadata` desde esa variable o con `-p:SyncfusionLicenseKey=...`; **nunca se versiona en el repositorio**. Sin clave configurada, el proyecto compila igual (sin registro).

### AAB (Google Play)

Google Play **no acepta APK**, requiere un **App Bundle (.aab)** firmado. El `.csproj` fija `AndroidPackageFormat=apk` en Release, así que el `.aab` se genera compilando con `-p:AndroidPackageFormat=aab` (ver sección APK más abajo).

1. Cambiar configuración de **Debug** a **Release**
2. Click derecho al proyecto `NavajaSuiza_.NET10` → **Archive**
3. Seleccionar **Signing** (usar el keystore de producción, guardarlo de forma permanente y con backup: perderlo impide actualizar la app)
4. Subir el `.aab` generado a **Play Console**. Play App Signing firma el APK final; el keystore es la *upload key*

> El keystore (`.keystore`, `.jks`, `.p12`) está excluido del repo vía `.gitignore`. Guárdalo **fuera** del repositorio y respáldalo de forma segura.

> **Regla**: el keystore del APK de prueba debe ser el **mismo** que el del AAB final; si cambias de firma, Play rechaza la actualización.

> **Dónde NO configurar la firma**: en *Properties → Android Signing* (Android Firma de Paquete) las contraseñas quedan en el `.csproj`, que **se versiona en GitHub**. Usar el flujo **Archive → Ad Hoc** (perfil de firma fuera del proyecto) o las properties por línea de comandos/CI.

> **El diálogo Ad Hoc no lleva la clave Syncfusion**: ahí solo van los datos del keystore (alias, contraseña, archivo). La licencia va en la variable `SYNC_FUSION_LICENSE_KEY` (ver arriba).

> El Release genera **APK por defecto** (el `.csproj` fija `AndroidPackageFormat=apk`); para el `.aab` de Play usar `-p:AndroidPackageFormat=aab`. El APK Release es **multirarquitectura** (fat APK): incluye `arm64-v8a`, `armeabi-v7a` (32-bit) y `x86_64` gracias a los `RuntimeIdentifiers` del `.csproj`.

> Si no tienes keystore, créalo con `keytool -genkey -v -keystore filename.keystore -alias alias -keyalg RSA -keysize 2048 -validity 10000` (requiere un JDK en la máquina), o desde el wizard de **Archive** de Visual Studio (Tools → Android → Archive → "+" en Signing).

### Cuenta y proceso en Google Play Console (a grandes rasgos)

Antes de subir el `.aab`, la app debe existir en **Play Console** y cumplir el trámite de alta. Resumen del recorrido (los detalles exactos de cada formulario cambian según la región y la cuenta):

1. **Crear la cuenta de desarrollador** en [play.google.com/console](https://play.google.com/console):
   - Se elige tipo **"Tú"** (personal) u **"Organización"** (empresa verificada).
   - Se proporcionan nombre legal, dirección y sitio web; se vincula un **perfil de pagos** de Google.
   - Se paga la **cuota única de USD 25**.
   - La **Cuenta de Google propietaria no se puede cambiar** después (se puede invitar a otros usuarios, y actualizar el tipo de cuenta más adelante si se constituye una empresa).
2. **Crear la app**: nombre, idioma por defecto, tipo (App/Juego) y si es gratis o de pago. Se aceptan las declaraciones de **Políticas del programa**, **Play App Signing** (obligatorio para AAB) y **leyes de exportación de EE. UU.**
3. **Configurar la app** (bloqueante antes de publicar):
   - **Ficha de Play Store**: nombre, descripción breve y completa, ícono 512×512, gráfico de funciones 1024×500 y 2–8 capturas de teléfono (proporción 16:9 o 9:16).
   - **Contenido de la app**: clasificación de edad (IARC), anuncios, público objetivo, y si es gubernamental, de salud o con funciones financieras.
   - **Seguridad de los datos (Data Safety)**: se declara qué datos se recopilan/comparten (esta app: **ninguno**, todo local) + URL de la política de privacidad.
4. **Subir una versión**: en **Prueba y lanza** se crea una versión (cerrada o de producción) y se sube el `.aab` firmado con sus notas de versión.

> **Prueba cerrada obligatoria (cuentas personales nuevas)**: para poder publicar en producción, Google exige ejecutar una **prueba cerrada de al menos 14 días con un mínimo de 12 verificadores** que acepten participar. Se sube el mismo `.aab` a la pista *Prueba cerrada*, se agregan los correos de los verificadores y se comparte el **link de participación** (ellos aceptan e instalan desde Play). Cumplido el plazo, se **solicita acceso a producción**.

> **Inicio de sesión**: "Google Cloud" es otro producto (servicios cloud) y **no** es donde se publica la app; todo el trámite ocurre en **Play Console**.

> **Privacidad de los datos**: si la cuenta es personal y **no** se declara que se ganan dinero, Google **no muestra públicamente** la dirección legal del desarrollador.

### APK (Android)

> Probar en dispositivo real con **Archive → Distribuir → Ad Hoc** (selecciona el keystore en el diálogo). Evitar *Properties → Android Signing*: escribe contraseñas en el `.csproj` versionado.

1. Cambiar configuración de **Debug** a **Release**
2. Click derecho al proyecto `NavajaSuiza_.NET10` → **Archive**
3. Esperar la compilación → **Distribuir → Ad Hoc**
4. Seleccionar/crear el keystore (mismo que se usará para el AAB final)
5. Instalar el APK en el dispositivo, o compilar por CLI:
   - Con la configuración actual del `.csproj`, el Release genera el APK firmado en:
   ```
   bin/Release/net10.0-android/com.nefelin.navajasuiza-Signed.apk
   ```
   - Para el AAB de Play, compilar con `-p:AndroidPackageFormat=aab`:
   ```
   bin/Release/net10.0-android/com.nefelin.navajasuiza.aab
   ```

### Windows

1. Cambiar a **Release**
2. Build → Clean Solution → Rebuild Solution
3. El ejecutable se genera en:
   ```
   bin/Release/net10.0-windows10.0.19041.0/win-x64/
   ```

## Languages

### Archivos de recursos
- `Resources/Languages/AppResources.resx` — Default (es-CL)
- `Resources/Languages/AppResources.en.resx` — Inglés
- `Resources/Languages/AppResources.sv.resx` — Sueco

### Uso en XAML
```xml
xmlns:extensions="clr-namespace:NavajaSuiza_.NET10.Extensions"

Title="{extensions:Translate MenuText}"
```

### Uso en C#
```csharp
var selectLanguage = LocalizationResourceManager.Instance["SelectLanguageText"].ToString();
var cancelText = LocalizationResourceManager.Instance["CancelText"]?.ToString();
```

## CI/CD

GitHub Actions workflow en `.github/workflows/build.yml`:
- Ejecuta en push y PR a `master`, ignorando cambios en `README.md` (`paths-ignore`)
- Step: `dotnet run --project NavajaSuiza.Test/NavajaSuiza.Test.csproj --configuration Release` (restaura y compila `Core` + `Test`; **no** compila la app MAUI). La suite usa xUnit.net v3 con runner in-process; `dotnet test` no es compatible con el SDK de .NET 10

## Convenciones de código

`.editorconfig` en raíz del repo con reglas de naming, formato y suppressions de analyzers.

## Licencia

Este proyecto se distribuye bajo la **Licencia MIT** (ver `LICENSE.txt`).

> **Aviso sobre componentes de terceros:** este proyecto utiliza componentes de [Syncfusion](https://www.syncfusion.com) (`Syncfusion.DocIORenderer.NET`, `Syncfusion.XlsIORenderer.NET`, `Syncfusion.Maui.PdfViewer`, `Syncfusion.Maui.Toolkit`), que **no están cubiertos por la licencia MIT** de este repositorio. Los componentes Syncfusion se usan bajo su licencia correspondiente y siguen sujetos a los términos y condiciones de Syncfusion. No redistribuyas los binarios de Syncfusion fuera de los términos permitidos por su licencia.
