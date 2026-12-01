# Tests

`Tests/UnitTests/` holds both test suites, mirroring the solution (Þróunarhandbók 6. útg., Viðaukar 16.6):

- **xUnit** (`*.cs`, `UnitTests.csproj`): run with `dotnet test TemplateUiWeb.sln`.
- **Vitest + React Testing Library + axe-core** (`*.test.ts(x)`, mirroring `src/`): run with `npm test`.

| Folder | Contents |
|--------|----------|
| `Architecture/` | Layering, naming, warnings-as-errors, and `DevelopmentAuthenticationAbsenceTests` (compiles the client in Release and fails if the development authentication handler is in it) |
| `Clients/TemplateWebClient/` | Unit tests for the host's own classes (`ApiUnauthorizedMiddleware`) |
| `Core/` | Providers and configuration |
| `Endpoints/` | `TemplateWebClientFactory` runs the real `Program.cs` pipeline with `TestAuthenticationHandler`; `AuthorizationTests` check 401 / 403 / 200, the anonymous pages and probes |
| `Managers/` | Manager logic with mocked dependencies |
| `api/`, `components/`, `pages/`, `hooks/` | Vitest tests for `src/` |

## Conventions

- Names: `Method_Scenario_ExpectedResult`; `// Setup`, `// Test`, `// Verify` sections.
- Synthetic data only. National ids: the Þjóðskrá test persons `0101302989` and `0101303019`.
- `TestAuthenticationHandler` controls the caller per request: no header = signed in with every permission, `X-Test-Anonymous` = signed out, `X-Test-Claims: a,b` = exactly those claims.
- Stop a running `dotnet run` before `dotnet test`; the build cannot overwrite an executable that is in use.
