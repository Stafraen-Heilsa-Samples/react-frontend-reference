import { useLocale } from '@/hooks/useLocale';

/**
 * Shown at `/?authFailed=1` when the session expired, the page reloaded to sign in again, and the API
 * still answered 401. The alternative is a page that reloads forever and gives no clue why.
 * See `src/api/authRecovery.ts`.
 */
export function AuthFailedNotice() {
  const { t } = useLocale();

  return (
    <div className="p-8">
      <section
        role="alert"
        aria-labelledby="auth-failed-title"
        className="max-w-xl p-6 bg-white border border-[#b2c7ed] rounded-lg"
      >
        <h1 id="auth-failed-title" className="text-xl font-semibold mb-2">
          {t.authFailed.title}
        </h1>
        <p className="mb-4">{t.authFailed.body}</p>
        {/* A full navigation, not a client-side route change: the server's fallback route must run
            again so the sign-in challenge starts. */}
        <a
          href="/"
          className="inline-block px-6 py-3 font-semibold text-white bg-[#0061ff] rounded-lg"
        >
          {t.authFailed.action}
        </a>
      </section>
    </div>
  );
}
