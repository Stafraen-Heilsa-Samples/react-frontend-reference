import { useEffect, useMemo, useState, type ReactNode } from 'react';

import { LocaleContext } from '@/hooks/useLocale';
import { defaultLocale, messages, type Locale } from '@/locales/messages';

interface LocaleProviderProps {
  children: ReactNode;
  initialLocale?: Locale;
}

/**
 * Holds the selected UI language. It also keeps `<html lang>` in sync so screen
 * readers use the right pronunciation (WCAG 3.1.1, Þróunarhandbók 6. útg., kafli 14).
 */
export function LocaleProvider({ children, initialLocale = defaultLocale }: LocaleProviderProps) {
  const [locale, setLocale] = useState<Locale>(initialLocale);

  useEffect(() => {
    document.documentElement.lang = locale;
  }, [locale]);

  const value = useMemo(() => ({ locale, t: messages[locale], setLocale }), [locale]);

  return <LocaleContext.Provider value={value}>{children}</LocaleContext.Provider>;
}
