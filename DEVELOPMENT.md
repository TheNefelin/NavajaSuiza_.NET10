# Desarrollo

> Decisiones y estado vigentes (`Aceptado`/`Propuesto`/`Pendiente`), sin diario. Presupuesto 4.500/6.000.

## Mapa del proyecto

| Área | Dónde mirar | Cuándo |
|---|---|---|
| TOTP, respaldo, PIN | `Core/Services/`, `Core/Interfaces/` | Lógica/cifrado 2FA |
| ViewModels | `Core/ViewModels/Totp*.cs`, `PinSetupViewModel.cs` | Flujos 2FA/PIN |
| UI y bloqueo | `NavajaSuiza_.NET10/Pages/`, `PinLockView.xaml` | Pantallas/auth |
| Biometría, Play, DI | `Services/Implementations/`, `Platforms/Android/Services/`, `MauiProgram.cs` | Factores, updates, DI |
| Textos y guía | `Resources/Languages/AppResources*.resx`, `Resources/Raw/guide/USER_GUIDE.*.md` | Claves/manual |
| Tests / paquetes | `NavajaSuiza.Test/`, `Directory.Packages.props` | Verificar/dependencias |

## Arquitectura

Core: lógica y ViewModels testeables. MAUI: páginas, servicios de plataforma y DI. `App.xaml.cs` bloquea la sesión en `Window.Stopped`.

## Decisiones técnicas

| Fecha | Estado | Decisión | Motivo / descartada |
|---|---|---|---|
| 2026-12-22 | Aceptado | TOTP RFC 6238 en Core; secretos en `SecureStorage` | Testeable, cifrado en reposo |
| 2026-12-22 | Aceptado | Respaldo JSON AES-GCM-256 + PBKDF2 reimportable | Restaurable / PDF, XML |
| 2026-12-22 | Aceptado | Refresco con `Dispatcher.StartTimer` de la página | Sin timers de fondo en la VM |
| 2026-12-23 | Aceptado | QR `BarcodeScanning.Native.Maui` 3.1.0 (ML Kit) | ZXing no abría cámara en A11 |
| 2026-12-23 | Aceptado | Un `LoadingComponent` (color/texto opcionales) | Sin `ActivityIndicator` sueltos |
| 2026-12-23 | Aceptado | `Xamarin.AndroidX.Biometric` 1.1.0.33 | Binding oficial / `Plugin.Fingerprint` beta |
| 2026-12-23 | Aceptado | PIN PBKDF2-SHA256 + retraso persistido (30 s → 5 min → 30 min → 1 h) | Disuasión sin servidor |
| 2026-12-23 | Aceptado | Bloquear solo lectura/exportación, no alta ni escaneo QR | Amenaza: secretos guardados |
| 2026-12-23 | Aceptado | Exportar/Importar en la lista, con contraseña de respaldo | Heredan el bloqueo |
| 2026-12-23 | Aceptado | `PinLockView` único (lista y Seguridad): solo factores activos, bloquea cambiarlos | Cierra bypass desde Acerca de |
| 2026-12-23 | Aceptado | Flag `app_lock_biometric_enabled`; activar exige huella | Evita activación en falso |
| 2026-12-23 | Aceptado | Updates flexibles `Xamarin.Google.Android.Play.App.Update` 2.1.0.21, listeners con `Activity` y confirmación antes de `CompleteUpdate` | Guía oficial de Google / `Plugin.Maui.AppUpdate` |

## Estado

- [x] 2FA: TOTP/Base32, `SecureStorage`, hub, lista con cuenta atrás, editor con secreto bloqueado tras QR, respaldo cifrado, cámara e imagen, aviso QR no 2FA.
- [x] Seguridad: PIN con retraso progresivo, biometría opcional, `PinLockView` compartido, botón "Seguridad", aviso rojo y bloqueo en segundo plano; Exportar/Importar bajo "Agregar cuenta"; manual y README.
- [x] Play in-app updates: flexible + `CompleteUpdate` con confirmación; chequeo en `Window.Activated` (incluye descarga pendiente), resultado logueado y botón en Acerca de; Ktx 1.7.0/1.9.1/2.0.3 alineados (R8). 510/510 tests; build Android 0 errores.

## Pendientes

- Probar en A11: PIN, 3 fallos, huella, factores, lista/Seguridad y actualización desde versión Play anterior.
- Escáner QR: linterna y guía de encuadre; arranque de cámara heurístico.
- DEX ≥25 % y ofuscación (requisito Play feb 2027).
- XLSX→PDF ~62 s en A11 (Syncfusion), mitigado con caché; lupa 2FA visible un instante.

## Deuda técnica

- PIN/huella es puerta de UI sobre `SecureStorage`: con root desbloqueado podrían leerse secretos. Mejora opcional: cifrar el repositorio con clave ligada al factor.

## Lecciones (errores recurrentes)

- **Rutas**: `D:\Repo\.NET\NavajaSuiza_.NET10` (con `.NET`).
- **Ciclo de vida**: carga desde `OnNavigatedTo`/`OnAppearing` con guard; re-comprueba el bloqueo al volver.
- **Bindings**: `IsVisible="{Binding X}"` con `FallbackValue=False`; `DataTemplate` con `x:DataType`; BindingContext resuelto una vez.
- **Hilos**: `Dispatcher.StartTimer` en la página; detección de cámara despachada al hilo UI.
- **Switch**: `Toggled` salta también al actualizar el binding; suprime durante inicialización.
- **Persistencia**: relee tras escribir; `SecureStorage` se borra al reinstalar.
- **Verificación**: build + tests no equivalen a "funciona en dispositivo".
- **AndroidX Ktx**: Ktx y no Ktx deben coincidir; si no, R8 falla por clases duplicadas (`FragmentKt`).
