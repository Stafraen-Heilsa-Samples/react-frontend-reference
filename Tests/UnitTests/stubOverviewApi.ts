import { vi } from 'vitest';

import type { OverviewResponse } from '@/types/overview';

/** Synthetic overview returned by the stubbed `GET /api/overview`. */
export const sampleOverview: OverviewResponse = {
  serviceName: 'TemplateWebClient',
  environmentName: 'Development',
  serverTimeUtc: '2027-01-15T10:30:00+00:00',
};

/**
 * Replaces `fetch` so `GET /api/overview` answers with `body` and `status`.
 * Each call gets a fresh Response, since a body can only be read once.
 * Undo with `vi.unstubAllGlobals()`.
 */
export function stubOverviewApi(body: unknown = sampleOverview, status = 200) {
  const fetchMock = vi.fn(() =>
    Promise.resolve(
      new Response(JSON.stringify(body), {
        status,
        headers: { 'Content-Type': 'application/json' },
      }),
    ),
  );
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}
