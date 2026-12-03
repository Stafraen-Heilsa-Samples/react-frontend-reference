import { client } from '@/api/client';
import type { SessionResponse } from '@/types/session';

/**
 * The sign-out URL. Submit a POST form to it with the antiforgery token (`SignOutForm`); never call it
 * with fetch, it is a redirect chain through the identity provider. A GET answers 405.
 */
export const SIGN_OUT_URL = '/api/session/signout';

/** Calls to the `Session` feature area (`Endpoints/SessionEndpoints/` in the backend). */
export const sessionApi = {
  get: () => client.get<SessionResponse>('/api/session'),
};
