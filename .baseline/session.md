# Sesión

> Checkpoint local (fuera de Git): punto de continuación, no un diario. ≤40 líneas.

## Tarea activa

Separar PIN/biometría del cifrado 2FA: factores como control de acceso y secretos protegidos por `SecureStorage`. Pendiente validación física en S22 y commit del usuario.

## Último avance comprobado

Los datos nuevos se guardan como JSON directamente en `SecureStorage`; PIN y biometría solo abren la sesión. El prompt biométrico nuevo no usa `CryptoObject`; se conserva `UnwrapAsync` con `CryptoObject` solo para recuperar datos `v2.` heredados. Migración valida JSON, lo almacena y verifica antes de borrar las envolturas antiguas. Build Android arm64 correcto y suite 529/529.

## Archivos tocados (sin commitear)

- `NavajaSuiza.Core/Interfaces/IAppLockService.cs`, `IBiometricService.cs`, `ITotpAccountRepository.cs`, `IKeystoreKeyCipher.cs` (nuevo)
- `NavajaSuiza.Core/Services/AesGcmCrypto.cs` (nuevo), `AppLockService.cs`, `TotpAccountRepository.cs`
- `NavajaSuiza.Core/ViewModels/PinSetupViewModel.cs`
- `NavajaSuiza.Test/AppLockServiceTests.cs`, `TotpAccountRepositoryTests.cs`, `TotpViewModelTests.cs`, `TotpHubViewModelTests.cs`, `PinSetupViewModelTests.cs`, `TestDoubles.cs` (nuevo)
- `NavajaSuiza_.NET10/MauiProgram.cs`, `Services/Implementations/BiometricService.cs`, `KeystoreKeyCipher.cs` (nuevo)
- `NavajaSuiza_.NET10/Pages/Components/PinLockView.xaml.cs`, `Pages/PinSetupPage.xaml(.cs)`, `Pages/TotpEditorPage.xaml(.cs)`, `Pages/TotpPage.xaml.cs`, `Pages/TotpListPage.xaml.cs`
- `NavajaSuiza_.NET10/Resources/Raw/guide/USER_GUIDE.{es,en,sv}.md`, `DEVELOPMENT.md`

## Verificación

- Build Android Debug arm64: correcto, 0 errores, 2 advertencias preexistentes.
- Suite: 530/530 tests, 0 fallos.
- `git diff --check`: correcto.
- ADB no está disponible en este entorno; no se probó en teléfono.

## Siguiente paso

1. Validar en el S22 activación, cancelación, desbloqueo con huella y recuperación a Seguridad si Android no permite el prompt.
2. Usuario ejecuta el commit.
3. Medir memoria (RSS anónimo + swap y bitmaps) antes de optimizar: Play Console → Android vitals, Perfetto, `dumpsys meminfo`.
