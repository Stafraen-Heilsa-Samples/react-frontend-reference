# Plan: host the React UI in the ASP.NET service

## Goal and scope
Meet Þróunarhandbók 6. útg., kafli 8.2.2.14: serve the React UI from `wwwroot` of the same ASP.NET service that provides its API, and make the front-end build part of the .NET build (kafli 8.2.2.10). Out of scope: authentication, database access.

## Approach
1. Add a .NET 10 solution in the SH layout: `Clients/TemplateWebClient` (host), `Core/Contracts`, `Endpoints/OverviewEndpoints`, `Managers/OverviewManager`, `DependencyInjection/DependencyInjection`, `Tests/UnitTests`.
2. Keep the React source in the repository root (Viðaukar 16.1, 16.4); set Vite `build.outDir` to the client project's `wwwroot`.
3. MSBuild targets: `NpmInstall` + `BuildFrontend` (`BeforeTargets="Build"`, `Inputs`/`Outputs`) and `PublishFrontend`.
4. Replace the demo Home page text with a real call to `GET /api/overview`.
5. Delete nginx, the old Dockerfile and the separate UI chart; package `dotnet publish` output; align workflows with the dotnet-frontend-reference sample.
6. Remove unused shadcn/ui primitives and packages; record decisions in `Docs/adr/0001-hosted-react-ui.md`.

## Assumptions and open decisions
- Edition 6 does not say where `package.json` sits relative to the `.csproj`; Viðaukar 16.1 lists `eslint.config.js` and the Prettier config as root files, so the React source stays in the root.
- Fonts are bundled from the `@fontsource/ibm-plex-sans` package; no runtime CDN (kafli 8.2.2.9).

## How we verify
- `dotnet build` runs the npm build; a deliberate TypeScript error fails it.
- `dotnet test`, `npm run lint`, `npm run format:check`, `npm test`, `npm run typecheck` pass.
- `dotnet run` serves `/` (index.html) and `/api/overview` (JSON) on one origin.
