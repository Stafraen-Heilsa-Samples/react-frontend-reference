# Plan: authentication and authorization

Goal: replace the anonymous sample with the buyer's standard sign-in and claims-based authorization (Þróunarhandbók 6. útg., kafli 12.2–12.4), following the pattern of the buyer's own React-hosting applications where it fits edition 6.

## Steps

1. Server: `AddMultiAuthentication` + Ísland.is and Saga with token exchange + cookie session (`Program.cs`).
2. Policies: application access as default and fallback; one `<Scope>-<Operation>` policy per permission (`Core/Configuration`, `Authorization/AuthorizationPolicies.cs`). `GET /api/overview` requires `Overview-Read`.
3. `ApiUnauthorizedMiddleware`: unauthenticated `/api` → 401. Cookie scheme: forbidden `/api` → 403, not a redirect.
4. `GET /api/session` (name and permissions, never the national id) and `GET /api/session/signout`.
5. Anonymous system pages: `/accessdenied`, `/signedout`, `/Error` (Razor, no bundle).
6. UI: 401 → reload once, then `AuthFailedNotice`; 403 → message; header shows the user and a sign-out link. Strings in `is.ts` and `en.ts`.
7. Local runs: `#if DEBUG` development authentication handler with three gates; Release-absence architecture test.
8. Tests: real pipeline with `TestAuthenticationHandler` (401 / 403 / 200), middleware and provider unit tests, Vitest for recovery and notice.
9. Docs: ADR 0002, README, CLAUDE.md, `.agent/standards/security/authentication.md`, per-folder READMEs.

## Done when

`dotnet build` (0 warnings), `dotnet test`, `npm run lint|format:check|typecheck|test` pass; NuGet and npm audit clean; `dotnet run` with the development handler serves `/` and `/api/overview`.
