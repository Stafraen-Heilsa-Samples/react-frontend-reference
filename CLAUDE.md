# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

TEMPLATE UI Web (`TEMPLATE-ui-web`) is a React admin UI template for Iceland's Directorate of Health (Embætti landlæknis). It is a **hosted React UI** (Þróunarhandbók 6. útg., kafli 8.2.2) and a **thin client** presentation layer: all business logic, authorization and data live in .NET.

One ASP.NET service, `Clients/TemplateWebClient`, provides the API (FastEndpoints under `/api`), signs users in (Ísland.is or Saga with token exchange, HttpOnly cookie session) and serves the built UI from its `wwwroot` (kafli 8.2.2.14, 12.2–12.4). An MSBuild target in `TemplateWebClient.csproj` runs `npm ci` and `npm run build` as part of `dotnet build` (kafli 8.2.2.10). Never add a separate UI container, nginx or Node.js server. Decisions are in `Docs/adr/0001-hosted-react-ui.md`, `Docs/adr/0002-authentication-and-authorization.md` and `Docs/adr/0003-antiforgery.md`.

## Build, Test & Quality Commands

```bash
dotnet build TemplateUiWeb.sln                       # Builds .NET and the React UI; a TS error fails it
dotnet test TemplateUiWeb.sln                        # xUnit: unit tests (managers, architecture incl. Release-absence of the dev auth handler) and integration tests (401/403/200, antiforgery 400)
dotnet user-secrets set DevAuthentication:Enabled true --project Clients/TemplateWebClient   # once: local sign-in bypass (Debug + Development only)
dotnet run --project Clients/TemplateWebClient       # UI + API on https://localhost:5001

npm ci                 # Install locked dependencies (Node.js >= 22.12, build/CI only)
npm run dev            # Optional Vite dev server; proxies /api to https://localhost:5001
npm run lint           # ESLint flat config, --max-warnings 0
npm run format:check   # Prettier
npm test               # Vitest + React Testing Library + coverage (thresholds 65%)
npm run typecheck      # tsc --noEmit
npm run build          # tsc --noEmit && vite build into Clients/TemplateWebClient/wwwroot
```

All of these must pass before a PR. Never weaken ESLint rules, tsconfig flags, analyzer rules, `TreatWarningsAsErrors` or coverage thresholds without a documented, buyer-approved exception (Viðaukar 15.3.1 and 15.3.2).

## Architecture & Key Rules

Detailed standards live in `.agent/` (Viðaukar 21.2):

| File | Contents |
|------|----------|
| [`.agent/product/tech-stack.md`](.agent/product/tech-stack.md) | Approved/prohibited technologies, mandatory conditions |
| [`.agent/product/mission.md`](.agent/product/mission.md), [`roadmap.md`](.agent/product/roadmap.md) | Purpose and planned work |
| [`.agent/standards/architecture/react-architecture.md`](.agent/standards/architecture/react-architecture.md) | Layer structure, API layer design, data flow, state management, security |
| [`.agent/standards/deployment/hosting.md`](.agent/standards/deployment/hosting.md) | MSBuild target, static hosting, Docker, Kubernetes |
| [`.agent/standards/security/authentication.md`](.agent/standards/security/authentication.md) | Sign-in, `<Scope>-<Operation>` policies, antiforgery (CSRF), 401/403 in the UI, development authentication handler |
| [`.agent/standards/code-quality/code-style.md`](.agent/standards/code-quality/code-style.md) | Naming, component structure, TypeScript rules, Tailwind usage, import order |
| [`.agent/standards/testing/test-rules.md`](.agent/standards/testing/test-rules.md) | Coverage requirements, test types, CI quality gates, test data rules |
| [`.agent/specs/`](.agent/specs/) | Short plan per feature (`plan.md`), written before building it |

**Read these files before making significant changes.** Key points are summarized below.

### Critical Constraints

- **No business logic in the front end.** The UI fetches, displays and sends user actions to the backend.
- **No authorization decisions.** The front end shows or hides UI based on API permissions (`GET /api/session`); the backend enforces them.
- **Every endpoint is protected.** Default/fallback policy = signed in + `Authorized.TemplateUiWeb`. Data endpoints add `Policies(PermissionClaims.<Scope><Operation>)` (claims, never roles, kafli 12.3) and get 401/403/200 tests through `TemplateWebClientFactory` in `Tests/IntegrationTests/`. Never `AllowAnonymous()` on `/api`.
- **No auth data in the browser.** Session is an HttpOnly cookie. 401 → `authRecovery.ts` (reload once, then `AuthFailedNotice`); 403 → localized message. Sign-out is a form `POST` to `/api/session/signout` (`SignOutForm`), never a link or `fetch`.
- **CSRF protection is default on.** `ApiAntiforgeryMiddleware` rejects every `POST`/`PUT`/`PATCH`/`DELETE` under `/api` without a valid antiforgery token (400); there is no opt-out. `GET /api/session` issues the token (`XSRF-TOKEN` cookie), `client.ts` sends it as `X-XSRF-TOKEN`. Never change state in a `GET`; new unsafe endpoints get a 400-without-token test (`Tests/IntegrationTests/Api/AntiforgeryTestTokens.cs`). ADR 0003.
- **Development authentication handler** stays `#if DEBUG` + Development + `DevAuthentication:Enabled`. Synthetic identities only (`0101302989`, `0101303019`).
- **TypeScript `strict`**, plus `exactOptionalPropertyTypes`, `noUncheckedSideEffectImports`, `noUncheckedIndexedAccess`. No `any`, no non-null assertions (`!`). TypeScript is pinned at 5.9.3.
- **No Node.js in production.** The output is a static bundle in `wwwroot`; `wwwroot` is generated and git-ignored.
- **Named exports only.** `import/no-default-export` is on; only `vite.config.ts` is exempt.
- **No barrel files** (`index.ts` re-exports). Import directly from source files.
- **All user-visible text comes from `src/locales/`.** Add every key to both `is.ts` and `en.ts`.
- **Every new npm dependency** needs a reason in ADR 0001 (kafli 8.2.2.11).

### Tech Stack

- **.NET 10** ASP.NET Core host, **FastEndpoints** via `Directorate.Health.Library.FastEndpoints`, standard `Directorate.Health.Library.*` packages
- **React 18** + **TypeScript** + **Vite** + **Tailwind CSS v4**
- **React Router v7** (`react-router`) in browser-only mode
- **Lucide React** for icons
- **xUnit**, **Vitest**, **React Testing Library**, **axe-core** for tests; StyleCop/Sonar analyzers, **ESLint 9** + **Prettier** for quality
- Path alias: `@` → `./src` (configured in `vite.config.ts` and `tsconfig.json`)

### Source Structure

```
Clients/TemplateWebClient/   # ASP.NET host: Program.cs, Authentication/, Authorization/, Middleware/, Hosting/, Pages/ (system pages), wwwroot (generated)
Core/Configuration/          # PermissionClaims
Core/Contracts/              # API contracts (C#)
Core/Providers/              # IAuthenticatedUserProvider
Endpoints/<FeatureArea>/     # FastEndpoints, routes under /api (OverviewEndpoints, SessionEndpoints)
Managers/<FeatureArea>Manager/
DependencyInjection/         # IServiceRegistry classes
src/
├── main.tsx                 # Entry point
├── App.tsx                  # LocaleProvider + RouterProvider
├── pages/                   # Screens and routes (routes.tsx, Home.tsx); sub-folders per feature area
├── components/
│   └── Sameiginlegt/        # Shared components: Layout, LocaleProvider, AuthFailedNotice, SignOutForm
├── hooks/                   # useLocale, useIsMobile, use<Domain> data hooks (useOverview, useSession)
├── api/                     # client.ts, authRecovery.ts, antiforgery.ts + one <FeatureArea>.ts per backend feature area (Overview.ts, Session.ts)
├── types/                   # API types (mirror Core/Contracts; OpenAPI-generated where possible)
├── locales/                 # is.ts (default), en.ts, messages.ts
└── styles/                  # CSS: tailwind, theme, fonts
Tests/UnitTests/             # xUnit *.cs (mirrors the solution) and Vitest *.test.ts(x) (mirrors src/)
Tests/IntegrationTests/      # xUnit, real Program.cs pipeline in process (kafli 13.2.3); folders mirror URL paths
```

Keep React flat, with no more than three folder levels (kafli 9.5.5). ESLint `import/no-restricted-paths` enforces the layering: `components/` must not import `pages/`; `hooks/` must not import `pages/` or `components/`; `api/` must not import UI code; `types/` and `locales/` import nothing internal. In .NET, each layer is its own `.csproj`; `Tests/UnitTests/Architecture/` checks the references.

### API Layer

- `api/client.ts` handles shared concerns: same-origin URLs, headers, error handling. It throws `ApiRequestError` (see `types/api.ts`).
- `api/<FeatureArea>.ts` holds typed functions per backend feature area, named like the `Endpoints/` folder.
- Custom hooks (`hooks/use<Domain>.ts`) wrap API modules; components never call `fetch` directly.
- New endpoints go under `/api` so the SPA fallback (`MapFallbackToFile("index.html")`) does not answer them.

### Component Conventions

- **Function declarations** for components (`function Foo()`, not `const Foo = () =>`)
- Props interface named `{ComponentName}Props`, defined above the component
- Destructure props in the function signature
- Tailwind class order: layout > sizing > spacing > typography > colors > borders > effects > responsive > state
- Extract repeated styles into shared components, not `@apply` CSS

### State Management

- Use `useState`, `useReducer`, React Context. Avoid Redux, MobX, Zustand (prohibited, kafli 8.2.2.9).
- If complex state is needed, the logic belongs in the backend.

### UI Language

The default UI language is **Icelandic**, with English as the second language (kafli 10.3). `LocaleProvider` keeps `<html lang>` in sync. Translation keys are prefixed by page or component, e.g. `layout.mainNavigation`.
