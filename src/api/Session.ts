import { client } from '@/api/client';
import type { SessionResponse } from '@/types/session';

/** The sign-out URL. Navigate to it (a link); never call it with fetch, it is a redirect chain. */
export const SIGN_OUT_URL = '/api/session/signout';

/** Calls to the `Session` feature area (`Endpoints/SessionEndpoints/` in the backend). */
export const sessionApi = {
  get: () => client.get<SessionResponse>('/api/session'),
};
