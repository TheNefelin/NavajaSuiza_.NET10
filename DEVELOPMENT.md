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
| 2026-12-29 | Aceptado | Play flexible distingue no disponible, sin update y en curso; al volver, retoma listener de descarga y registra fallos de instalación | Evita falsos “no hay update” y flujos colgados |
| 2026-12-23 | Aceptado | Escáner: `ViewfinderMode`, marco, `TorchOn` y arranque por `CurrentZoomFactor` + reintento 2 s / margen 6 s | Sin evento "cámara lista" |
| 2026-12-23 | Aceptado | Secretos TOTP en `SecureStorage`; PIN y biometría son solo controles de acceso | Los factores no cifran ni derivan claves de datos |
| 2026-12-23 | Aceptado | Migrar `v2.` heredado tras recuperar y validar su clave; almacenar JSON en `SecureStorage` antes de borrar envolturas | Compatibilidad sin perder secretos existentes |
| 2026-12-29 | Aceptado | Duplicado antes del formulario (QR/imagen/otpauth) con `ContainsSecretAsync` sin desbloqueo y secretos normalizados | Aviso al escanear; `v2.` cifrado se atrapa al guardar |

## Estado

- [x] 2FA: TOTP/Base32, `SecureStorage`, lista/hub/editor, respaldo cifrado, importación/exportación y QR/cámara.
- [x] Seguridad: PIN con retraso progresivo, prompt biométrico independiente, `PinLockView` y bloqueo al salir de la lista/segundo plano.
- [x] Play updates flexibles; escáner QR; visor con caché; AAB dentro de los requisitos Play feb 2027 (12,47 MB).
- [x] Secretos TOTP nuevos en `SecureStorage`; PIN/biometría solo controlan acceso. Migración `v2.` heredada tras autenticar.
- Verificación: suite 541/541; build MAUI correcto; update Play validado en dispositivo.

## Pendientes

- Validar en dispositivo aviso de duplicado antes del formulario y texto del retraso tras 3 fallos.
- Medir memoria (RSS anónimo + swap y bitmaps) antes de optimizar: Play Console vitals / Perfetto / `dumpsys meminfo`.

## Deuda técnica

- Datos `v2.` de versiones anteriores requieren recuperar la clave heredada con el PIN o Keystore correspondiente antes de migrar; la autenticación no cifra los datos nuevos.

## Lecciones

- **Shell/TOTP**: las pestañas conservan stack; cada entrada a la lista requiere autorización, pero se conserva sesión en el editor para guardar.
- **Ciclo de vida/seguridad**: inicializar con guard; al volver a la lista se limpia estado y vuelve a pedir acceso. `Toggled` puede dispararse por sincronización; releer persistencia después de escribir.
- **Android**: mantener alineados Ktx/no-Ktx; `Dispatcher.StartTimer` toca UI y la cámara se confirma con `CurrentZoomFactor`.
- **Verificación**: build + tests no equivalen a "funciona en dispositivo"; Play updates requieren instalar vía Play/IAS y versionCode superior.
