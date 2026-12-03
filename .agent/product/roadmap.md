# Product Roadmap

## Phase 1: Edition 6 hosting (done)
- One ASP.NET (.NET 10) solution that serves the API and the React UI from `wwwroot`
- MSBuild target that runs `npm ci` and `npm run build` during `dotnet build`
- `GET /api/overview` (FastEndpoints) called by the Home page through `src/api/Overview.ts`
- Docker image packages `dotnet publish` output only; one `.kube` chart
- Unused shadcn/ui primitives and their packages removed; ADR 0001 records the remaining choices

## Phase 2: Authentication and authorization (done)
- Ísland.is and Saga sign-in with token exchange and an HttpOnly cookie session (CoreAuthentication, IslandIsAuthentication, SagaAuthentication)
- `<Scope>-<Operation>` claim policies; `GET /api/overview` requires `Overview-Read`; `GET /api/session` and sign-out
- 401 recovery and a localized notice in the UI; development-only authentication handler with a Release-absence test; ADR 0002
- Antiforgery (CSRF) on every unsafe `/api` request, default on; sign-out as `POST`; ADR 0003

## Phase 3: Next
- Generate `src/types/` from the OpenAPI document (`/swagger/v1/swagger.json`) in the build
- Move to ESLint 10 when the React, jsx-a11y and import plugins support it
