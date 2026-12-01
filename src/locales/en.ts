import type { Messages } from './is';

/** English UI strings. Must define every key that exists in `is.ts`. */
export const en: Messages = {
  layout: {
    appName: 'TEMPLATE',
    subtitle: 'Dashboard',
    mainNavigation: 'Main navigation',
    languageSwitch: 'Skipta yfir á íslensku',
    currentLanguage: 'English',
  },
  nav: {
    home: 'Overview',
  },
  home: {
    title: 'Welcome',
    intro: 'Template project initialized. Replace this page with your application content.',
    serviceStatus: 'Service status',
    serviceName: 'Service',
    environment: 'Environment',
    serverTime: 'Server time',
    loading: 'Loading…',
    loadError: 'Could not load data from the service.',
  },
  errors: {
    unauthorized: 'Unauthorized',
    loginAgain: 'Please log in again.',
  },
};
