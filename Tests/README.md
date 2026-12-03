# Tests

`Tests/UnitTests/` holds both test suites, mirroring the solution (Þróunarhandbók 6. útg., Viðaukar 16.6):

- **xUnit** (`*.cs`, `UnitTests.csproj`): run with `dotnet test TemplateUiWeb.sln`.
- **Vitest + React Testing Library + axe-core** (`*.test.ts(x)`, mirroring `src/`): run with `npm test`.

`Tests/IntegrationTests/` holds the integration tests (kafli 13.2.3): `IntegrationTests.csproj` runs the real `Program.cs` pipeline in process with `TestAuthenticationHandler` instead of Ísland.is. Folders mirror the URL paths (`Api/` = `/api`). They are a separate project on purpose: FastEndpoints keeps the in-process host's service provider in static state, which breaks `Factory.Create` in unit tests that share the test process. `dotnet test TemplateUiWeb.sln` runs both projects.

| Folder | Contents |
|--------|----------|
| `Architecture/` | Layering, naming, warnings-as-errors, and `DevelopmentAuthenticationAbsenceTests` (compiles the client in Release and fails if the development authentication handler is in it) |
| `Clients/TemplateWebClient/` | Unit tests for the host's own classes (`ApiUnauthorizedMiddleware`, `ApiAntiforgeryMiddleware`) |
| `Core/` | Providers and configuration |
| `Endpoints/` | Unit tests for the FastEndpoints endpoints (`Factory.Create`). The 401 / 403 / 200, antiforgery and sign-out tests through the real pipeline are integration tests in `Tests/IntegrationTests/Api/` |
| `Managers/` | Manager logic with mocked dependencies |
| `api/`, `components/`, `pages/`, `hooks/` | Vitest tests for `src/` |

## Conventions

- Names: `Method_Scenario_ExpectedResult`; `// Setup`, `// Test`, `// Verify` sections.
- Synthetic data only. National ids: the Þjóðskrá test persons `0101302989` and `0101303019`.
- `TestAuthenticationHandler` controls the caller per request: no header = signed in with every permission, `X-Test-Anonymous` = signed out, `X-Test-Claims: a,b` = exactly those claims.
- Stop a running `dotnet run` before `dotnet test`; the build cannot overwrite an executable that is in use.
