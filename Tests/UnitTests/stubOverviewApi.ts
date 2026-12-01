import { vi } from 'vitest';

import type { OverviewResponse } from '@/types/overview';
import type { SessionResponse } from '@/types/session';

/** Synthetic overview returned by the stubbed `GET /api/overview`. */
export const sampleOverview: OverviewResponse = {
  serviceName: 'TemplateWebClient',
  environmentName: 'Development',
  serverTimeUtc: '2027-01-15T10:30:00+00:00',
};

/** Synthetic session returned by the stubbed `GET /api/session`. No real person. */
export const sampleSession: SessionResponse = {
  name: 'Prófun Prófunarson',
  permissions: ['Overview-Read'],
};

function jsonResponse(body: unknown, status: number): Response {
  return new Response(status === 401 || status === 204 ? null : JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });
}

/**
 * Replaces `fetch` so `GET /api/overview` answers with `body` and `status`, and `GET /api/session`
 * with `session` and `sessionStatus`. Each call gets a fresh Response, since a body can only be read
 * once. Undo with `vi.unstubAllGlobals()`.
 */
export function stubOverviewApi(
  body: unknown = sampleOverview,
  status = 200,
  session: unknown = sampleSession,
  sessionStatus = 200,
) {
  const fetchMock = vi.fn((url: string) =>
    Promise.resolve(
      url.includes('/api/session')
        ? jsonResponse(session, sessionStatus)
        : jsonResponse(body, status),
    ),
  );
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}
