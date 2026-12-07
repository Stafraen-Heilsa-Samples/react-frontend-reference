# Tech Stack — React Thin Client

> **Sources:** Tæknistefna SH, 3. útg. (January 2027); Þróunarhandbók SH, 6. útg. (January 2027); Handbók um afhendingu hugbúnaðar SH, 1. útg. (January 2027)
> **Premise:** Frontend code is built exclusively with AI development tools and must be simple enough for full reconstruction in very short time.

---

## 1. Approved Stack — Frontend

| Component | Choice | Notes |
|-----------|--------|-------|
| **Language** | TypeScript (`strict: true`) | Only permitted language on the frontend |
| **UI framework** | React | Only permitted SPA framework |
| **Backend communication** | REST API + JSON | All data fetched/sent via .NET API |
| **API documentation** | OpenAPI (Swagger) | Frontend builds against a documented contract |
| **Accessibility** | WCAG 2.2 AA + selected AAA | WAI-ARIA attributes mandatory |

### Runtime

- **No Node.js in production.** The React frontend is a statically built bundle served from `wwwroot` of the ASP.NET service that hosts the API (`Clients/TemplateWebClient`). That is the only permitted deployment route (Þróunarhandbók 6. útg., kafli 8.2.2.14). See `.agent/standards/deployment/hosting.md`.
- **Built by the .NET build.** An MSBuild target (`BeforeTargets="Build"`) runs `npm ci` and `npm run build`; a TypeScript error fails `dotnet build` (kafli 8.2.2.10). Node.js is needed on developer machines and in CI only.
- **No runtime CDNs.** All libraries are bundled and served from the same origin as the solution (kafli 8.2.2.9).

## 1a. Approved Stack — Hosting service (.NET)

| Component | Choice | Notes |
|-----------|--------|-------|
| **Runtime** | .NET 10 (LTS), ASP.NET Core | One service: API + static React UI |
| **API style** | FastEndpoints (REPR) under `/api`, via `Directorate.Health.Library.FastEndpoints` | OpenAPI at `/swagger` |
| **Layout** | `Clients/`, `Core/Configuration/`, `Core/Contracts/`, `Core/Providers/`, `Endpoints/`, `Managers/`, `DependencyInjection/`, `Tests/` (Viðaukar 16.1) | One `.csproj` per layer |
| **Standard libraries** | `Directorate.Health.Library.*` (AspMiddleware, Serilog, HealthChecks, Prometheus, FastEndpoints, FastEndpoints.VersionEndpoint, StandardProviders), `Digital.Health.Library.DependencyInjection` | Viðaukar 12 |
| **Authentication** | `Directorate.Health.Library.CoreAuthentication`, `.IslandIsAuthentication`, `.SagaAuthentication`: Ísland.is/Saga sign-in, token exchange, HttpOnly cookie session | Viðaukar 12.6, kafli 12.2–12.4, ADR 0002 |
| **Authorization** | Claims `Authorized.<App>` (default/fallback policy) and `<Scope>-<Operation>` per endpoint | kafli 12.3 |
| **Tests** | xUnit, FluentAssertions, Moq, `Directorate.Health.Library.UnitTestFramework` | `Tests/UnitTests/` |
| **Quality** | StyleCop, SonarAnalyzer, .NET analyzers, `TreatWarningsAsErrors`, IDE0130 as error | `Directory.Build.props`, `.editorconfig` |

---

## 2. DOs — What you MUST do

### TypeScript & Code Quality

- **DO** set `strict: true` in `tsconfig.json` — no implicit any, null, or undefined
- **DO** type all props, state, API responses, and event handlers
- **DO** use discriminated unions for complex states (e.g. loading / success / error)
- **DO** keep components small and focused — one purpose per component
- **DO** auto-generate types from the OpenAPI schema where possible

### Architecture & Design

- **DO** keep the frontend as a thin presentation layer — no business logic
- **DO** fetch all data from the .NET backend API — the frontend is a thin client
- **DO** let the backend handle all authorization — the frontend displays but never enforces
- **DO** handle all form submissions as API calls, not `<form action>`
- **DO** use React error boundaries to catch UI errors
- **DO** have loading, success, and error states for every API call
- **DO** follow KISS, DRY, and YAGNI — radically simple

### Accessibility (WCAG)

- **DO** use semantic HTML (`<main>`, `<nav>`, `<button>`, `<label>`)
- **DO** add `aria-*` attributes where semantic HTML is insufficient
- **DO** ensure keyboard accessibility on all interactive elements
- **DO** test with a screen reader (e.g. NVDA, VoiceOver) before every release
- **DO** run automated accessibility tests in CI: axe-core in the Vitest suite and `eslint-plugin-jsx-a11y` as errors (Viðaukar 15.3.2; kafli 14.3)
- **DO** meet WCAG AA contrast ratio requirements

### Security

- **DO** never store tokens or secrets in source code
- **DO** sanitize all data before rendering to prevent XSS
- **DO** never send sensitive data in query parameters — use the request body
- **DO** rely exclusively on the backend for authorization decisions

### AI Crafting & Reconstructability

- **DO** build frontend code with AI development tools (Claude, Cursor, Devin, etc.)
- **DO** keep the codebase simple enough for full reconstruction in very short time
- **DO** avoid deep component trees and complex state management patterns
- **DO** document which AI tools were used during development

---

## 3. DON'Ts — What you MUST NOT do

### Strictly prohibited — frameworks & runtime

| Prohibited | Reason |
|------------|--------|
| **Angular, Vue, Svelte** | Not part of the approved tech stack |
| **Next.js, Remix, Gatsby, Astro** | Node.js-based meta-frameworks — prohibited |
| **Node.js in production** | No Node.js runtime in the production environment |
| **NestJS, Express, Fastify** | Backend work is exclusively in .NET/C# |
| **JavaScript (not TypeScript)** | TypeScript strict mode only |
| **Redux, Zustand, MobX, Recoil** | External state libraries prohibited (kafli 8.2.2.9) |
| **Material UI, Ant Design, Chakra UI** | Extensive third-party UI libraries prohibited (kafli 8.2.2.9) |
| **TanStack Query, Apollo, SWR** | Prohibited unless justified and approved; TanStack Query only as a response cache recorded in an ADR (kafli 8.2.2.5, 8.2.2.9) |
| **Runtime CDNs** | All libraries served from the same origin (kafli 8.2.2.9) |
| **Hosting outside the ASP.NET service** (separate nginx/Node container, separate UI deployment) | Needs a formal exemption (kafli 8.2, 8.2.2.14) |

### Strictly prohibited — architecture & patterns

| Prohibited | Reason |
|------------|--------|
| **Business logic in the frontend** | All logic belongs in the .NET backend |
| **Authorization in the frontend** | Frontend displays permissions — backend enforces them |
| **Direct database connections** | Frontend communicates only with the REST API |
| **Server-side rendering via Node** | Frontend is a static build, not a Node SSR process |
| **GraphQL, tRPC, or similar** | REST API + JSON is the baseline |

### Strictly prohibited — security

| Prohibited | Reason |
|------------|--------|
| **Tokens/secrets in code** | Never in source code or environment files committed to repo |
| **Custom auth solutions** | Use only recognized, stable libraries |
| **Health data in console.log** | Sensitive data must never be logged on the frontend |
| **Unsanitized data rendered to DOM** | XSS prevention — sanitize everything |

### Strictly prohibited  (red flags)

| Prohibited | Why |
|-------|-----|
| **Heavy state management (e.g. Redux Saga)** | Increases complexity, reduces reconstructability |
| **Deeply nested component trees (>4-5 levels)** | Hinders reconstruction and maintenance |
| **Third-party UI libraries not in active LTS** | Obsolescence risk, framework churn |
| **CSS-in-JS runtime libraries** | Unnecessary complexity; plain CSS/CSS Modules suffice |
| **Custom routing frameworks** | Use a recognized, maintained library |

---

## 4. Approved Libraries

Runtime dependencies in `package.json` today. Each one is justified in `Docs/adr/0001-hosted-react-ui.md` (kafli 8.2.2.11).

| Library | Purpose |
|---------|---------|
| React 18 (`react`, `react-dom`) | UI framework |
| React Router v7 (`react-router`) | Client-side routing, browser-only (declarative) mode; allowed in a hosted React UI only with an ADR (kafli 8.2.2.4) |
| Lucide React | Icon library |
| Own typed dictionary (`src/locales/`) | Localization, Icelandic + English (kafli 10.3). No i18n library. |

Build-time only (bundled or compiled away, not shipped as separate runtime code): TypeScript 5.9.3 (pinned, recorded in the ADR), Vite, Tailwind CSS v4.

The shadcn/ui primitives (Radix UI, cmdk, vaul, sonner, react-hook-form, date-fns, clsx, tailwind-merge, class-variance-authority and others) were removed because nothing used them. Add a primitive back only when a screen needs it, together with its package and an ADR entry.

### Development and CI only (never in production)

| Tool | Purpose |
|------|---------|
| ESLint 9 (flat config) + `@eslint/js`, `typescript-eslint` (strict-type-checked, stylistic-type-checked) | Base ruleset (Viðaukar 15.3.1) |
| `eslint-plugin-import` (`no-restricted-paths`) + `eslint-import-resolver-typescript` | Layering rules (kafli 9.5.5) |
| `eslint-plugin-react`, `eslint-plugin-react-hooks`, `eslint-plugin-jsx-a11y` | React rules, all as errors (Viðaukar 15.3.2) |
| Prettier | Formatting, checked separately; no layout rules in ESLint (Viðaukar 15.3.1) |
| Vitest + React Testing Library + jsdom | Unit and component tests (kafli 8.2.2.8) |
| axe-core | Automated accessibility checks inside the tests (kafli 14.3) |

ESLint 9 is used because `eslint-plugin-react`, `eslint-plugin-jsx-a11y` and `eslint-plugin-import` do not yet support ESLint 10. Move to ESLint 10 when they do (Viðaukar 15.3.1 asks for a supported major version).

Every non-default dependency must be justified and documented (kafli 8.2.2.11). Remove unused components and their packages from delivered projects.
