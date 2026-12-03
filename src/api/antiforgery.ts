/**
 * Cross-site request forgery (CSRF) protection, the client half. The server half is
 * `Clients/TemplateWebClient/Middleware/ApiAntiforgeryMiddleware.cs`.
 *
 * Every POST, PUT, PATCH and DELETE under `/api` must carry the antiforgery request token, or the server
 * answers 400 and the endpoint never runs. `GET /api/session`, which the layout calls on every page load,
 * puts the request token in the readable `XSRF-TOKEN` cookie. This module reads it at the moment of the
 * request: `client.ts` sends it in the `X-XSRF-TOKEN` header, and the sign-out form sends it in the
 * `__RequestVerificationToken` field. Another site's page cannot read the cookie, so it cannot forge the
 * header or the field.
 *
 * The token is not authentication data and signs nobody in; the session stays in an HttpOnly cookie.
 * Never copy the token into `localStorage` or `sessionStorage`; read it from the cookie each time.
 */

/** The readable cookie that the server puts the request token in. */
export const XSRF_COOKIE_NAME = 'XSRF-TOKEN';

/** The header that carries the request token on `fetch` calls. */
export const XSRF_HEADER_NAME = 'X-XSRF-TOKEN';

/** The form field that carries the request token on a form post (sign-out). */
export const XSRF_FORM_FIELD_NAME = '__RequestVerificationToken';

/** Methods that never change state and are never checked. Every other method needs the token. */
const SAFE_METHODS = new Set(['GET', 'HEAD', 'OPTIONS', 'TRACE']);

/** True when the server requires the antiforgery token for this method. */
export function requiresAntiforgeryToken(method: string): boolean {
  return !SAFE_METHODS.has(method.toUpperCase());
}

/** The current request token, or `undefined` before `GET /api/session` has issued one. */
export function readAntiforgeryToken(): string | undefined {
  const prefix = `${XSRF_COOKIE_NAME}=`;
  for (const part of document.cookie.split(';')) {
    const cookie = part.trim();
    if (cookie.startsWith(prefix)) {
      const value = cookie.slice(prefix.length);
      try {
        return decodeURIComponent(value);
      } catch {
        return value;
      }
    }
  }
  return undefined;
}

/** The header to add for `method`: the token on unsafe methods, nothing on safe ones. */
export function antiforgeryHeaders(method: string): Record<string, string> {
  if (!requiresAntiforgeryToken(method)) {
    return {};
  }
  const token = readAntiforgeryToken();
  return token === undefined ? {} : { [XSRF_HEADER_NAME]: token };
}
