# React Front-end Reference (hosted React UI)

This repository is a reference copy of the Stafræn Heilsa React front-end template ([Stafraen-Heilsa/template-repo-react-frontend](https://github.com/Stafraen-Heilsa/template-repo-react-frontend)). In Þróunarhandbók 6. útg. it is a **hosted React UI** ("hýst React-viðmót", kafli 8.2.2.2). Edition 6 removed the terms "Leið A" and "Leið B"; earlier editions called this route "Leið B".

One ASP.NET (.NET 10) service is both the API and the host of the UI, and it signs users in with the buyer's standard libraries (Ísland.is or Saga, token exchange, HttpOnly cookie session). The React UI is a thin presentation layer built into `wwwroot` of that service; all business logic, authorization and data stay in .NET. The Home page shows a small service overview that it fetches from `GET /api/overview`, which requires the `Overview-Read` permission.

- It is **illustrative**. Do not copy code from it into a delivery without review.
- Start new projects from the template, not from this repository.
- Infrastructure names are placeholders (`<env>-argo-infra-repo`, `ghcr.io/<org>`, `<vault-role>`, `<review-prompt-repo>`), so the deployment files do not work as-is.
- Package versions in this repository are indicative. They show which packages are used, not which versions to pin. Projects delivered to Stafræn Heilsa must use versions that include the latest security patches and must keep them current, as described in the development handbook (Þróunarhandbók) and technology policy (Tæknistefna).
- The review criteria applied to this stack are published in the `gervigreind` repository (`kóðaskil/aspnet-frontend`).

See the [detailed documentation](Docs/INDEX.md) for the architecture decision record and related documents.

## Hosting

The solution meets kafli 8.2.2.14 and 8.2.2.10 as follows:

- **Same service, same deployment.** `Clients/TemplateWebClient` serves the hashed bundles under `/assets` with `UseStaticFiles()`, the shell with `MapFallbackToFile("index.html")` behind sign-in, and the API with FastEndpoints under `/api`. One Docker image, one chart in `.kube/`. No nginx, no Node.js at runtime.
- **Front-end build inside the .NET build.** `TemplateWebClient.csproj` has an MSBuild target, `BuildFrontend`, with `BeforeTargets="Build"`. It runs `npm ci` (only when `package-lock.json` changed) and `npm run build` (`tsc --noEmit && vite build`) and writes to `Clients/TemplateWebClient/wwwroot`. `Inputs`/`Outputs` keep it incremental.
- **A front-end error fails the build.** A TypeScript error stops `dotnet build` with `error TS....` and `MSB3073`.
- **One command starts everything.** `dotnet run --project Clients/TemplateWebClient`, or the Run button in Visual Studio or Rider.
- **Publish and Docker.** A `PublishFrontend` target adds the generated files to `dotnet publish` (without source maps). The `Dockerfile` only packages that publish output (Viðaukar 6.5); CI does the build.

The choice of a hosted React UI, the build route, the TypeScript version (5.9.3), client-side routing and the remaining dependencies are recorded in [ADR 0001](Docs/adr/0001-hosted-react-ui.md).

## Tech Stack

- **Host and API:** .NET 10 (LTS), ASP.NET Core, FastEndpoints (REPR) through `Directorate.Health.Library.FastEndpoints`; standard `Directorate.Health.Library.*` packages for logging (Serilog, ECS), tracing (AspMiddleware), health checks (`/system/alive`, `/system/ready`), metrics (`/system/metrics`), `/api/version` and shared providers (StandardProviders); OpenAPI at `/swagger`
- **Authentication and authorization:** `Directorate.Health.Library.CoreAuthentication` (multi-scheme selector, cookie session), `.IslandIsAuthentication` (Ísland.is OpenID Connect with token exchange), `.SagaAuthentication` (Saga tokens); claims-based `<Scope>-<Operation>` policies (kafli 12.2–12.4, Viðaukar 12.6)
- **UI:** React 18, TypeScript 5.9.3 (strict), Vite, Tailwind CSS v4
- **Routing:** React Router v7, browser-only (declarative) mode. Client-side routing is allowed only in a hosted React UI with an ADR (kafli 8.2.2.4).
- **Icons:** Lucide React. No shadcn/ui or Radix UI code remains (kafli 8.2.2.11).
- **Localization:** a small typed dictionary in `src/locales/` (Icelandic and English, kafli 10.3), with no i18n library
- **Quality:** StyleCop, SonarAnalyzer and .NET analyzers with warnings as errors; ESLint 9 flat config, Prettier; xUnit, Vitest + React Testing Library, axe-core (kafli 8.2.2.8; Viðaukar 15.3)

## Overview

```
Browser ──GET /assets/*────────▶ Clients/TemplateWebClient ── wwwroot/assets (hashed bundles, anonymous)
        ──GET /, /any/route───▶   sign-in required ─▶ wwwroot/index.html (fallback route)
        ──GET /api/session────▶   FastEndpoints ─▶ Endpoints/SessionEndpoints ─▶ Core/Providers (claims)
        ──GET /api/overview───▶   FastEndpoints ─▶ Endpoints/OverviewEndpoints ─▶ Managers/OverviewManager
                                  (policy Overview-Read)
```

The UI calls the API on the same origin with relative paths (`src/api/client.ts`), so there is no CORS setup and no API base URL to configure. The session cookie goes with every call.

## Authentication

Decisions and reasons: [ADR 0002](Docs/adr/0002-authentication-and-authorization.md). Rules for AI tools: [`.agent/standards/security/authentication.md`](.agent/standards/security/authentication.md).

**Sign-in.** An unauthenticated browser that asks for any UI path is sent to Ísland.is (OpenID Connect). After sign-in the Ísland.is token is exchanged with the buyer's authorization service for a token that carries this application's claims, and the session is kept in an HttpOnly, Secure cookie. Users who open the application from Saga are signed in with their Saga token, exchanged the same way. The React code never sees a token. The sidebar's sign-out button posts a form to `POST /api/session/signout` with the antiforgery token; it ends the session and returns to `/signedout`.

**Authorization.** Every request needs the application access claim `Authorized.TemplateUiWeb`, except `/accessdenied`, `/signedout`, `/Error`, `/assets/*` and `/system/*`. Endpoints also require a `<Scope>-<Operation>` permission claim (kafli 12.3): `GET /api/overview` requires `Overview-Read`.

| Request | Result |
|---------|--------|
| `/api/...` without a session | 401, empty body, no redirect |
| `/api/overview` signed in without `Overview-Read` | 403 |
| UI path without a session | 302 to Ísland.is |
| Signed in without `Authorized.TemplateUiWeb` | `/accessdenied` page (UI) or 403 (API) |
| `POST`/`PUT`/`PATCH`/`DELETE` on `/api/...` without a valid antiforgery token | 400 ProblemDetails; the endpoint does not run |

**In the UI.** On a 401 the UI reloads once, which runs the sign-in again and returns to the same page. If the API still answers 401 straight after, the UI shows a localized notice ("Ekki tókst að skrá þig inn aftur" / "We could not sign you in again") instead of reloading forever. A 403 shows a "no permission" message on the screen. The sidebar shows the user's name from `GET /api/session` and a sign-out button.

**CSRF protection** ([ADR 0003](Docs/adr/0003-antiforgery.md)). Every `POST`, `PUT`, `PATCH` and `DELETE` under `/api` must carry an ASP.NET Core antiforgery token, or the server answers 400 before the endpoint runs. This is on for every endpoint by default (`Clients/TemplateWebClient/Middleware/ApiAntiforgeryMiddleware.cs`), with no opt-out. `GET /api/session` issues the token: an HttpOnly `__Host-Antiforgery` cookie and the request token in a readable `XSRF-TOKEN` cookie (Secure, `SameSite=Strict`). `src/api/client.ts` copies it into the `X-XSRF-TOKEN` header on unsafe methods; the sign-out form sends it as `__RequestVerificationToken`. The session cookie stays HttpOnly. `GET` requests are never checked, so a `GET` must never change state.

**Run locally without Ísland.is.** The development authentication handler signs every request in as a synthetic user (a Þjóðskrá test person) with every permission. It only exists in Debug builds, only runs in the Development environment, and only when you opt in:

```bash
dotnet user-secrets set DevAuthentication:Enabled true --project Clients/TemplateWebClient
dotnet run --project Clients/TemplateWebClient           # https://localhost:5001/
dotnet user-secrets set DevAuthentication:Permissions none --project Clients/TemplateWebClient   # try a 403
dotnet user-secrets remove DevAuthentication:Permissions --project Clients/TemplateWebClient
```

`Tests/UnitTests/Architecture/DevelopmentAuthenticationAbsenceTests.cs` compiles the client in Release and fails if the handler is in it. Without the opt-in and without a real client registration, UI paths answer 500, because the placeholder identity provider address cannot be reached; `/api/*` answers 401 as it should.

**Real sign-in.** Register a client with Ísland.is and the application with the buyer's authorization service (application name `TemplateUiWeb`, the permission claims, and a Saga token exchange if needed), then set:

| Setting | Value |
|---------|-------|
| `Island:Domain` and the `Island:*Endpoint` / `WellKnownUrl` values | The identity provider authority (placeholder `https://<identity-provider-authority>`) |
| `Island:ClientId`, `Island:Scope` | From the client registration (placeholders `<client-id>`, `<scope>`) |
| `Island:ClientSecret` | User secrets locally; `appsettings.override.json` when deployed. Never in a file in the repository |
| `Island:RedirectUri`, `Island:SignedOutRedirectUri` | `https://<host>/callback`, `https://<host>/signedout`; must match the client registration |
| `AuthorizationService:BaseAddress`, `:Authorization`, `:SagaTokenExchangeName` | The buyer's authorization service; `Authorization` is a secret |
| `Session:Cookie.*` | Session lifetime and cookie flags |

Leyndarmál eru gefin kerfum þegar þau eru keyrð upp í umhverfum: in pre-production and raunumhverfi the deployment writes `appsettings.override.json` from the secret store (see [`.kube/README.md`](.kube/README.md)).

## External dependencies

At runtime: the identity provider (Ísland.is) and the buyer's authorization service, for sign-in and token exchange. No database. Local runs with the development authentication handler need neither. Restoring the .NET packages needs access to the Stafræn Heilsa NuGet feed (`https://nuget.pkg.github.com/Stafraen-Heilsa/index.json`).

## Deviations from the handbook

- **ESLint 9.** ESLint 9 is end of life, but `eslint-plugin-react`, `eslint-plugin-jsx-a11y` and `eslint-plugin-import` do not support ESLint 10 yet (Viðaukar 15.3.1).

## Build, run and test

Requires the .NET 10 SDK, Node.js 22.12 or newer (build and CI only) and access to the NuGet feed above.

```bash
# .NET: builds the API and the React UI (the MSBuild target runs npm ci and npm run build)
dotnet build TemplateUiWeb.sln
dotnet test TemplateUiWeb.sln

# Run everything: UI on https://localhost:5001/, API under /api (sign-in: see "Authentication" above)
dotnet run --project Clients/TemplateWebClient

# Publish and package (CI does the same)
dotnet publish Clients/TemplateWebClient/TemplateWebClient.csproj -c Release -o publish
docker build -f Dockerfile -t template-ui-web:local publish
docker run --rm -p 8080:8080 template-ui-web:local
```

```bash
# React UI, from the repository root
npm ci                 # Install the exact locked dependencies
npm run lint           # ESLint, warnings fail the run (Viðaukar 15.4)
npm run format:check   # Prettier formatting check
npm test               # Vitest + React Testing Library with coverage (>= 65% total)
npm run typecheck      # tsc --noEmit
npm run build          # What the MSBuild target runs: type-check, then bundle into Clients/TemplateWebClient/wwwroot
npm run dev            # Optional hot reload; start `dotnet run` too, Vite proxies /api to https://localhost:5001 (development only)
```

Logs go to the console in ECS JSON format. Health: `/system/alive`, `/system/ready`. API description: `/swagger`.

## Project Structure

.NET layout follows Viðaukar 16.1 and 16.2. React layout follows kafli 9.5.5 and Viðaukar 16.4 (flat, no more than three levels).

```
├── TemplateUiWeb.sln
├── Clients/TemplateWebClient/     # Composition root: API + static UI host, sign-in, MSBuild front-end targets
│   ├── Authentication/            # Development-only handler (#if DEBUG), 403 for /api on the cookie scheme
│   ├── Authorization/             # Application access + <Scope>-<Operation> policies
│   ├── Middleware/                # ApiUnauthorizedMiddleware (401 for /api), ApiAntiforgeryMiddleware (CSRF, 400)
│   ├── Hosting/                   # /assets and the React fallback route
│   ├── Pages/                     # /accessdenied, /signedout, /Error (anonymous Razor pages)
│   └── wwwroot/                   # Generated by `npm run build`, git-ignored
├── Core/
│   ├── Configuration/             # PermissionClaims (Overview-Read, Authorized.<App>)
│   ├── Contracts/                 # Request/response contracts (OverviewResponse, SessionResponse)
│   └── Providers/                 # IAuthenticatedUserProvider (claims of the signed-in user)
├── Endpoints/                     # FastEndpoints (REPR), one project per feature area
│   ├── OverviewEndpoints/         # GET /api/overview (Overview-Read)
│   └── SessionEndpoints/          # GET /api/session, POST /api/session/signout
├── Managers/OverviewManager/      # Flow and rules behind the endpoints
├── DependencyInjection/           # IServiceRegistry classes for the standard libraries
├── Tests/UnitTests/               # xUnit (*.cs) and Vitest (*.test.ts[x]) side by side
├── Tests/IntegrationTests/        # xUnit, real pipeline in process (kafli 13.2.3)
├── Docs/                          # INDEX.md and ADRs
├── src/                           # React UI
│   ├── main.tsx, App.tsx          # Entry point, locale provider + router
│   ├── pages/                     # Screens and routes (routes.tsx, Home.tsx)
│   ├── components/Sameiginlegt/   # Shared components (Layout, LocaleProvider, AuthFailedNotice, SignOutForm)
│   ├── hooks/                     # useLocale, useIsMobile, useOverview, useSession
│   ├── api/                       # client.ts, authRecovery.ts, antiforgery.ts + one file per feature area (Overview.ts, Session.ts)
│   ├── types/                     # API types, mirror Core/Contracts
│   ├── locales/                   # is.ts, en.ts, messages.ts
│   └── styles/                    # Tailwind, theme and font CSS
├── package.json, vite.config.ts, tsconfig.json, eslint.config.js, .prettierrc.json
├── Directory.Build.props, global.ruleset, stylecop.json, SonarLint.xml, .editorconfig
├── Dockerfile, .dockerignore
├── .github/workflows/             # PR build and test, packaging and deploy, quality gate, housekeeping
├── .kube/                         # One Helm chart for the one service
└── .agent/                        # product/, standards/, specs/ for AI tools
```

Name sub-folders of `pages/`, `components/` and `api/` after the backend feature areas in `Endpoints/`. `eslint.config.js` enforces the layering with `import/no-restricted-paths`: `pages/` may import `components/`, `hooks/` and `api/`, but not the other way round. The xUnit architecture tests in `Tests/UnitTests/Architecture/` enforce the .NET layering.

## Architecture Guidelines

Standards and product context for AI tools are in `.agent/` (Viðaukar 21):

- [`.agent/product/`](.agent/product/): mission, roadmap, tech stack
- [`.agent/standards/architecture/react-architecture.md`](.agent/standards/architecture/react-architecture.md): layers, API design, data flow
- [`.agent/standards/deployment/hosting.md`](.agent/standards/deployment/hosting.md): MSBuild target, static hosting, Docker, Kubernetes
- [`.agent/standards/security/authentication.md`](.agent/standards/security/authentication.md): sign-in, claims-based authorization, 401/403 in the UI, the development handler
- [`.agent/standards/code-quality/code-style.md`](.agent/standards/code-quality/code-style.md): naming, component structure, TypeScript, Tailwind
- [`.agent/standards/testing/test-rules.md`](.agent/standards/testing/test-rules.md): coverage, test types, CI quality gates
- [`.agent/specs/`](.agent/specs/): short plans per feature

## Using as a Template

1. Find and replace `TEMPLATE-ui-web` (service, image and chart name) and `TemplateUI` / `TemplateWebClient` / `TemplateUiWeb` (.NET names) with your service name.
2. Update the `index.html` title and `layout.appName` in `src/locales/`.
3. Update the `CLAUDE.md` project overview and `.agent/product/`.
4. Add feature areas in pairs: `Endpoints/<FeatureArea>/` + `Managers/` in .NET, `src/api/<FeatureArea>.ts`, `src/types/`, pages and strings (both `is.ts` and `en.ts`) in React.
5. Set `Program.ApplicationName`, register the application and its `<Scope>-<Operation>` permissions with the buyer's authorization service, and fill in the `Island` and `AuthorizationService` settings (see "Authentication"). Add each permission to `PermissionClaims` and give every endpoint its policy and a 401/403/200 test.
6. Add every new npm dependency to ADR 0001 with a reason (kafli 8.2.2.11).
