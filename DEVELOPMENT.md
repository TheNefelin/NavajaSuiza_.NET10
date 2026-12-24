# Desarrollo

> Decisiones y estado vigentes, sin diario. Presupuesto 4.500/6.000.

## Mapa del proyecto

| Área | Dónde mirar | Cuándo |
|---|---|---|
| TOTP, respaldo, PIN | `Core/Services/`, `Core/Interfaces/` | Lógica/cifrado |
| ViewModels | `Core/ViewModels/Totp*.cs`, `PinSetupViewModel.cs`, `ViewerViewModel.cs` | Flujos |
| UI y bloqueo | `NavajaSuiza_.NET10/Pages/`, `PinLockView.xaml` | Pantallas |
| Biometría, Play, DI | `Services/Implementations/`, `Platforms/Android/Services/`, `MauiProgram.cs` | Factores, DI |
| Textos y guía | `Resources/Languages/AppResources*.resx`, `Resources/Raw/guide/USER_GUIDE.*.md` | i18n/manual |
| Tests / paquetes | `NavajaSuiza.Test/`, `Directory.Packages.props` | Verificar/deps |

## Arquitectura

Core: lógica y ViewModels testeables. MAUI: páginas, servicios de plataforma y DI. `App.xaml.cs` bloquea la sesión en `Window.Stopped`.

## Decisiones técnicas

| Fecha | Estado | Decisión | Motivo / descartada |
|---|---|---|---|
| 2026-12-22 | Aceptado | TOTP RFC 6238 en Core; secretos en `SecureStorage` | Testeable, cifrado |
| 2026-12-22 | Aceptado | Respaldo JSON AES-GCM-256 + PBKDF2 reimportable | Restaurable / PDF, XML |
| 2026-12-22 | Aceptado | Refresco con `Dispatcher.StartTimer` en la página | Sin timers de fondo |
| 2026-12-23 | Aceptado | QR `BarcodeScanning.Native.Maui` 3.1.0 (ML Kit) | ZXing no abría cámara en A11 |
| 2026-12-23 | Aceptado | Un `LoadingComponent` (color/texto opcionales) | Sin `ActivityIndicator` sueltos |
| 2026-12-23 | Aceptado | `Xamarin.AndroidX.Biometric` 1.1.0.33 | Binding oficial / beta |
| 2026-12-23 | Aceptado | PIN PBKDF2-SHA256 + retraso persistido (30 s → 5 min → 30 min → 1 h) | Disuasión sin servidor |
| 2026-12-23 | Aceptado | Bloquear lectura/exportación, no alta ni escaneo QR | Amenaza: secretos guardados |
| 2026-12-23 | Aceptado | Exportar/Importar en la lista, con contraseña propia | Heredan el bloqueo |
| 2026-12-23 | Aceptado | `PinLockView` único (lista y Seguridad): solo factores activos | Cierra bypass |
| 2026-12-23 | Aceptado | Flag `app_lock_biometric_enabled`; activar exige huella | Evita activación en falso |
| 2026-12-23 | Aceptado | Updates `Xamarin.Google.Android.Play.App.Update` 2.1.0.21, listeners con `Activity` y confirmación antes de `CompleteUpdate` | Guía oficial / `Plugin.Maui.AppUpdate` |
| 2026-12-23 | Aceptado | Escáner: `ViewfinderMode`, marco, `TorchOn` y arranque por `CurrentZoomFactor` + reintento 2 s / margen 6 s | Sin evento "cámara lista" |

## Estado

- [x] 2FA: TOTP/Base32, `SecureStorage`, hub, lista, editor, respaldo cifrado, cámara/imagen y aviso QR no 2FA.
- [x] Seguridad: PIN progresivo, biometría, `PinLockView`, aviso rojo, bloqueo en segundo plano; Exportar/Importar bajo "Agregar cuenta"; manual y README.
- [x] Play updates: flexible + confirmación, `Window.Activated`, descarga pendiente, log; Ktx 1.7.0/1.9.1/2.0.3 (R8).
- [x] Escáner QR: linterna, encuadre y arranque heurístico; textos es/en/sv y guía.
- [x] Visor: caché SHA-256 (25 MB/7 días/LRU; 62 s → 0,3 s en A11) e `IsRendering` antes del stream; tests.
- [x] DEX AAB cumple Play feb 2027 (12,47 MB; 31,66 %/60,86 %/65,2 % ofuscación/optimización/reducción).
- Verificación: build Android 0 errores; suite 513/513 tests.

## Pendientes

- Probar en A11/S22: PIN, 3 fallos, huella, factores, lista/Seguridad, escáner y actualización desde versión Play anterior.
- Medir memoria (RSS anónimo + swap y bitmaps) antes de optimizar: umbrales Play desde 15 feb 2027.

## Deuda técnica

- PIN/huella es puerta de UI sobre `SecureStorage`: con root desbloqueado podrían leerse secretos. Mejora opcional: cifrar el repositorio con clave ligada al factor.

## Lecciones

- **Rutas**: `D:\Repo\.NET\NavajaSuiza_.NET10` (con `.NET`); Ktx y no Ktx deben coincidir (R8: `FragmentKt`).
- **Ciclo de vida**: carga en `OnNavigatedTo`/`OnAppearing` con guard; re-comprueba el bloqueo al volver.
- **Bindings**: `IsVisible` con `FallbackValue=False`; `DataTemplate` con `x:DataType`.
- **Hilos**: `Dispatcher.StartTimer` en la página; detección de cámara al hilo UI.
- **Switch/Persistencia**: `Toggled` salta al actualizar el binding; relee tras escribir; `SecureStorage` se borra al reinstalar.
- **Verificación**: build + tests no equivalen a "funciona en dispositivo".
- **Render/cámara**: `IsRendering` antes de `DocumentStream`; `CurrentZoomFactor` confirma la cámara, no un temporizador fijo.
