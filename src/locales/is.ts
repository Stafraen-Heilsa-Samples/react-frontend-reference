/**
 * Icelandic UI strings (default language).
 * Keys use a prefix for the page or component they belong to, as required by
 * Þróunarhandbók 6. útg., kafli 10.3.3. This file may be edited by hand
 * (kafli 8.2.2.12, localization files).
 */
export const is = {
  layout: {
    appName: 'TEMPLATE',
    subtitle: 'Stjórnborð',
    mainNavigation: 'Aðalvalmynd',
    languageSwitch: 'Switch to English',
    currentLanguage: 'Íslenska',
  },
  nav: {
    home: 'Yfirlit',
  },
  home: {
    title: 'Velkomin',
    intro: 'Sniðmát sett upp. Skiptu þessari síðu út fyrir efni lausnarinnar.',
  },
  errors: {
    unauthorized: 'Óheimill aðgangur',
    loginAgain: 'Vinsamlegast skráðu þig inn aftur.',
  },
};

/** Shape every locale must implement: same keys, string values. */
export type Messages = {
  [Section in keyof typeof is]: { [Key in keyof (typeof is)[Section]]: string };
};
