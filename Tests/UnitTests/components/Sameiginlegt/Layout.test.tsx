import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import axe from 'axe-core';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { renderApp } from '../../renderApp';
import { sampleOverview, sampleSession, stubOverviewApi } from '../../stubOverviewApi';

describe('Layout', () => {
  beforeEach(() => {
    // The Home page calls GET /api/overview and the layout GET /api/session; answer both.
    stubOverviewApi();
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('Render_DefaultLocale_ShowsIcelandicNavigationAndHome', async () => {
    renderApp();

    const nav = screen.getByRole('navigation', { name: 'Aðalvalmynd' });
    expect(nav).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Yfirlit' })).toHaveAttribute('aria-current', 'page');
    expect(screen.getByRole('heading', { level: 1, name: 'Velkomin' })).toBeInTheDocument();
    expect(document.documentElement.lang).toBe('is');
    expect(await screen.findByText(sampleOverview.serviceName)).toBeInTheDocument();
  });

  it('LanguageButton_Clicked_SwitchesToEnglishAndBack', async () => {
    const user = userEvent.setup();
    renderApp();
    await screen.findByText(sampleOverview.serviceName);

    await user.click(screen.getByRole('button', { name: 'Switch to English' }));

    expect(screen.getByRole('heading', { level: 1, name: 'Welcome' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Overview' })).toBeInTheDocument();
    expect(document.documentElement.lang).toBe('en');

    await user.click(screen.getByRole('button', { name: 'Skipta yfir á íslensku' }));

    expect(screen.getByRole('heading', { level: 1, name: 'Velkomin' })).toBeInTheDocument();
  });

  it('Render_BothLocales_HasNoAxeViolations', async () => {
    for (const locale of ['is', 'en'] as const) {
      const { container, unmount } = renderApp('/', locale);
      await screen.findByText(sampleOverview.serviceName);
      // color-contrast needs real layout, which jsdom does not provide; check it in the browser.
      const results = await axe.run(container, { rules: { 'color-contrast': { enabled: false } } });
      expect(results.violations.map((v) => `${v.id}: ${v.help}`)).toEqual([]);
      unmount();
    }
  });

  it('Render_SignedIn_ShowsUserNameAndSignOutLink', async () => {
    renderApp();

    expect(await screen.findByText(sampleSession.name)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Skrá út' })).toHaveAttribute(
      'href',
      '/api/session/signout',
    );
  });

  it('Render_AuthFailedParameter_ShowsNoticeAndCallsNoApi', async () => {
    const fetchMock = stubOverviewApi();

    renderApp('/?authFailed=1', 'en');

    expect(screen.getByRole('alert')).toHaveTextContent('We could not sign you in again');
    expect(screen.getByRole('link', { name: 'Sign in again' })).toHaveAttribute('href', '/');
    expect(screen.queryByRole('heading', { level: 1, name: 'Welcome' })).not.toBeInTheDocument();
    // Another 401 here would only restart the recovery, so nothing is fetched
    await Promise.resolve();
    expect(fetchMock).not.toHaveBeenCalled();
  });
});
