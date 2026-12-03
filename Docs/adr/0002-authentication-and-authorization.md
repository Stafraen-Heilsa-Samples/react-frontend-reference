# ADR 0002: Authentication and authorization in the hosting ASP.NET service

- **Status:** Accepted (sample). A delivered project confirms the identity providers, the application name and the permission names with the buyer before development starts.
- **Date:** 2026-12-01
- **Format:** kafli 15.2.2 (Í tengslum við / standandi frammi fyrir / ákváðum við / hafandi skoðað / til að ná fram / vitandi það að)

## Contents

- [1. Sign-in: Ísland.is and Saga with token exchange, then a cookie session](#1-sign-in-ísland-is-and-saga-with-token-exchange-then-a-cookie-session)
- [2. Authorization: claims, `<Scope>-<Operation>`](#2-authorization-claims-scope-operation)
- [3. How the React UI learns about the session and recovers from 401](#3-how-the-react-ui-learns-about-the-session-and-recovers-from-401)
- [4. Local development: a development-only authentication handler](#4-local-development-a-development-only-authentication-handler)
- [5. The API stays in this service (no separate back-end service)](#5-the-api-stays-in-this-service-no-separate-back-end-service)
- [6. Configuration and secrets](#6-configuration-and-secrets)

## 1. Sign-in: Ísland.is and Saga with token exchange, then a cookie session

**In the context of** a hosted React UI whose every screen and API call needs a signed-in user, **facing** kafli 12.2 (use the buyer's identity and authorization services; external tokens are validated and exchanged, never reused as-is) and kafli 12.4 (electronic ID where possible; credentials only in an HttpOnly session cookie; nothing in localStorage), **we decided** to use the buyer's standard libraries exactly as the buyer's own React-hosting applications do:

| Package | Use |
|---------|-----|
| `Directorate.Health.Library.CoreAuthentication` | `AddMultiAuthentication()`: a policy scheme that picks the handler per request (session cookie, then Saga cookie or `Authorization: saga …`, then API key, otherwise Ísland.is). `AddCookieAuthentication()`: the HttpOnly session cookie (`Session:Cookie.*`). |
| `Directorate.Health.Library.IslandIsAuthentication` | `AddIslandIsAuthenticationWithTokenExchange()`: Ísland.is OpenID Connect; the Ísland.is token is exchanged with the buyer's authorization service for a token that carries this application's claims. Also registers the session the id token is kept in for sign-out. |
| `Directorate.Health.Library.SagaAuthentication` | `AddSagaTokenAuthentication()`: users who open the application from Saga are signed in with the Saga token, exchanged the same way. |

Both sign-ins end in the same cookie session. The browser holds only that cookie; the React code never sees a token. **Having considered** a JWT bearer token held by the React app (needs token storage in the browser, kafli 12.4 forbids it) and a hand-written OpenID Connect setup (custom security code is not allowed, kafli 12.1), **to achieve** the same sign-in, session and sign-out behaviour as the buyer's other applications, **accepting that** the sample cannot complete a real sign-in without a registered client (section 4 covers local runs).

Sign-out is `POST /api/session/signout`, submitted as a form with the antiforgery token (a full navigation, because an OpenID Connect end-session flow is a redirect chain that `fetch` cannot follow; a POST, because a GET sign-out is log-out CSRF, see [ADR 0003](0003-antiforgery.md)). It ends the cookie session, signs out of Ísland.is when the session came from a sign-in, clears the server session and lands on `/signedout`.

## 2. Authorization: claims, `<Scope>-<Operation>`

**In the context of** deciding who may call what, **facing** kafli 12.3 (claims-based, not role-based; names `<Scope>-<Operation>` with `Read`/`Write`; no authorization decisions in the front end) and kafli 8.2.2.5 (the UI may show what the server has allowed, the server checks every request), **we decided** on two layers, both in `Clients/TemplateWebClient/Authorization/AuthorizationPolicies.cs`:

1. **Application access** as both the default and the fallback policy: an authenticated user with the claim `Authorized.<ApplicationName>` (`Authorized.TemplateUiWeb`). It applies to every endpoint, the React shell (the fallback route) and every page that is not explicitly anonymous. Only `/accessdenied`, `/signedout`, `/Error`, the hashed bundles under `/assets` and the probes under `/system` are anonymous.
2. **One policy per permission**, named after the permission, in `Core/Configuration/Authorization/PermissionClaims.cs`. `GET /api/overview` requires `Overview-Read` (`Policies(PermissionClaims.OverviewRead)` in the endpoint).

Unauthenticated `/api` calls get 401 (section 3). An authenticated caller without the claim gets 403; `ApiCookieAuthenticationEvents` stops the cookie scheme from turning that 403 into a redirect to `/accessdenied` for `/api` paths. `GET /api/session` returns the permissions the user holds so the UI can hide actions; the server still enforces them.

**Having considered** only the application access claim, as the buyer's existing all-or-nothing applications do (it does not show the `<Scope>-<Operation>` pattern that edition 6 requires) and roles (forbidden, kafli 12.3.4), **to achieve** permissions that the buyer manages centrally without code changes, **accepting that** the permission claims must be registered for this application in the buyer's authorization service. The sample assumes the permission is issued as a claim whose **type** is the permission name, the same shape as the application access claim; confirm the claim shape with the buyer.

## 3. How the React UI learns about the session and recovers from 401

**In the context of** a single-page UI whose session can expire while it is open, **facing** the fact that the server's normal answer to an unauthenticated request is a 302 to Ísland.is, which `fetch` cannot follow, **we decided**:

- `ApiUnauthorizedMiddleware` (between `UseAuthentication()` and `UseAuthorization()`) answers an unauthenticated `/api` request with a bare **401**. It tests the principal, not the response status, so sign-out keeps its redirect. Everything outside `/api` keeps the sign-in redirect.
- The React shell is the fallback route and is behind the fallback policy, so it is only ever served to a signed-in, authorized user; there is no "signed out" first paint. `index.html` is not served as a static file.
- `src/api/client.ts` reacts to 401 by **reloading the page once** (`src/api/authRecovery.ts`). The reload goes through the fallback route, which starts sign-in, and the user comes back to the same page. A second 401 within 30 seconds of a reload means the reload did not help; the UI then navigates to `/?authFailed=1`, where `AuthFailedNotice` shows a localized message (Icelandic and English) with a "sign in again" link, and makes no API calls. Only a timestamp is kept in `sessionStorage`; no authentication data is stored in the browser.
- 403 is not a session problem: it is thrown as `ApiRequestError` with status 403 and the screen shows a localized "no permission" message.
- `GET /api/session` gives the display name and permissions for the header and clears the reload marker. It never returns the national id.

**Having considered** redirecting every 403 to `/accessdenied` (right for an all-or-nothing application, wrong when one screen lacks one permission) and polling the session (extra load, no benefit), **to achieve** a UI that never loops and never shows a broken screen after expiry, **accepting that** an expired session costs one page reload.

## 4. Local development: a development-only authentication handler

**In the context of** running and testing the sample without a registered Ísland.is client, **facing** the requirement that a service must be testable without external identity services (Viðaukar 17.2) and the rule against custom security code in deployed software (kafli 12.1), **we decided** on `Clients/TemplateWebClient/Authentication/DevelopmentAuthenticationHandler.cs`, which signs every request in as a synthetic user (a Þjóðskrá test person, `0101302989`) with the application access claim and every permission. It is gated three ways, all required: `#if DEBUG` (compiled out of Release), the `Development` environment, and `DevAuthentication:Enabled=true` from user secrets or the environment (never from a file). `DevAuthentication:Permissions` changes the issued permissions (`none` to try a 403). Endpoint tests use their own `TestAuthenticationHandler` in the test project. **Having considered** a mock identity provider container (another moving part for every developer) and test accounts at the identity provider (real credentials on developer machines), **to achieve** `dotnet run` that works out of the box after one user-secrets command, **accepting that** the handler exists in Debug builds. `Tests/UnitTests/Architecture/DevelopmentAuthenticationAbsenceTests.cs` compiles the client in Release and fails if any type in it is an authentication handler or if the scheme name or the `DevAuthentication:` keys appear in it.

## 5. The API stays in this service (no separate back-end service)

**In the context of** where the API lives, **facing** kafli 8.2.2 (the hosted React UI is served from `wwwroot` of the same ASP.NET service that provides the API it calls; no BFF or service layer outside .NET) and the buyer's reference application, which puts a thin API in the web client and forwards the calls to a separate back-end service through `DataAccess/*ApiAccess` projects, **we decided** to keep the API in this service, in `Endpoints/` (FastEndpoints, REPR) and `Managers/`, as edition 6 lays out (Viðaukar 16.1). Nothing in edition 6 requires a second service, and the sample has no data that lives elsewhere. **Having considered** copying the reference application's web-client-plus-back-end split (a second service and network hop with nothing behind it), **to achieve** the smallest structure that shows the required pattern, **accepting that** a project whose data lives in another service adds `Repositories/<Name>ApiAccess` projects (edition 6 names the layer `Repositories/`, not `DataAccess/`), called from `Managers/`, and forwards the user's identity as that service requires.

## 6. Configuration and secrets

`appsettings.json` holds placeholders only: `Island:Domain` and the endpoints use `https://<identity-provider-authority>`, `Island:ClientId` is `<client-id>`, `Island:Scope` is `<scope>`, `AuthorizationService:BaseAddress` is `https://<authorization-service>/`, `AuthorizationService:SagaTokenExchangeName` is `<saga-token-exchange-name>`, and `ClientSecret` and `AuthorizationService:Authorization` are empty. Leyndarmál eru gefin kerfum þegar þau eru keyrð upp í umhverfum: locally from user secrets, in pre-production and raunumhverfi from `appsettings.override.json` written by the deployment from the secret store (see `.kube/README.md`). `RedirectUri` and `SignedOutRedirectUri` must match the address the service runs on and the client registration at the identity provider.
