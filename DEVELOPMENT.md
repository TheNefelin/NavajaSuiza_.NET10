# Desarrollo

> Decisiones y estado vigentes, sin diario. Presupuesto 4.500/6.000.

## Mapa

TOTP/PIN → `NavajaSuiza.Core/Services/`, `NavajaSuiza.Core/Interfaces/`, `NavajaSuiza.Core/ViewModels/`; UI/bloqueo → `NavajaSuiza_.NET10/Pages/`, `NavajaSuiza_.NET10/Pages/Components/PinLockView.xaml`; biometría/DI → `NavajaSuiza_.NET10/Services/Implementations/`, `NavajaSuiza_.NET10/MauiProgram.cs`; textos/guía → `NavajaSuiza_.NET10/Resources/`; tests → `NavajaSuiza.Test/`.

## Decisiones técnicas

| Fecha | Estado | Decisión | Motivo / descartada |
|---|---|---|---|
| 2026-12-22 | Aceptado | TOTP RFC 6238 en Core; secretos en `SecureStorage` | Testeable, cifrado |
| 2026-12-22 | Aceptado | Respaldo JSON AES-GCM-256 + PBKDF2 reimportable | Restaurable / PDF, XML |
| 2026-12-22 | Aceptado | Refresco con `Dispatcher.StartTimer` en la página | Sin timers de fondo |
| 2026-12-23 | Aceptado | QR `BarcodeScanning.Native.Maui` 3.1.0 (ML Kit) | ZXing no abría cámara en A11 |
| 2026-12-23 | Aceptado | Un `LoadingComponent` (color/texto opcionales) | Sin `ActivityIndicator` sueltos |
| 2026-12-23 | Aceptado | `Xamarin.AndroidX.Biometric` 1.1.0.33 | Binding oficial / beta |
| 2026-12-23 | Aceptado | PIN PBKDF2-SHA256 + retraso persistido (30 s → 5 min, 30 min, 1 h) | Disuasión sin servidor |
| 2026-12-23 | Aceptado | Bloquear lectura/exportación, no alta ni escaneo QR | Amenaza: secretos guardados |
| 2026-12-23 | Aceptado | Exportar/Importar en la lista, con contraseña propia | Heredan el bloqueo |
| 2026-12-23 | Aceptado | `PinLockView` único (lista y Seguridad): solo factores activos | Cierra bypass |
| 2026-12-23 | Aceptado | Flag `app_lock_biometric_enabled`; se habilita si hay hardware y enrolamiento, el prompt se solicita al desbloquear | Persistencia independiente del cifrado |
| 2026-12-23 | Aceptado | Updates `Xamarin.Google.Android.Play.App.Update` 2.1.0.21, listeners con `Activity` y confirmación antes de `CompleteUpdate` | Guía oficial / `Plugin.Maui.AppUpdate` |
| 2026-12-23 | Aceptado | Escáner: `ViewfinderMode`, marco, `TorchOn` y arranque por `CurrentZoomFactor` + reintento 2 s / margen 6 s | Sin evento "cámara lista" |
| 2026-12-23 | Aceptado | Secretos TOTP en `SecureStorage`; PIN y biometría son solo controles de acceso | Los factores no cifran ni derivan claves de datos |
| 2026-12-23 | Aceptado | Migrar `v2.` heredado tras recuperar y validar su clave; almacenar JSON en `SecureStorage` antes de borrar envolturas | Compatibilidad sin perder secretos existentes |

## Estado

- [x] 2FA: TOTP/Base32, `SecureStorage`, lista/hub/editor, respaldo cifrado, importación/exportación y QR/cámara.
- [x] Seguridad: PIN con retraso progresivo, prompt biométrico independiente, `PinLockView` y bloqueo al salir de la lista/segundo plano.
- [x] Play updates flexibles; escáner QR; visor con caché; AAB dentro de los requisitos Play feb 2027 (12,47 MB).
- [x] Secretos TOTP nuevos en `SecureStorage`; PIN/biometría solo controlan acceso. Migración `v2.` heredada tras autenticar.
- Verificación actual: suite 529/529; Android arm64 0 errores/7 advertencias.

## Pendientes

- Probar en A11/S22: PIN, 3 fallos, huella, factores, lista/Seguridad, escáner y actualización desde versión Play anterior.
- Medir memoria (RSS anónimo + swap y bitmaps) antes de optimizar: Play Console vitals / Perfetto / `dumpsys meminfo`.

## Deuda técnica

- Datos `v2.` de versiones anteriores requieren recuperar la clave heredada con el PIN o Keystore correspondiente antes de migrar; la autenticación no cifra los datos nuevos.

## Lecciones

- **Rutas**: `D:\Repo\.NET\NavajaSuiza_.NET10` (con `.NET`); Ktx y no Ktx deben coincidir (R8: `FragmentKt`).
- **Shell**: las pestañas conservan su stack; al seleccionar Acerca de se vuelve a `//AboutPage`; al volver a Menú desde Lista, Editor o Escáner TOTP, se regresa a `TotpPage` sin resetear otras features.
- **Ciclo de vida**: carga en `OnNavigatedTo`/`OnAppearing` con guard; cada visita a la lista TOTP exige autorización o confirmación sin factores. Se conserva la sesión dentro del editor solo para guardar cambios; al volver a la lista se limpia y se vuelve a pedir acceso.
- **Bindings**: `IsVisible` con `FallbackValue=False`; `DataTemplate` con `x:DataType`.
- **Hilos**: `Dispatcher.StartTimer` en la página; detección de cámara al hilo UI.
- **Switch/Persistencia**: `Toggled` salta al actualizar el binding; relee tras escribir; `SecureStorage` se borra al reinstalar.
- **Verificación**: build + tests no equivalen a "funciona en dispositivo".
- **Render/cámara**: `IsRendering` antes de `DocumentStream`; `CurrentZoomFactor` confirma la cámara, no un temporizador fijo.
