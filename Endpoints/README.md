# Endpoints

The outermost request layer: FastEndpoints (REPR) under `/api`, one project per feature area (Þróunarhandbók 6. útg., Viðaukar 16.1). Endpoints validate input, call `Managers/` and return contracts from `Core/Contracts/`.

| Project | Routes | Authorization |
|---------|--------|---------------|
| `OverviewEndpoints/` | `GET /api/overview` | `Overview-Read` |
| `SessionEndpoints/` | `GET /api/session` (also issues the antiforgery token), `POST /api/session/signout` | Application access (default policy) |

## Rules

- Every endpoint that reads or writes data names its permission: `Policies(PermissionClaims.<Scope><Operation>)` (kafli 12.3). No `AllowAnonymous()`, no roles.
- `POST`, `PUT`, `PATCH` and `DELETE` need the antiforgery token; `ApiAntiforgeryMiddleware` checks it for every `/api` route and answers 400 without it (ADR 0003). There is no opt-out. Never change state in a `GET`.
- Document 401 and 403 in `Description(...)` so the OpenAPI document states the access control (Viðaukar 17.1).
- Name the folders in `src/api/`, `src/pages/` and `src/components/` after these feature areas (Viðaukar 16.4).
