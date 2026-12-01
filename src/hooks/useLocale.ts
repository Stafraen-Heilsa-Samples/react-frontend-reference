import { createContext, useContext } from 'react';

import { defaultLocale, messages, type Locale, type Messages } from '@/locales/messages';

/** Value exposed by `LocaleProvider`. The chosen language is transient UI state only. */
export interface LocaleContextValue {
  locale: Locale;
  t: Messages;
  setLocale: (locale: Locale) => void;
}

export const LocaleContext = createContext<LocaleContextValue>({
  locale: defaultLocale,
  t: messages[defaultLocale],
  setLocale: () => undefined,
});

/** Returns the current locale, its strings (`t`) and a setter. */
export function useLocale(): LocaleContextValue {
  return useContext(LocaleContext);
}
