# Testing — patrones senior y anti-patrones (.NET)

Complementa `dotnet/SKILL.md` §12. Anti-patrones destilados de skills oficiales de Microsoft (`dotnet-test`).

## Patrones senior

- **xUnit + `WebApplicationFactory<T>`**: tests de integración contra la API real, no mocks de repositorios.
- **BD real aislada**: transacción revertida por test o BD dedicada `*_test`. Ver skill `fastapi` → `tests.md` para el patrón. Nunca `DROP SCHEMA`, `TRUNCATE` sin lista, ni `drop_all`.
- **Envelope verification**: `IsSuccess`, `StatusCode`, `Message` correctos para 200/201, 400, 401, 404, 429, 500.
- **Nombres descriptivos**: `Method_State_Expected` (ej. `CreateProduct_DuplicateName_Returns400`).

## Anti-patrones de testing

| Anti-patrón | Problema | Solución |
|---|---|---|
| Test que no verifica nada | Pasa siempre, no prueba nada | `Assert` en resultado real |
| Tautological assertion | `Assert.Equal(x, x)` | Assertar contra valor esperado concreto |
| Swallowed/broad exception | `catch {}` en test | No atrapar; assertar excepción específica |
| Flaky / order-dependent | Pasa aislado, falla en suite | Tests independientes, sin shared state |
| Magic values | `Assert.Equal(42, result)` sin contexto | Constantes con nombre |
| Duplication | Copy-paste entre tests | Helpers, fixtures, builders |
| Testing implementation | Verificar internals | Verificar comportamiento observable |
| Mock everything | No prueba integración real | Mock solo boundaries (HTTP externo) |
| No error-path tests | Solo happy path | Un test por cada error (400, 404, 429) |
| `async void` test | xUnit no awaita | `async Task` test |
| Shared `DbContext` across tests | Cross-contamination | `WebApplicationFactory` por test o transacción |

## Tests sin BD

Los que no interactúan con BD se ejecutan normalmente si no hay otro riesgo.

## Referencias

- Skill Microsoft `dotnet-test` (`github.com/dotnet/skills`): `test-anti-patterns`, `code-testing`, `test-gap-analysis`, `coverage-analysis`, `grade-tests`.