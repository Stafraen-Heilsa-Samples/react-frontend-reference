# Product Roadmap

## Phase 1: Edition 6 hosting (done)
- One ASP.NET (.NET 10) solution that serves the API and the React UI from `wwwroot`
- MSBuild target that runs `npm ci` and `npm run build` during `dotnet build`
- `GET /api/overview` (FastEndpoints) called by the Home page through `src/api/Overview.ts`
- Docker image packages `dotnet publish` output only; one `.kube` chart
- Unused shadcn/ui primitives and their packages removed; ADR 0001 records the remaining choices

## Phase 2: Next
- Generate `src/types/` from the OpenAPI document (`/swagger/v1/swagger.json`) in the build
- Add the buyer's standard authentication (cookie-based, Island.is) to the hosting service
- Move to ESLint 10 when the React, jsx-a11y and import plugins support it
