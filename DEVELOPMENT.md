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
| | | | | |

`Estado`: **Aceptado** (vigente), **Propuesto** (aún sin aprobar) o **Pendiente** (por confirmar).

## Estado

- [ ] ...
- **Siguiente paso:** ...

## Migración al catálogo (2026-12-22)

- Se retiró el setup manual de agente (`AGENTS.md`, `SKILL.md` y `DEVELOPMENT.md` propios, ~184 KB) y se instaló agent-baseline con `dotnet`, `sql` y `github-actions`.
- El contenido anterior queda en el historial de git del proyecto; el catálogo cubre el stack .NET con cuerpo corto y referencias.
- El checkpoint de tareas vive ahora en `.baseline/session.md`.

## Pendientes

- ...

## Problemas conocidos

- ...

## Deuda técnica

- ...
