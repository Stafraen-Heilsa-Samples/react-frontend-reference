/**
 * What the UI does when the server answers 401: the session cookie has expired or is gone.
 *
 * The server never redirects an API call to the identity provider (fetch cannot follow that); it answers
 * a bare 401. The fix is a full page reload: the reload asks the server for the UI again, the server's
 * fallback route sees no session and sends the browser through Ísland.is sign-in, and the user comes back
 * to the same page. No credentials or tokens are handled here (Þróunarhandbók 6. útg., kafli 12.4).
 *
 * Two guards stop this from looping:
 * - within one page load, only the first 401 acts (several requests can fail at the same moment);
 * - across reloads, a second 401 shortly after a reload means the reload did not help. The UI then shows
 *   a localized notice (`AuthFailedNotice`) instead of reloading forever.
 *
 * Only a timestamp is kept in sessionStorage; no authentication data is ever stored in the browser.
 */

/** Where the last reload attempt is recorded, so a failed reload is detectable after the reload. */
const RELOAD_KEY = 'auth.reloadAt';

/** A second 401 inside this window means the reload did not fix anything. */
const RELOAD_WINDOW_MS = 30_000;

/** Query parameter that makes the layout show the "could not sign you in again" notice. */
export const AUTH_FAILED_PARAM = 'authFailed';

/** The URL of the terminal state. A full navigation, so the page is not left showing stale data. */
export const AUTH_FAILED_URL = `/?${AUTH_FAILED_PARAM}=1`;

let recovering = false;

/** What a 401 should cause. */
export type RecoveryAction = 'ignore' | 'reload' | 'terminal';

/** Decides what to do about a 401. Pure, so the guards can be unit tested. */
export function nextRecoveryAction({
  isRecovering,
  lastAttemptAt,
  now,
}: {
  isRecovering: boolean;
  lastAttemptAt: number;
  now: number;
}): RecoveryAction {
  if (isRecovering) {
    return 'ignore';
  }
  return now - lastAttemptAt < RELOAD_WINDOW_MS ? 'terminal' : 'reload';
}

function readLastAttempt(): number {
  try {
    return Number(sessionStorage.getItem(RELOAD_KEY) ?? 0);
  } catch {
    return 0;
  }
}

function writeLastAttempt(value: number): void {
  try {
    sessionStorage.setItem(RELOAD_KEY, String(value));
  } catch {
    // Storage blocked: the in-page guard still prevents a burst of reloads.
  }
}

/**
 * Clears the reload marker. Called after `GET /api/session` succeeds, so a later, unrelated expiry gets
 * a fresh reload instead of going straight to the notice.
 */
export function clearAuthRecoveryMarker(): void {
  try {
    sessionStorage.removeItem(RELOAD_KEY);
  } catch {
    // Nothing to clear.
  }
}

/** Handles a 401 from the API: reload once, or show the notice if the reload did not help. */
export function recoverFromUnauthenticated(): void {
  const action = nextRecoveryAction({
    isRecovering: recovering,
    lastAttemptAt: readLastAttempt(),
    now: Date.now(),
  });

  if (action === 'ignore') {
    return;
  }

  recovering = true;

  if (action === 'terminal') {
    window.location.assign(AUTH_FAILED_URL);
    return;
  }

  writeLastAttempt(Date.now());
  window.location.reload();
}

/** Test seam: resets the in-page guard. Not used by application code. */
export function resetAuthRecoveryForTests(): void {
  recovering = false;
}
