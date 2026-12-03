# ADR 0003: Antiforgery (CSRF) protection for the cookie session

- **Status:** Accepted (sample).
- **Date:** 2026-12-03
- **Format:** kafli 15.2.2 (Í tengslum við / standandi frammi fyrir / ákváðum við / hafandi skoðað / til að ná fram / vitandi það að)
- **Related:** [ADR 0002](0002-authentication-and-authorization.md) (the cookie session this protects)

## Decision

**In the context of** an API whose session is a cookie (ADR 0002) that the browser sends with every request to this host, including requests that another site's page makes the browser send, **facing** kafli 12.1 (solutions must defend against known weaknesses; OWASP Top 10 and CWE, here CWE-352 cross-site request forgery) and kafli 12.4 (authentication data only in an HttpOnly cookie; JavaScript access to it limited), **we decided** on ASP.NET Core antiforgery in the standard single-page-application pattern, enforced by one middleware for the whole API:

1. **Default on, no opt-out.** `Clients/TemplateWebClient/Middleware/ApiAntiforgeryMiddleware.cs` runs after `UseAuthorization()` and validates every `POST`, `PUT`, `PATCH` and `DELETE` under `/api`. The decision is made by method and path, not by the endpoint, so a new endpoint is protected without doing anything. A failed check is a **400** ProblemDetails (`title`: "Antiforgery token validation failed") and the endpoint never runs. Safe methods (`GET`, `HEAD`, `OPTIONS`, `TRACE`) are never checked, so they must never change state. Unauthenticated (401) and forbidden (403) answers come first.
2. **Token delivery.** `GET /api/session`, which the layout calls on every page load, issues a token pair bound to the signed-in user: the HttpOnly `__Host-Antiforgery` cookie and the request token in the readable `XSRF-TOKEN` cookie (Secure, `SameSite=Strict`, path `/`, not HttpOnly). The authentication cookie stays HttpOnly. The request token is not authentication data: it signs nobody in and is useless without the HttpOnly cookie and the session.
3. **Client.** `src/api/antiforgery.ts` reads the cookie at the moment of the request. `src/api/client.ts` sends it in the `X-XSRF-TOKEN` header on unsafe methods only. A 400 is thrown as `ApiRequestError` like any other 400: no retry and no reload, so it cannot loop.
4. **Sign-out is `POST /api/session/signout`**, protected like every unsafe request. A `GET` sign-out lets any other site sign the user out with an image or a link (log-out CSRF). The sidebar's `SignOutForm` is a real form post (a full navigation, because the OpenID Connect end-session flow is a redirect chain that `fetch` cannot follow) with the token in the `__RequestVerificationToken` field. The browser follows the 302 with a `GET`, so the Ísland.is end-session page and `/signedout` work as before. `GET /api/session/signout` now answers 404.

**Having considered** FastEndpoints' own antiforgery (`EnableAntiforgery()` per endpoint plus `UseAntiforgeryFE()`; FastEndpoints 7.2 through `Directorate.Health.Library.FastEndpoints`: opt-in per endpoint, so a new endpoint can forget it, and it only checks form content types, so a JSON or bodyless `POST` is not checked), the built-in `UseAntiforgery()` middleware (also form posts only), relying on `SameSite` alone (the session cookie is `SameSite=None` in `Session:Cookie.SameSite`, and `SameSite` does not stop requests from another subdomain of the same site), and checking the `Origin` header only (not the ASP.NET Core standard, and absent on some requests), **to achieve** protection that holds for every future endpoint without anyone remembering it, with the platform's own token implementation rather than custom security code (kafli 12.1), **accepting that**:

- every unsafe request needs `GET /api/session` to have run first in that browser session (the layout does this on load; a reload fetches a fresh token);
- the tokens are encrypted with ASP.NET Core Data Protection, like the session cookie: with more than one replica the keys must be shared, exactly as the session cookie already requires;
- the token cookies are `SameSite=Strict`. If the UI is ever opened inside a frame on another site, the browser will not send them and every unsafe request will answer 400; that needs its own decision (and `SameSite=None` on these cookies);
- Razor system pages keep ASP.NET Core's own antiforgery for any form they might add; this middleware covers `/api` only.

## Tests

`Tests/IntegrationTests/Api/AntiforgeryTests.cs` (cookies and their attributes, 400 without a token for `POST`/`PUT`/`PATCH`/`DELETE` including paths with no endpoint, 400 with only the cookie, only the header, or another user's token, 401 before 400, the check passed with a valid token, `GET` not checked), `Tests/IntegrationTests/Api/Session/SignOutTests.cs` (token as header or form field, 400 and no sign-out without it, `GET` no longer signs out), `Tests/UnitTests/Clients/TemplateWebClient/Middleware/ApiAntiforgeryMiddlewareTests.cs`, and Vitest `Tests/UnitTests/api/antiforgery.test.ts`, `client.test.ts` (header on unsafe methods only, no retry on 400) and `Layout.test.tsx` (the sign-out form posts the current token).
