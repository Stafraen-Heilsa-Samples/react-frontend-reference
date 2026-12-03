import { afterEach, describe, expect, it } from 'vitest';

import {
  antiforgeryHeaders,
  readAntiforgeryToken,
  requiresAntiforgeryToken,
  XSRF_COOKIE_NAME,
  XSRF_HEADER_NAME,
} from '@/api/antiforgery';

function setCookie(value: string): void {
  document.cookie = `${XSRF_COOKIE_NAME}=${value}; path=/`;
}

function clearCookie(): void {
  document.cookie = `${XSRF_COOKIE_NAME}=; path=/; expires=Thu, 01 Jan 1970 00:00:00 GMT`;
}

describe('antiforgery', () => {
  afterEach(() => {
    clearCookie();
  });

  it.each(['POST', 'PUT', 'PATCH', 'DELETE', 'post'])(
    'RequiresAntiforgeryToken_UnsafeMethod_%s_IsTrue',
    (method) => {
      expect(requiresAntiforgeryToken(method)).toBe(true);
    },
  );

  it.each(['GET', 'HEAD', 'OPTIONS', 'TRACE', 'get'])(
    'RequiresAntiforgeryToken_SafeMethod_%s_IsFalse',
    (method) => {
      expect(requiresAntiforgeryToken(method)).toBe(false);
    },
  );

  it('ReadAntiforgeryToken_NoCookie_ReturnsUndefined', () => {
    expect(readAntiforgeryToken()).toBeUndefined();
  });

  it('ReadAntiforgeryToken_EncodedCookieAmongOthers_ReturnsDecodedValue', () => {
    document.cookie = 'other=1; path=/';
    setCookie('CfDJ8%2Babc');

    expect(readAntiforgeryToken()).toBe('CfDJ8+abc');
  });

  it('AntiforgeryHeaders_UnsafeMethodWithToken_ReturnsHeader', () => {
    setCookie('token-1');

    expect(antiforgeryHeaders('POST')).toEqual({ [XSRF_HEADER_NAME]: 'token-1' });
  });

  it('AntiforgeryHeaders_SafeMethodWithToken_ReturnsNothing', () => {
    setCookie('token-1');

    expect(antiforgeryHeaders('GET')).toEqual({});
  });

  it('AntiforgeryHeaders_UnsafeMethodWithoutToken_ReturnsNothing', () => {
    expect(antiforgeryHeaders('DELETE')).toEqual({});
  });
});
