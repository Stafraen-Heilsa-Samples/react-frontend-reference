import { afterEach, describe, expect, it, vi } from 'vitest';

import { XSRF_COOKIE_NAME, XSRF_HEADER_NAME } from '@/api/antiforgery';
import { resetAuthRecoveryForTests } from '@/api/authRecovery';
import { client } from '@/api/client';

function jsonResponse(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });
}

function headerOf(fetchMock: ReturnType<typeof vi.fn>, name: string): string | undefined {
  const [, init] = fetchMock.mock.calls[0] as [string, RequestInit];
  return (init.headers as Record<string, string> | undefined)?.[name];
}

describe('client', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    document.cookie = `${XSRF_COOKIE_NAME}=; path=/; expires=Thu, 01 Jan 1970 00:00:00 GMT`;
  });

  it.each([
    ['post', (): Promise<unknown> => client.post('/api/v1/examples', { name: 'a' })],
    ['put', (): Promise<unknown> => client.put('/api/v1/examples/1', { name: 'a' })],
    ['patch', (): Promise<unknown> => client.patch('/api/v1/examples/1', { name: 'a' })],
    ['delete', (): Promise<unknown> => client.delete('/api/v1/examples/1')],
  ])('UnsafeMethod_%s_SendsAntiforgeryHeaderFromCookie', async (_method, call) => {
    document.cookie = `${XSRF_COOKIE_NAME}=token-1; path=/`;
    const fetchMock = vi.fn().mockResolvedValue(new Response(null, { status: 204 }));
    vi.stubGlobal('fetch', fetchMock);

    await call();

    expect(headerOf(fetchMock, XSRF_HEADER_NAME)).toBe('token-1');
  });

  it.each([
    ['get', (): Promise<unknown> => client.get('/api/v1/examples')],
    ['getBlob', (): Promise<unknown> => client.getBlob('/api/v1/examples/1')],
  ])('SafeMethod_%s_DoesNotSendAntiforgeryHeader', async (_method, call) => {
    document.cookie = `${XSRF_COOKIE_NAME}=token-1; path=/`;
    const fetchMock = vi.fn().mockResolvedValue(jsonResponse({ id: 1 }));
    vi.stubGlobal('fetch', fetchMock);

    await call();

    expect(headerOf(fetchMock, XSRF_HEADER_NAME)).toBeUndefined();
  });

  it('Post_AntiforgeryRejected_ThrowsOnceWithoutRetryOrReload', async () => {
    resetAuthRecoveryForTests();
    const reload = vi.fn();
    vi.stubGlobal('location', { origin: 'http://localhost', reload, assign: vi.fn() });
    const fetchMock = vi
      .fn()
      .mockResolvedValue(jsonResponse({ title: 'Antiforgery token validation failed' }, 400));
    vi.stubGlobal('fetch', fetchMock);

    await expect(client.post('/api/v1/examples', {})).rejects.toMatchObject({
      name: 'ApiRequestError',
      status: 400,
      title: 'Antiforgery token validation failed',
    });
    expect(fetchMock).toHaveBeenCalledTimes(1);
    expect(reload).not.toHaveBeenCalled();
  });

  it('Get_WithParams_SendsQueryAndReturnsJson', async () => {
    const fetchMock = vi.fn().mockResolvedValue(jsonResponse({ id: 1 }));
    vi.stubGlobal('fetch', fetchMock);

    const result = await client.get<{ id: number }>('/api/v1/examples', { page: '2', q: '' });

    expect(result).toEqual({ id: 1 });
    const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit];
    expect(url).toContain('/api/v1/examples?page=2');
    expect(url).not.toContain('q=');
    expect(init.credentials).toBe('include');
  });

  it('Post_ProblemDetailsError_ThrowsParsedApiError', async () => {
    vi.stubGlobal(
      'fetch',
      vi
        .fn()
        .mockResolvedValue(
          jsonResponse(
            { title: 'Validation failed', detail: 'Name is required', traceId: 'abc' },
            400,
          ),
        ),
    );

    await expect(client.post('/api/v1/examples', { name: '' })).rejects.toMatchObject({
      name: 'ApiRequestError',
      status: 400,
      title: 'Validation failed',
      detail: 'Name is required',
      traceId: 'abc',
    });
  });

  it('Get_Unauthorized_ReloadsToSignInAndNeverSettles', async () => {
    resetAuthRecoveryForTests();
    sessionStorage.clear();
    const reload = vi.fn();
    vi.stubGlobal('location', { origin: 'http://localhost', reload, assign: vi.fn() });
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(null, { status: 401 })));

    const settled = vi.fn();
    void client.get('/api/v1/examples').then(settled, settled);
    await vi.waitFor(() => {
      expect(reload).toHaveBeenCalledTimes(1);
    });

    expect(settled).not.toHaveBeenCalled();
    expect(sessionStorage.getItem('auth.reloadAt')).not.toBeNull();
  });

  it('Get_Forbidden_ThrowsApiErrorWithStatus403', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(jsonResponse({ title: 'Forbidden' }, 403)));

    await expect(client.get('/api/v1/examples')).rejects.toMatchObject({
      name: 'ApiRequestError',
      status: 403,
    });
  });

  it('Delete_NoContent_Resolves', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(null, { status: 204 })));

    await expect(client.delete('/api/v1/examples/1')).resolves.toBeUndefined();
  });

  it('Put_ErrorWithoutBody_FallsBackToStatusTitle', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response('not json', { status: 500 })));

    await expect(client.put('/api/v1/examples/1', {})).rejects.toMatchObject({
      status: 500,
      title: 'Error 500',
    });
  });
});
