# Test Rules — React Thin Client

> **Sources:** Tæknistefna SH, 3. útg. (January 2027); Þróunarhandbók SH, 6. útg. (January 2027); Handbók um afhendingu hugbúnaðar SH, 1. útg. (January 2027)
> **Core principle:** Automated tests are part of every delivery. Home-built test frameworks are prohibited.

---

## 1. Coverage Requirements — Binding

| Metric | Requirement | Classification |
|--------|-------------|----------------|
| Coverage on new code (per release) | >= 80% | **MUST** |
| Total coverage | >= 65% | **MUST** |
| Total coverage between releases | Must never decrease | **MUST** |
| Automated tests in CI | Part of every quality gate | **MUST** |
| Quality gate halts on failure | Release is blocked | **MUST** |

Source: Þróunarhandbók 6. útg., kafli 13.2.1 and 13.2.2; Viðaukar 15.6. The buyer's SonarCloud quality gate enforces the thresholds and rejects a PR that misses them. In this repository `npm test` also fails locally when total coverage drops below 65% (`vite.config.ts`).

Only type declarations (`*.d.ts`) are excluded from front-end coverage. Any other exclusion needs a written justification next to it (`vite.config.ts` for Vitest, `[ExcludeFromCodeCoverage]` with a `<remarks>` reason in C#; Viðaukar 11.1.1). Never exclude code just to reach a threshold.

### Location and naming

- Unit tests live in `Tests/UnitTests/`, mirroring `src/` (Viðaukar 10.1 and 16.6). For example, `src/api/client.ts` is tested in `Tests/UnitTests/api/client.test.ts`.
- Test names follow `Function_Case_ExpectedResult`, e.g. `Get_Unauthorized_ThrowsUnauthorizedError` (Viðaukar 11.0.1).
- `Tests/UnitTests/renderApp.tsx` renders the real route table in a memory router, wrapped in `LocaleProvider`.
- `Tests/UnitTests/stubOverviewApi.ts` stubs `fetch` for `GET /api/overview`. Any test that renders the Home page must stub it.
- The same folder holds the xUnit project (`UnitTests.csproj`) for the .NET code, mirroring the solution folders: `Endpoints/`, `Managers/`, and `Architecture/` (layering rules, kafli 9.5.6). Run with `dotnet test TemplateUiWeb.sln`. MSBuild ignores the `.ts(x)` files and Vitest ignores the `.cs` files.

---

## 2. Test Frameworks

| Type | Permitted tools | Notes |
|------|-----------------|-------|
| Unit tests | Vitest or Jest (this repo: Vitest) | Recognized frameworks only (kafli 8.2.2.8) |
| Component tests | React Testing Library | Test behavior, not implementation |
| Accessibility tests | axe-core (run inside Vitest), eslint-plugin-jsx-a11y | Automated in CI (kafli 13.2.5, 14.3) |
| End-to-end (E2E) | Playwright, Cypress | For integration and acceptance tests |
| Home-built frameworks | **PROHIBITED** | Banned per technology policy |

---

## 3. Test Types

### 3.1 Unit Tests

Test individual units in isolation — hooks, utility functions, components.

**What to test:**

- Custom hooks — correct API calls, correct states
- Utility functions (formatters, validators, etc.)
- Components — correct rendering given different props
- Loading, success, and error states
- Edge cases: empty data, null, undefined

**What NOT to test:**

- Implementation details (internal state changes, private methods)
- Third-party libraries themselves (React, router, etc.)
- CSS/style changes (unless accessibility-related)

### 3.2 Component Tests

Test components as the user experiences them — not internal implementation.

**Rules:**

- Use `screen.getByRole()`, `getByLabelText()`, `getByText()` — never `getByTestId()` unless as a last resort
- Test user interactions: click, type, tab, enter
- Mock API calls, not components

### 3.3 Accessibility Tests

**Automated in CI — MUST be part of the quality gate.**

| Item | Requirement |
|------|-------------|
| axe-core in CI | Run on all pages/components — quality gate halts on violation |
| Screen reader (manual) | Tested before every release (NVDA or VoiceOver) |
| Keyboard (manual) | All interactive elements reachable via Tab/Enter/Escape |
| Focus management | Tested on modal open/close, page transitions, error display |

### 3.4 API Integration Tests

Test the frontend's communication with the backend API.

**Rules:**

- Mock API responses with MSW (Mock Service Worker) or equivalent
- Test all endpoints used by the frontend — both success and error responses
- Test authentication flows: login, logout, expired token, 401/403
- Test that the frontend handles unexpected API responses (500, timeout, malformed JSON)
- In this repository, `fetch` is stubbed per URL (`Tests/UnitTests/stubOverviewApi.ts`); 401 recovery is covered in `api/authRecovery.test.ts` and `api/client.test.ts`, the antiforgery header in `api/antiforgery.test.ts` and `api/client.test.ts`, the notice, session display and sign-out form in `components/Sameiginlegt/Layout.test.tsx`

### 3.5 Endpoint Authorization Tests (.NET)

- `Tests/IntegrationTests/Api/TemplateWebClientFactory.cs` runs the real `Program.cs` pipeline with `TestAuthenticationHandler` in place of Ísland.is (headers `X-Test-Anonymous` and `X-Test-Claims`).
- Integration tests live in their own project, `Tests/IntegrationTests/`, with folders mirroring the URL paths (kafli 13.2.3; Viðaukar 16.4). Never put in-process host tests in `Tests/UnitTests/`: FastEndpoints keeps the host's service provider in static state, and `Factory.Create` in a unit test that runs after the host is disposed then fails with `ObjectDisposedException`.
- Every protected endpoint has three tests: 401 unauthenticated (empty body, no redirect), 403 without its `<Scope>-<Operation>` claim, 200 with it.
- `Architecture/DevelopmentAuthenticationAbsenceTests.cs` compiles the client in Release and must stay green.

---

## 4. Test Data Rules

- **No real patient data** in tests — use synthetic test data only
- **No real kennitala** — use clearly fake identifiers or the Þjóðskrá test persons `0101302989` and `0101303019`
- **No production URLs or secrets** in test fixtures
