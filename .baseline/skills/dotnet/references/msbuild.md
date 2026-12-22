# MSBuild — diagnóstico y anti-patrones (.NET)

Complementa `dotnet/SKILL.md`. Destilado de skills oficiales de Microsoft (`dotnet-msbuild`, `dotnet-diag`).

## Convenciones senior

- **SDK-style projects** (`.csproj` sin `ToolsVersion`, sin `Compile`/`Reference` explícitos).
- **`Directory.Build.props` / `Directory.Build.targets`**: propiedades compartidas (`LangVersion`, `Nullable`, `TreatWarningsAsErrors`, `AnalysisLevel`).
- **`Directory.Packages.props`**: Central Package Management (CPM). Una versión por paquete en todo el solution.
- **`GlobalUsings`**: usings globales implícitos.
- **`restore` → `build`**: no mezclar. `--no-restore` en CI después de restore.
- **`nullable enable`**: en todos los proyectos.
- **`TreatWarningsAsErrors`**: en CI.

## Anti-patrones MSBuild

| Anti-patrón | Problema | Solución |
|---|---|---|
| `<Exec>` para copiar/borrar | No cross-platform, no incremental | Tareas built-in (`Copy`, `Delete`, `MakeDir`) |
| `<Exec>` con shell | Opaco a MSBuild | Comandos nativos |
| `packages.config` | Legacy NuGet | `PackageReference` + CPM |
| `ToolsVersion` / `Microsoft.CSharp.targets` | Legacy | SDK-style |
| Paths con `\` | No cross-platform | `/` o `$(MSBuildThisFileDirectory)` |
| `dotnet restore` no-op falso | Builds lentos | Verificar restore real, `--no-cache` si necesario |
| `bin/`/`obj/` no limpio | Builds inconsistentes | `dotnet clean` o `rm -rf bin obj` en debugging |
| Condición `$(Configuration) == Debug` dispersa | Lógica duplicada | Centralizar en `Directory.Build.props` |
| `Target` sin `Inputs`/`Outputs` | Rebuild siempre | Incremental build con `Inputs`/`Outputs` |

## Diagnóstico de build

- **binlog**: `dotnet build -bl` → `msbuild.binlog`. Analizar con `dotnet-diag` skill.
- **Verbosity**: `-v:d` (detailed) o `-v:m` (minimal).
- **`dotnet build --no-incremental`**: forzar rebuild completo.
- **`dotnet nuget locals all --clear`**: limpiar cache NuGet si hay restore fantasma.

## Referencias

- Skill Microsoft `dotnet-msbuild` (`github.com/dotnet/skills`): `msbuild-antipatterns`, `binlog-failure-analysis`, `incremental-build`, `build-perf-diagnostics`.
- Skill Microsoft `dotnet-diag`: `analyzing-dotnet-performance`, `dump-collect`, `dotnet-trace-collect`.