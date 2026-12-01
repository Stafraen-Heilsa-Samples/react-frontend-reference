import { screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';

import { renderApp } from '../renderApp';
import { sampleOverview, stubOverviewApi } from '../stubOverviewApi';

describe('Home', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('Render_ApiReturnsOverview_ShowsServiceStatus', async () => {
    const fetchMock = stubOverviewApi();

    renderApp();

    expect(await screen.findByText(sampleOverview.serviceName)).toBeInTheDocument();
    expect(screen.getByText(sampleOverview.environmentName)).toBeInTheDocument();
    expect(screen.getByRole('heading', { level: 2, name: 'Staða þjónustu' })).toBeInTheDocument();
    const urls = fetchMock.mock.calls.map(([url]) => url);
    expect(urls.some((url) => url.includes('/api/overview'))).toBe(true);
  });

  it('Render_ApiFails_ShowsErrorMessage', async () => {
    stubOverviewApi({ title: 'Server error' }, 500);

    renderApp('/', 'en');

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Could not load data from the service.',
    );
  });

  it('Render_ApiForbidden_ShowsPermissionMessage', async () => {
    stubOverviewApi({ title: 'Forbidden' }, 403);

    renderApp('/', 'en');

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'You do not have permission to view the service status.',
    );
  });

  it('Render_ResponsePending_ShowsLoadingStatus', () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(() => new Promise<Response>(() => undefined)),
    );

    renderApp();

    expect(screen.getByRole('status')).toHaveTextContent('Sæki gögn…');
  });
});
