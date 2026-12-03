# Authentication and authorization

Decision records: `Docs/adr/0002-authentication-and-authorization.md`, `Docs/adr/0003-antiforgery.md`. Handbook: Þróunarhandbók 6. útg., kafli 12.1–12.4, 8.2.2.5; Viðaukar 12.6.

## Sign-in (server only)

Registered in `Clients/TemplateWebClient/Program.cs`, `AddAuthentication`:

```csharp
builder.Services
       .AddMultiAuthentication()                                        // CoreAuthentication: picks cookie, Saga or Ísland.is per request
       .AddIslandIsAuthenticationWithTokenExchange(configuration, ApplicationName)
       .AddSagaTokenAuthentication(configuration, ApplicationName, sagaTokenExchangeName)
       .AddCookieAuthentication(configuration, ApiCookieAuthenticationEvents.AnswerApiRequestsWithStatusCodes);
```

- Use only these buyer libraries. No hand-written OpenID Connect, JWT validation or token storage.
- The browser holds only the HttpOnly session cookie. Never put a token, national id or permission list in `localStorage`; React code never sees a token.
- Pipeline order: `UseRouting` → `UseSession` → tracing → health/metrics → `UseAuthentication` → `ApiUnauthorizedMiddleware` → `UseAuthorization` → `ApiAntiforgeryMiddleware` → endpoints → Razor pages → React fallback.

## Authorization

- Default and fallback policy: authenticated + `Authorized.<ApplicationName>`. Everything is protected unless marked anonymous.
- Anonymous on purpose, and nothing else: `/accessdenied`, `/signedout`, `/Error`, `/assets/*`, `/system/*`.
- Permissions are claims named `<Scope>-<Operation>` (`Read`/`Write`), defined in `Core/Configuration/Authorization/PermissionClaims.cs`. Each one has a policy of the same name.
- Every endpoint that reads or writes data names its permission: `Policies(PermissionClaims.OverviewRead);`. Never `AllowAnonymous()` on an `/api` endpoint, never roles.
- Adding a permission: add the constant and add it to `PermissionClaims.All`, use it in the endpoint, add a 403 test, ask the buyer to register the claim.

## Antiforgery (CSRF)

- `ApiAntiforgeryMiddleware` validates the ASP.NET Core antiforgery token on every `POST`, `PUT`, `PATCH` and `DELETE` under `/api` and answers 400 ProblemDetails without it. Default on, decided by method and path. Never add an opt-out, never skip it for an endpoint, never use FastEndpoints' `EnableAntiforgery()` instead (opt-in, form posts only).
- `GET`, `HEAD`, `OPTIONS` and `TRACE` are not checked, so they must never change state.
- `GET /api/session` issues the pair: HttpOnly `__Host-Antiforgery` cookie + readable `XSRF-TOKEN` cookie (Secure, `SameSite=Strict`). The session cookie stays HttpOnly.
- `src/api/client.ts` adds `X-XSRF-TOKEN` from the cookie (`src/api/antiforgery.ts`) on unsafe methods only. A 400 is thrown as `ApiRequestError`; do not add a retry or a reload for it.
- Never call `fetch` directly for an unsafe request; go through `client.ts`. Never copy the token into `localStorage` or `sessionStorage`.

## React UI

- 401 from the API = expired session. `src/api/client.ts` calls `recoverFromUnauthenticated()` (`src/api/authRecovery.ts`): reload once; if it happens again within 30 s, go to `/?authFailed=1`, where `AuthFailedNotice` explains it. Do not add other 401 handling.
- 403 = signed in without the permission. It arrives as `ApiRequestError` with `status === 403`; show a localized message on the screen.
- `GET /api/session` (`useSession`) gives the display name and permissions. Use permissions only to show or hide actions; never as the only check.
- Sign-out is a form `POST` to `/api/session/signout` (`SIGN_OUT_URL`, `SignOutForm`) with the token in `__RequestVerificationToken`. Never a link (a GET sign-out is log-out CSRF), never `fetch` (it is a redirect chain).
- Every message has keys in both `is.ts` and `en.ts`.

## Local development

- `DevelopmentAuthenticationHandler` is `#if DEBUG` only and needs the Development environment and `DevAuthentication:Enabled=true` (user secrets or environment, never a file). Never weaken any of the three gates.
- Synthetic identity only: Þjóðskrá test persons `0101302989` / `0101303019`. Never a real kennitala or name.
- `DevelopmentAuthenticationAbsenceTests` must stay green: no authentication handler type in the Release client assembly.

## Tests

- Endpoint authorization is tested through the real pipeline: `Tests/IntegrationTests/Api/TemplateWebClientFactory.cs` + `TestAuthenticationHandler` (headers `X-Test-Anonymous`, `X-Test-Claims`).
- Every protected endpoint needs: 401 unauthenticated, 403 without its claim, 200 with it.
- Every unsafe endpoint also needs: 400 without the antiforgery token, success with it (`AntiforgeryTestTokens.FetchAsync` + `AddTo`, see `Tests/IntegrationTests/Api/AntiforgeryTests.cs`).
