# React Front-end Reference (hosted React UI)

This repository is a reference copy of the Stafræn Heilsa React front-end template ([Stafraen-Heilsa/template-repo-react-frontend](https://github.com/Stafraen-Heilsa/template-repo-react-frontend)). In Þróunarhandbók 6. útg. it is a **hosted React UI** ("hýst React-viðmót", kafli 8.2.2.2). Edition 6 removed the terms "Leið A" and "Leið B"; earlier editions called this route "Leið B". It is a thin-client presentation layer: all business logic, authorization and data live in the .NET backend API.

- It is **illustrative**. Do not copy code from it into a delivery without review.
- Start new projects from the template, not from this repository.
- Infrastructure names are placeholders (`<env>-argo-infra-repo`, `ghcr.io/<org>`, `<review-prompt-repo>`), so the deployment files do not work as-is.
- Package versions in this repository are indicative. They show which packages are used, not which versions to pin. Projects delivered to Stafræn Heilsa must use versions that include the latest security patches and must keep them current, as described in the development handbook (Þróunarhandbók) and technology policy (Tæknistefna).
- The review criteria applied to this stack are published in the `gervigreind` repository (`kóðaskil/aspnet-frontend`).

## Hosting: edition 6 requirement and the gap in this sample

**Requirement.** Þróunarhandbók 6. útg., kafli 8.2, 8.2.2.8 and 8.2.2.14: a hosted React UI is delivered as static files (HTML, JS, CSS) from `wwwroot` of the **same ASP.NET service** that provides the API it calls. That is the only permitted deployment route. The front end is part of the same solution and the same deployment as the backend. Hosting the front end outside the ASP.NET solution, on Node.js or any other stack, needs a formal exemption (kafli 8.2 and kafli 21, Undanþáguferill). In addition:

- Building the front end must be part of the .NET build. Use an MSBuild target with `BeforeTargets="Build"` that runs `npm ci` and `npm run build`, writes the output to `wwwroot` and sets `Inputs`/`Outputs` (kafli 8.2 and 8.2.2.10).
- One command, or the Run button, starts the whole solution.
- A front-end compile error stops the .NET build.
- No Node.js at runtime.

**Gap.** This sample still builds its own container: `Dockerfile` runs the Vite build and serves `dist/` with **nginx** (`nginx.conf`), and `.kube/` deploys that container on its own. That is a separate static-file container, so it does **not** meet edition 6. It was left in place for two reasons:

1. Meeting the requirement means moving this code into the ASP.NET service that hosts the API. A separate repository cannot do that alone.
2. Wrapping it in a stand-alone ASP.NET static-file host would still be a separate deployment from the backend, so it would not meet the rule either.

The Dockerfile also builds inside Docker, whereas the handbook expects CI to build and Docker only to package (Viðaukar 6.5).

**What to do in a real project:**

1. Put this front end (`package.json`, `src/`, `Tests/`, config files) into the ASP.NET project that serves the API.
2. Set Vite `build.outDir` to that project's `wwwroot`.
3. Add the MSBuild target described above.
4. In ASP.NET, use `UseStaticFiles()` and `MapFallbackToFile("index.html")`.
5. Delete `Dockerfile`, `nginx.conf` and the separate `.kube` deployment for the UI.
6. Record the choice of a hosted React UI, and the TypeScript version, in an ADR (kafli 8.2.2.2 and 8.2.2.10).

The AI review prompt (`kóðaskil/aspnet-frontend`) correctly rates a separate static-file container as Critical.

## Tech Stack

- React 18, TypeScript (strict), Vite, Tailwind CSS v4
- React Router v7, browser-only (declarative) mode. Client-side routing is allowed only in a hosted React UI with an ADR (kafli 8.2.2.4).
- Radix UI primitives (shadcn/ui pattern) for UI components; Lucide React for icons
- Localization: a small typed dictionary in `src/locales/` (Icelandic and English, kafli 10.3), with no i18n library
- Quality: ESLint 9 flat config, Prettier, Vitest + React Testing Library, axe-core (kafli 8.2.2.8; Viðaukar 15.3)

## Getting Started

Requires Node.js 22.12 or newer.

```bash
npm ci                 # Install the exact locked dependencies
npm run dev            # Start the Vite dev server
npm run lint           # ESLint, warnings fail the run (Viðaukar 15.4)
npm run format:check   # Prettier formatting check
npm test               # Vitest + React Testing Library with coverage (>= 65% total)
npm run typecheck      # tsc --noEmit
npm run build          # Type-check, then production build (static bundle, no source maps)
```

## Project Structure

Folders follow Þróunarhandbók 6. útg., kafli 9.5.5 and Viðaukar 16.4 (flat, no more than three levels):

```
src/
├── main.tsx                 # Entry point
├── App.tsx                  # Locale provider + router
├── pages/                   # Screens and routing (routes.tsx, Home.tsx)
├── components/
│   └── Sameiginlegt/        # Components shared across feature areas (Layout, LocaleProvider, shadcn/ui)
├── hooks/                   # Custom hooks (useLocale, useIsMobile)
├── api/                     # Calls to the .NET backend (client.ts; one file per feature area)
├── types/                   # TypeScript types, generated from OpenAPI where possible
├── locales/                 # is.ts, en.ts, messages.ts
└── styles/                  # Tailwind, theme and font CSS
Tests/
└── UnitTests/               # Vitest tests, mirroring src/
```

Name sub-folders of `pages/`, `components/` and `api/` after the backend feature areas (`Endpoints/` or `Controllers/`). `eslint.config.js` enforces the layering with `import/no-restricted-paths`: `pages/` may import `components/`, `hooks/` and `api/`, but not the other way round.

## Architecture Guidelines

Detailed architecture and coding policies are in the `.agent/` folder:

- [`.agent/architecture.md`](.agent/architecture.md): front-end layer structure, API design, data flow
- [`.agent/tech-stack.md`](.agent/tech-stack.md): approved and prohibited technologies
- [`.agent/code-style.md`](.agent/code-style.md): naming, component structure, TypeScript, Tailwind conventions
- [`.agent/test-rules.md`](.agent/test-rules.md): coverage requirements, test types, CI quality gates

## Using as a Template

When creating a new front-end project from this template:

1. Read "Hosting" above. The React code belongs in the ASP.NET service that serves your API.
2. Find and replace `TEMPLATE-ui-web` with your service name.
3. Update the `index.html` title and `layout.appName` in `src/locales/`.
4. Update the `CLAUDE.md` project overview.
5. Add your domain pages, API modules (`src/api/<FeatureArea>.ts`), types and strings (both `is.ts` and `en.ts`).
6. Remove any `src/components/Sameiginlegt/` primitives you do not use, together with their npm packages. Each remaining dependency must be justified (kafli 8.2.2.11).
