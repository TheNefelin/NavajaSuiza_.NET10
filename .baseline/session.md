# Sesión

> Checkpoint local (fuera de Git): punto de continuación, no un diario. ≤40 líneas.

## Tarea activa

Cifrado del repositorio 2FA ligado al factor de desbloqueo (PIN/Keystore biométrico), y medición de memoria entregada solo como pasos (decisión del usuario). Pendiente commit del usuario.

## Último avance comprobado

Repo 2FA cifrado (AES-GCM-256, prefijo "v2.", migración automática v1→v2): la clave de datos de 32 bytes se envuelve por KEK PBKDF2 (64 bytes derivados, prefijo estable) con el PIN, o por clave no exportable del Keystore (Android Keystore, autenticación fuerte) con la biometría; `IAppLockService` es dueño de la clave de sesión y la borra en `Lock()`.

## Archivos tocados (sin commitear)

- `NavajaSuiza.Core/Interfaces/IAppLockService.cs`, `IBiometricService.cs`, `ITotpAccountRepository.cs`, `IKeystoreKeyCipher.cs` (nuevo)
- `NavajaSuiza.Core/Services/AesGcmCrypto.cs` (nuevo), `AppLockService.cs`, `TotpAccountRepository.cs`
- `NavajaSuiza.Core/ViewModels/PinSetupViewModel.cs`
- `NavajaSuiza.Test/AppLockServiceTests.cs`, `TotpAccountRepositoryTests.cs`, `TotpViewModelTests.cs`, `TotpHubViewModelTests.cs`, `PinSetupViewModelTests.cs`, `TestDoubles.cs` (nuevo)
- `NavajaSuiza_.NET10/MauiProgram.cs`, `Services/Implementations/BiometricService.cs`, `KeystoreKeyCipher.cs` (nuevo), `Pages/Components/PinLockView.xaml.cs`, `Pages/TotpEditorPage.xaml(.cs)`, `Pages/TotpPage.xaml.cs`

## Verificación (resultado final)

- Build Android Release net10.0-android: 0 errores.
- Suite: 520/520 tests, 0 fallos.
- `DEVELOPMENT.md`: 4.418 caracteres (presupuesto blando 4.500).

## Siguiente paso

1. Usuario ejecuta el commit propuesto.
2. Validación en A11/S22: escáner (linterna/encuadre/arranque), PIN, 3 fallos y retraso progresivo, huella, factores en lista/Seguridad y Play updates vía Internal App Sharing con dos AAB de versionCode creciente, mismo applicationId y keystore; ante fallo, log de Acerca de → Diagnóstico → Compartir/Guardar.
3. Medir memoria (RSS anónimo + swap y bitmaps) antes de optimizar: Play Console → Android vitals, Perfetto, `dumpsys meminfo`.
