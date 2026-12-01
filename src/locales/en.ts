import type { Messages } from './is';

/** English UI strings. Must define every key that exists in `is.ts`. */
export const en: Messages = {
  layout: {
    appName: 'TEMPLATE',
    subtitle: 'Dashboard',
    mainNavigation: 'Main navigation',
    languageSwitch: 'Skipta yfir á íslensku',
    currentLanguage: 'English',
    signedInAs: 'Signed in',
    signOut: 'Sign out',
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
    forbidden: 'You do not have permission to view the service status.',
  },
  authFailed: {
    title: 'We could not sign you in again',
    body: 'Your session expired and could not be renewed. Sign in again to continue.',
    action: 'Sign in again',
  },
};
