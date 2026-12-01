# React Front-end Reference (hosted React UI)

This repository is a reference copy of the Stafræn Heilsa React front-end template ([Stafraen-Heilsa/template-repo-react-frontend](https://github.com/Stafraen-Heilsa/template-repo-react-frontend)). In Þróunarhandbók 6. útg. it is a **hosted React UI** ("hýst React-viðmót", kafli 8.2.2.2). Edition 6 removed the terms "Leið A" and "Leið B"; earlier editions called this route "Leið B".

One ASP.NET (.NET 10) service is both the API and the host of the UI. The React UI is a thin presentation layer built into `wwwroot` of that service; all business logic, authorization and data stay in .NET. The Home page shows a small service overview that it fetches from `GET /api/overview`.

- It is **illustrative**. Do not copy code from it into a delivery without review.
- Start new projects from the template, not from this repository.
- Infrastructure names are placeholders (`<env>-argo-infra-repo`, `ghcr.io/<org>`, `<vault-role>`, `<review-prompt-repo>`), so the deployment files do not work as-is.
- Package versions in this repository are indicative. They show which packages are used, not which versions to pin. Projects delivered to Stafræn Heilsa must use versions that include the latest security patches and must keep them current, as described in the development handbook (Þróunarhandbók) and technology policy (Tæknistefna).
- The review criteria applied to this stack are published in the `gervigreind` repository (`kóðaskil/aspnet-frontend`).

See the [detailed documentation](Docs/INDEX.md) for the architecture decision record and related documents.

## Hosting

The solution meets kafli 8.2.2.14 and 8.2.2.10 as follows:

- **Same service, same deployment.** `Clients/TemplateWebClient` serves the built UI with `UseStaticFiles()` and `MapFallbackToFile("index.html")`, and the API with FastEndpoints under `/api`. One Docker image, one chart in `.kube/`. No nginx, no Node.js at runtime.
- **Front-end build inside the .NET build.** `TemplateWebClient.csproj` has an MSBuild target, `BuildFrontend`, with `BeforeTargets="Build"`. It runs `npm ci` (only when `package-lock.json` changed) and `npm run build` (`tsc --noEmit && vite build`) and writes to `Clients/TemplateWebClient/wwwroot`. `Inputs`/`Outputs` keep it incremental.
- **A front-end error fails the build.** A TypeScript error stops `dotnet build` with `error TS....` and `MSB3073`.
- **One command starts everything.** `dotnet run --project Clients/TemplateWebClient`, or the Run button in Visual Studio or Rider.
- **Publish and Docker.** A `PublishFrontend` target adds the generated files to `dotnet publish` (without source maps). The `Dockerfile` only packages that publish output (Viðaukar 6.5); CI does the build.

The choice of a hosted React UI, the build route, the TypeScript version (5.9.3), client-side routing and the remaining dependencies are recorded in [ADR 0001](Docs/adr/0001-hosted-react-ui.md).

## Tech Stack

- **Host and API:** .NET 10 (LTS), ASP.NET Core, FastEndpoints (REPR) through `Directorate.Health.Library.FastEndpoints`; standard `Directorate.Health.Library.*` packages for logging (Serilog, ECS), tracing, health checks (`/system/alive`, `/system/ready`), metrics (`/system/metrics`) and `/api/version`; OpenAPI at `/swagger`
- **UI:** React 18, TypeScript 5.9.3 (strict), Vite, Tailwind CSS v4
- **Routing:** React Router v7, browser-only (declarative) mode. Client-side routing is allowed only in a hosted React UI with an ADR (kafli 8.2.2.4).
- **Icons:** Lucide React. No shadcn/ui or Radix UI code remains (kafli 8.2.2.11).
- **Localization:** a small typed dictionary in `src/locales/` (Icelandic and English, kafli 10.3), with no i18n library
- **Quality:** StyleCop, SonarAnalyzer and .NET analyzers with warnings as errors; ESLint 9 flat config, Prettier; xUnit, Vitest + React Testing Library, axe-core (kafli 8.2.2.8; Viðaukar 15.3)

## Overview

```
Browser ──GET /, /assets/*──▶ Clients/TemplateWebClient ── wwwroot/ (built React UI)
        ──GET /api/overview──▶   FastEndpoints ─▶ Endpoints/OverviewEndpoints ─▶ Managers/OverviewManager
```

The UI calls the API on the same origin with relative paths (`src/api/client.ts`), so there is no CORS setup and no API base URL to configure.

## External dependencies

None at runtime in this sample: no database and no other services. Restoring the .NET packages needs access to the Stafræn Heilsa NuGet feed (`https://nuget.pkg.github.com/Stafraen-Heilsa/index.json`).

## Deviations from the handbook

- **No authentication.** `GET /api/overview` is anonymous so the sample runs without an identity provider. A delivered solution must use the buyer's authentication and authorization (kafli 12.2 and 12.3, Island.is with cookie authentication, as in the dotnet-frontend-reference sample) and put every endpoint behind it.
- **ESLint 9.** ESLint 9 is end of life, but `eslint-plugin-react`, `eslint-plugin-jsx-a11y` and `eslint-plugin-import` do not support ESLint 10 yet (Viðaukar 15.3.1).

## Build, run and test

Requires the .NET 10 SDK, Node.js 22.12 or newer (build and CI only) and access to the NuGet feed above.

```bash
# .NET: builds the API and the React UI (the MSBuild target runs npm ci and npm run build)
dotnet build TemplateUiWeb.sln
dotnet test TemplateUiWeb.sln

# Run everything: UI on https://localhost:5001/ (or http://localhost:5000/), API under /api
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
├── Clients/TemplateWebClient/     # Composition root: API + static UI host, MSBuild front-end targets
│   └── wwwroot/                   # Generated by `npm run build`, git-ignored
├── Core/Contracts/                # Request/response contracts (OverviewResponse)
├── Endpoints/OverviewEndpoints/   # FastEndpoints (REPR), one folder per feature area
├── Managers/OverviewManager/      # Flow and rules behind the endpoints
├── DependencyInjection/           # IServiceRegistry classes for the standard libraries
├── Tests/UnitTests/               # xUnit (*.cs) and Vitest (*.test.ts[x]) side by side
├── Docs/                          # INDEX.md and ADRs
├── src/                           # React UI
│   ├── main.tsx, App.tsx          # Entry point, locale provider + router
│   ├── pages/                     # Screens and routes (routes.tsx, Home.tsx)
│   ├── components/Sameiginlegt/   # Shared components (Layout, LocaleProvider)
│   ├── hooks/                     # useLocale, useIsMobile, useOverview
│   ├── api/                       # client.ts + one file per backend feature area (Overview.ts)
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
- [`.agent/standards/code-quality/code-style.md`](.agent/standards/code-quality/code-style.md): naming, component structure, TypeScript, Tailwind
- [`.agent/standards/testing/test-rules.md`](.agent/standards/testing/test-rules.md): coverage, test types, CI quality gates
- [`.agent/specs/`](.agent/specs/): short plans per feature

## Using as a Template

1. Find and replace `TEMPLATE-ui-web` (service, image and chart name) and `TemplateUI` / `TemplateWebClient` / `TemplateUiWeb` (.NET names) with your service name.
2. Update the `index.html` title and `layout.appName` in `src/locales/`.
3. Update the `CLAUDE.md` project overview and `.agent/product/`.
4. Add feature areas in pairs: `Endpoints/<FeatureArea>/` + `Managers/` in .NET, `src/api/<FeatureArea>.ts`, `src/types/`, pages and strings (both `is.ts` and `en.ts`) in React.
5. Add the buyer's authentication before any real data is served.
6. Add every new npm dependency to ADR 0001 with a reason (kafli 8.2.2.11).
