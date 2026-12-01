# ADR 0001: Hosted React UI served by the ASP.NET API service

- **Status:** Accepted (sample). A delivered project must have its own ADR approved by the buyer before development starts (Þróunarhandbók 6. útg., kafli 8.2.2.4).
- **Date:** 2026-12-01
- **Format:** kafli 15.2.2 (Í tengslum við / standandi frammi fyrir / ákváðum við / hafandi skoðað / til að ná fram / vitandi það að)

## Contents

- [1. Presentation layer: hosted React UI](#1-presentation-layer-hosted-react-ui)
- [2. Build route and source location](#2-build-route-and-source-location)
- [3. TypeScript version](#3-typescript-version)
- [4. Client-side routing](#4-client-side-routing)
- [5. Runtime dependencies](#5-runtime-dependencies)

## 1. Presentation layer: hosted React UI

**In the context of** the TEMPLATE UI web front end, **facing** the edition 6 rule that a front end is part of an ASP.NET solution and that the choice of presentation layer is recorded in an ADR (kafli 8.2, 8.2.2.2), **we decided** on a *hosted React UI*: a whole React application delivered as static files from `wwwroot` of `Clients/TemplateWebClient`, the same ASP.NET service that provides the API it calls (`/api/...`, FastEndpoints). There is one solution, one build, one container and one Kubernetes chart (kafli 8.2.2.14). **Having considered** HTMX and Razor Pages (the default; rejected here only because this repository is the React reference sample), React islands inside Razor pages (no client-side routing or bundling allowed, kafli 8.2.2.3) and a separate nginx container for the UI (needs a formal exemption, kafli 8.2), **to achieve** a single deployable unit with no Node.js at runtime and same-origin API calls, **accepting that** the conditions in kafli 8.2.2.7 apply in full: AI-built front-end code, a written declaration (kafli 8.2.2.13), a maintained `.agent/` folder, and no business logic or authorization decisions in the browser.

## 2. Build route and source location

**In the context of** building the UI, **facing** kafli 8.2.2.10 (front-end build inside the .NET build, one command starts everything, a front-end error stops the build, record the route in an ADR), **we decided** on the *MSBuild target that calls npm*: `BuildFrontend` in `TemplateWebClient.csproj` runs with `BeforeTargets="Build"`, depends on `NpmInstall` (`npm ci`), runs `npm run build` (`tsc --noEmit && vite build`) and has `Inputs`/`Outputs` so it only runs when front-end files change. `PublishFrontend` adds the generated `wwwroot` files to `dotnet publish`, without source maps. The React source (`package.json`, `src/`, `Tests/`, `eslint.config.js`, Prettier config) stays in the repository root, because Viðaukar 16.1 lists `eslint.config.js` and the Prettier config as root files and names `src/` as allowed root code; Vite writes to `Clients/TemplateWebClient/wwwroot`. **Having considered** `Microsoft.AspNetCore.SpaProxy` (development only, sends the browser to another origin) and `Microsoft.TypeScript.MSBuild` (for React islands, no bundling), and putting the React source inside the project folder (`Clients/TemplateWebClient/ClientApp/`, which would move the ESLint and Prettier configs out of the root), **to achieve** `dotnet build`, `dotnet run` and the IDE Run button building everything, **accepting that** Node.js 22.12 or newer is needed on developer machines and CI agents (never at runtime), and that the Vitest files share `Tests/UnitTests/` with the xUnit project.

## 3. TypeScript version

**In the context of** reproducible builds, **facing** the rule that the TypeScript version used for compilation is recorded in an ADR and pinned (kafli 8.2.2.10), **we decided** on **TypeScript 5.9.3**, pinned exactly in `package.json` and locked in `package-lock.json`, with `strict` and the extra flags in Viðaukar 15.5.2 and 15.5.3. **Having considered** a caret range (`^5.9.3`, not reproducible without the lock file) and moving to a newer major version in the same change (it must first be checked against the `typescript-eslint` version in use), **to achieve** the same compiler on every machine and in CI, **accepting that** upgrades are a deliberate change to `package.json`, this ADR and the lock file.

## 4. Client-side routing

**In the context of** navigation inside the UI, **facing** kafli 8.2.2.4 (client-side routing only in a hosted React UI with an ADR) and the ban on React Router framework mode (kafli 8.2.2.9), **we decided** to use **React Router v7 (`react-router`) in browser-only declarative mode** (`createBrowserRouter` + `RouterProvider`, route table in `src/pages/routes.tsx`). The server answers unknown paths with `index.html` (`MapFallbackToFile`), while unknown `/api/*` and `/system/*` paths return 404. **Having considered** server-side routing with one page per Razor page (that is the HTMX route) and a hand-written router (custom routing frameworks are discouraged), **to achieve** deep links and reloads that work without Node.js, **accepting that** no state may live only in the router: reloading a page must lose nothing that cannot be fetched again from the server (kafli 8.2.2.5).

## 5. Runtime dependencies

**In the context of** keeping the UI easy to rebuild (kafli 8.2.2.11: as few non-default dependencies as possible, each one justified), **facing** a template that shipped about 45 shadcn/ui primitives and their packages, none of them used, **we decided** to remove all unused primitives and their packages (Radix UI, cmdk, vaul, sonner, react-hook-form, react-day-picker, date-fns, embla-carousel-react, input-otp, react-resizable-panels, clsx, tailwind-merge, class-variance-authority, tw-animate-css). The remaining runtime dependencies are:

| Package | Why it stays |
|---------|--------------|
| `react`, `react-dom` | The approved framework (kafli 8.2.2.8) |
| `react-router` | Client-side routing, decision 4 |
| `lucide-react` | Icons in the navigation; tree-shaken SVG components, no runtime CDN. Replacing it means hand-copying SVG files |
| `@fontsource/ibm-plex-sans` | The IBM Plex Sans font files, bundled into `wwwroot` so no font is loaded from a CDN at runtime (kafli 8.2.2.9) |

No Radix UI or shadcn/ui code remains. **Having considered** keeping the primitives "for later" (adds unreviewed code and update work) and dropping `lucide-react` for inline SVG (more hand-written markup), **to achieve** a small, reviewable dependency list, **accepting that** a screen that later needs an accessible primitive (dialog, menu) adds it back with its package and an entry in this ADR.
