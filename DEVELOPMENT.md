# Desarrollo

> Memoria del proyecto: aquí viven las decisiones y el estado que deben sobrevivir a cada sesión.
> Marca el **estado** de cada decisión (`Aceptado`, `Propuesto`, `Pendiente`); lo desconocido se anota, no se inventa.
> Reemplaza el estado caducado en vez de acumular un diario de cada sesión.
> Empieza por el **Mapa del proyecto**: apunta a dónde mirar sin re-escanear el código.
> Presupuesto: blando 4.500 caracteres, duro 6.000; sobre el duro, audita con la skill `memoria` antes de agregar.

## Mapa del proyecto

Índice puntero: **qué leer y cuándo**, para no re-escanear el código. Una fila por área; el detalle vive en el archivo de destino. El agente lee primero la fila que corresponde al área y solo abre ese destino.

| Área / tema | Dónde mirar | Cuándo leerlo |
|---|---|---|
| [p. ej. API] | `ruta/al/archivo` | [al tocar endpoints, contratos…] |
| [p. ej. BD] | `ruta/al/archivo` | [al cambiar esquema, consultas…] |

## Arquitectura

[Cómo está organizado el proyecto y por qué.]

## Decisiones técnicas

| Fecha | Estado | Decisión | Motivo | Alternativas descartadas |
|---|---|---|---|---|
| 2026-12-22 | Aceptado | 2FA: TOTP (RFC 6238) en Core y secretos en `SecureStorage` | Lógica testeable y datos cifrados en reposo | Guardar los secretos en archivo plano |
| 2026-12-22 | Aceptado | Respaldo JSON cifrado (AES-GCM + PBKDF2) reimportable | Se puede restaurar tras formatear y no queda en claro | PDF/XML como respaldo |
| 2026-12-22 | Aceptado | Refresco de UI con `Dispatcher.StartTimer` de la página | Evita timers de fondo actualizando bindings | `PeriodicTimer` en la VM |
| 2026-12-23 | Aceptado | Escáner QR con `BarcodeScanning.Native.Maui` (ML Kit) | ZXing no abría la cámara en el A11 | `ZXing.Net.Maui.Controls` (retirado) |
| 2026-12-23 | Aceptado | Un solo `LoadingComponent` (color y texto opcionales) para todos los estados de carga | Consistencia y menos duplicación | `ActivityIndicator` sueltos por pantalla |

`Estado`: **Aceptado** (vigente), **Propuesto** (aún sin aprobar) o **Pendiente** (por confirmar).

## Estado

- [x] 2FA: motor TOTP/Base32, almacenamiento seguro, hub (Ver códigos / Escanear QR / Agregar / Importar / Exportar), lista con cuenta atrás, editor con vista previa y bloqueo del secreto al venir de un QR, edición/actualización de cuentas, respaldo cifrado (exportar/importar), importación otpauth por cámara y escáner QR in-app (BarcodeScanning.Native.Maui / ML Kit).
- **Siguiente paso:** escáner QR dentro de la app (requiere autorizar una librería de códigos de barras).

## Migración al catálogo (2026-12-22)

- Se retiró el setup manual de agente (`AGENTS.md`, `SKILL.md` y `DEVELOPMENT.md` propios, ~184 KB) y se instaló agent-baseline con `dotnet`, `sql` y `github-actions`.
- El contenido anterior queda en el historial de git del proyecto; el catálogo cubre el stack .NET con cuerpo corto y referencias.
- El checkpoint de tareas vive ahora en `.baseline/session.md`.

## Pendientes

- Huella biométrica para el bloqueo 2FA (requiere autorizar una dependencia).
- Escáner QR: linterna y guía de encuadre.
- Verificar DEX ≥25 % del AAB en Play (App bundle explorer).
- Probar el bloqueo por PIN en el A11.

## Problemas conocidos

- Conversión XLSX→PDF ~62 s en el A11 (Syncfusion); la caché evita repetirla.
- La lupa del 2FA puede verse un instante si el visor no reporta el render.
- Escáner QR: la cámara tarda varios segundos en gama baja y el spinner es heurístico (no hay evento de "cámara lista").

## Deuda técnica

- El spinner de arranque de cámara es heurístico (no hay evento de "cámara lista").

## Lecciones (errores recurrentes)

- **Rutas**: el proyecto está en `D:\Repo\.NET\NavajaSuiza_.NET10` (con `.NET`). Confirmar con `Test-Path` después de escribir; nunca crear árboles fuera del repo.
- **Ciclo de vida**: no asumir el orden `OnNavigatedTo`/`OnAppearing`; cargar desde ambos con guard.
- **BindingContext**: resolver el ViewModel una sola vez por página.
- **Bindings**: `IsVisible="{Binding X}"` siempre con `FallbackValue=False`; en `DataTemplate`, `x:DataType` del ítem.
- **Hilos**: timers de UI con `Dispatcher.StartTimer` de la página, no `PeriodicTimer` en la VM.
- **Persistencia**: verificar la escritura releyendo; `SecureStorage` se borra al reinstalar.
- **Verificación**: build + tests no equivalen a "funciona en dispositivo".
