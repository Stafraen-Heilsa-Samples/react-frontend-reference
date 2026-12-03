import { LogOut } from 'lucide-react';
import { useRef } from 'react';

import { readAntiforgeryToken, XSRF_FORM_FIELD_NAME } from '@/api/antiforgery';
import { SIGN_OUT_URL } from '@/api/Session';
import { useLocale } from '@/hooks/useLocale';

/**
 * The sign-out button: a real form POST to `/api/session/signout` with the antiforgery token.
 *
 * A form, not `fetch`: sign-out is a redirect chain through the identity provider, which only a full
 * navigation can follow. A POST with the token, not a link: a GET sign-out could be triggered by any other
 * site (log-out CSRF). The token is read from the cookie when the form is submitted, so it is always the
 * current one.
 */
export function SignOutForm() {
  const { t } = useLocale();
  const tokenField = useRef<HTMLInputElement>(null);

  function handleSubmit() {
    if (tokenField.current) {
      tokenField.current.value = readAntiforgeryToken() ?? '';
    }
  }

  return (
    <form method="post" action={SIGN_OUT_URL} onSubmit={handleSubmit}>
      <input ref={tokenField} type="hidden" name={XSRF_FORM_FIELD_NAME} defaultValue="" />
      <button type="submit" className="flex items-center gap-2 hover:text-white">
        <LogOut size={16} aria-hidden="true" />
        <span>{t.layout.signOut}</span>
      </button>
    </form>
  );
}
