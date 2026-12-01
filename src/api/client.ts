import { recoverFromUnauthenticated } from '@/api/authRecovery';
import { ApiRequestError } from '@/types/api';

const BASE_URL = import.meta.env.VITE_API_BASE_URL ?? '';

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null;
}

function getString(obj: Record<string, unknown>, key: string): string | undefined {
  const v = obj[key];
  return typeof v === 'string' ? v : undefined;
}

function parseErrorBody(errorBody: unknown, status: number): ApiRequestError {
  const parsed = isRecord(errorBody) ? errorBody : {};
  return new ApiRequestError({
    status,
    title: getString(parsed, 'title') ?? `Error ${String(status)}`,
    detail: getString(parsed, 'detail'),
    traceId: getString(parsed, 'traceId'),
  });
}

/**
 * 401: the session has expired. Start the sign-in recovery (a reload, see `authRecovery.ts`) and never
 * settle, because the page is about to be replaced and nothing should render an error in the meantime.
 *
 * 403 is not handled here: the user is signed in but lacks a permission for this call. It is thrown as an
 * `ApiRequestError` with status 403 so the screen can say so; the server has already refused the request.
 */
function waitForSignIn(): Promise<never> {
  recoverFromUnauthenticated();
  return new Promise<never>(() => undefined);
}

async function handleResponse<T>(response: Response): Promise<T> {
  if (response.status === 401) {
    return waitForSignIn();
  }

  if (!response.ok) {
    const errorBody: unknown = await response.json().catch(() => null);
    throw parseErrorBody(errorBody, response.status);
  }

  if (response.status === 204) {
    return undefined as unknown as T;
  }

  return response.json() as Promise<T>;
}

function buildUrl(path: string, params?: Record<string, string>): string {
  const url = new URL(`${BASE_URL}${path}`, window.location.origin);
  if (params) {
    Object.entries(params).forEach(([key, value]) => {
      if (value !== '') {
        url.searchParams.append(key, value);
      }
    });
  }
  return url.toString();
}

function getJsonHeaders(): HeadersInit {
  return {
    'Content-Type': 'application/json',
    Accept: 'application/json',
  };
}

function getAcceptHeaders(): HeadersInit {
  return {
    Accept: 'application/json',
  };
}

export const client = {
  get: async <T>(url: string, params?: Record<string, string>): Promise<T> => {
    const response = await fetch(buildUrl(url, params), {
      method: 'GET',
      headers: getAcceptHeaders(),
      credentials: 'include',
    });
    return handleResponse<T>(response);
  },

  post: async <T>(url: string, body?: unknown): Promise<T> => {
    const response = await fetch(buildUrl(url), {
      method: 'POST',
      headers: getJsonHeaders(),
      credentials: 'include',
      body: body !== undefined ? JSON.stringify(body) : null,
    });
    return handleResponse<T>(response);
  },

  put: async <T>(url: string, body?: unknown): Promise<T> => {
    const response = await fetch(buildUrl(url), {
      method: 'PUT',
      headers: getJsonHeaders(),
      credentials: 'include',
      body: body !== undefined ? JSON.stringify(body) : null,
    });
    return handleResponse<T>(response);
  },

  delete: async (url: string): Promise<void> => {
    const response = await fetch(buildUrl(url), {
      method: 'DELETE',
      headers: getAcceptHeaders(),
      credentials: 'include',
    });
    await handleResponse<undefined>(response);
  },

  getBlob: async (url: string, params?: Record<string, string>): Promise<Blob> => {
    const response = await fetch(buildUrl(url, params), {
      method: 'GET',
      credentials: 'include',
    });

    if (response.status === 401) {
      return waitForSignIn();
    }

    if (!response.ok) {
      const errorBody: unknown = await response.json().catch(() => null);
      throw parseErrorBody(errorBody, response.status);
    }

    return response.blob();
  },
};
