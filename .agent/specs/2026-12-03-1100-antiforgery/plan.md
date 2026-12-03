# Plan: antiforgery (CSRF) protection

Goal: every state-changing `/api` request is protected against cross-site request forgery by default, before the first mutating endpoint is added (Þróunarhandbók 6. útg., kafli 12.1 and 12.4; CWE-352).

## Steps

1. `ApiAntiforgeryMiddleware` after `UseAuthorization()`: `POST`/`PUT`/`PATCH`/`DELETE` under `/api` without a valid token → 400 ProblemDetails. No opt-out.
2. `GET /api/session` issues the token pair: HttpOnly `__Host-Antiforgery` cookie + readable `XSRF-TOKEN` cookie (Secure, `SameSite=Strict`).
3. Sign-out becomes `POST /api/session/signout`; the UI posts a form with `__RequestVerificationToken`.
4. `src/api/antiforgery.ts` + `client.ts`: `X-XSRF-TOKEN` on unsafe methods only; 400 is thrown, never retried.
5. Tests: integration (400 without token, success with it, `GET` unaffected, sign-out), middleware unit tests, Vitest.
6. Docs: ADR 0003, ADR 0002, README, CLAUDE.md, `.agent/standards/security/authentication.md`, roadmap.

## Done when

`dotnet build` (0 warnings), `dotnet test`, `npm run lint|format:check|typecheck|test` pass; `npm audit` clean; `dotnet run` with the development handler: `GET /api/session` sets `XSRF-TOKEN`, `POST /api/session/signout` without the header → 400, with header and cookie → 302.
