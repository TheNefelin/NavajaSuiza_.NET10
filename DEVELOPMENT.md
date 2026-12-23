# Desarrollo

> Memoria del proyecto: decisiones y estado vigentes (`Aceptado`/`Propuesto`/`Pendiente`). No acumules diario.
> Presupuesto: blando 4.500, duro 6.000 caracteres; audita con `memoria` al superarlo.

## Mapa del proyecto

| Área | Dónde mirar | Cuándo |
|---|---|---|
| TOTP, respaldo, PIN | `NavajaSuiza.Core/Services/`, `Interfaces/` | Lógica o cifrado 2FA/seguridad |
| ViewModels | `NavajaSuiza.Core/ViewModels/Totp*.cs`, `PinSetupViewModel.cs` | Flujos de lista, edición, PIN |
| UI y bloqueo | `NavajaSuiza_.NET10/Pages/`, `Pages/Components/PinLockView.xaml` | Pantallas o autenticación |
| Biometría y DI | `NavajaSuiza_.NET10/Services/Implementations/BiometricService.cs`, `MauiProgram.cs` | Factores o registros DI |
| Textos y guía | `NavajaSuiza_.NET10/Resources/Languages/AppResources*.resx`, `Resources/Raw/guide/USER_GUIDE.*.md` | Claves o manual |
| Tests / paquetes | `NavajaSuiza.Test/`, `Directory.Packages.props` | Verificar o cambiar dependencias |

## Arquitectura

Core contiene lógica y ViewModels testeables; MAUI contiene páginas, servicios de plataforma y DI. `App.xaml.cs` bloquea la sesión en `Window.Stopped`.

## Decisiones técnicas

| Fecha | Estado | Decisión | Motivo / descartada |
|---|---|---|---|
| 2026-12-22 | Aceptado | TOTP RFC 6238 en Core; secretos en `SecureStorage` | Testeable, cifrado en reposo / archivo plano |
| 2026-12-22 | Aceptado | Respaldo JSON AES-GCM-256 + PBKDF2 reimportable | Restaurable tras formateo / PDF, XML |
| 2026-12-22 | Aceptado | Refresco con `Dispatcher.StartTimer` de la página | Sin timers de fondo en la VM / `PeriodicTimer` |
| 2026-12-23 | Aceptado | QR con `BarcodeScanning.Native.Maui` 3.1.0 (ML Kit) | ZXing no abría cámara en el A11 |
| 2026-12-23 | Aceptado | Un `LoadingComponent` (color/texto opcionales) | Consistencia / `ActivityIndicator` sueltos |
| 2026-12-23 | Aceptado | `Xamarin.AndroidX.Biometric` 1.1.0.33 | Binding oficial / `Plugin.Fingerprint` beta net6.0 |
| 2026-12-23 | Aceptado | PIN PBKDF2-SHA256 + retraso progresivo persistido (30 s → 5 min → 30 min → 1 h) | Disuasión sin servidor / 1 h fija |
| 2026-12-23 | Aceptado | Bloquear solo lectura y exportación de secretos, no alta ni escaneo QR | Modelo de amenaza: secretos guardados |
| 2026-12-23 | Aceptado | Exportar/Importar en la lista, con contraseña de respaldo | Heredan el bloqueo / barra del hub |
| 2026-12-23 | Aceptado | Un `PinLockView` para lista y Seguridad: muestra solo factores activos y bloquea cambiar/quitarlos | Cierra el bypass desde Acerca de |
| 2026-12-23 | Aceptado | Flag `app_lock_biometric_enabled`; activarlo exige verificar huella | Evita activación en falso / mostrar por hardware |

## Estado

- [x] 2FA: TOTP/Base32, `SecureStorage`, hub, lista con cuenta atrás, editor con secreto bloqueado tras QR, respaldo cifrado, cámara e imagen, aviso QR no 2FA.
- [x] Seguridad: PIN con retraso progresivo, biometría opcional persistida, `PinLockView` compartido, botón "Seguridad", aviso rojo en hub, bloqueo en segundo plano. Suite 510/510; builds Windows y Android sin errores.

## Pendientes

- Probar en A11: PIN, 3 fallos, huella, factores (PIN / huella / ambos), lista y Seguridad.
- Documentar PIN/huella en `USER_GUIDE` es/en/sv.
- Escáner QR: linterna y guía de encuadre; arranque de cámara heurístico.
- DEX ≥25 % y ofuscación (requisito Play feb 2027); actualizaciones in-app de Play.
- XLSX→PDF ~62 s en A11 (Syncfusion), mitigado con caché; lupa 2FA visible un instante.

## Deuda técnica

- PIN/huella es puerta de UI sobre `SecureStorage`: sin root no hay bypass, pero un dispositivo root desbloqueado podría leer secretos. Mejora opcional: cifrar el repositorio con clave ligada al factor.

## Lecciones (errores recurrentes)

- **Rutas**: `D:\Repo\.NET\NavajaSuiza_.NET10` (con `.NET`); confirma con `Test-Path`.
- **Ciclo de vida**: no asumas orden `OnNavigatedTo`/`OnAppearing`; carga desde ambos con guard y re-comprueba el bloqueo al volver.
- **Bindings**: `IsVisible="{Binding X}"` con `FallbackValue=False`; `DataTemplate` con `x:DataType`; BindingContext resuelto una vez.
- **Hilos**: `Dispatcher.StartTimer` en la página; detección de cámara despachada al hilo UI.
- **Switch**: `Toggled` salta también al actualizar el binding; suprime durante inicialización.
- **Persistencia**: verifica escritura releyendo; `SecureStorage` se borra al reinstalar.
- **Verificación**: build + tests no equivalen a "funciona en dispositivo".
