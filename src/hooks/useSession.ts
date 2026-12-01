import { useEffect, useState } from 'react';

import { clearAuthRecoveryMarker } from '@/api/authRecovery';
import { sessionApi } from '@/api/Session';
import type { QueryState } from '@/types/api';
import type { SessionResponse } from '@/types/session';

/**
 * Loads the signed-in session once. A successful answer also clears the sign-in recovery marker, so a
 * later, unrelated expiry gets a fresh reload.
 *
 * Pass `enabled: false` where no request may be made: on the "could not sign you in again" notice,
 * another 401 would only start the recovery again.
 */
export function useSession(enabled = true): QueryState<SessionResponse> {
  const [state, setState] = useState<QueryState<SessionResponse>>(
    enabled ? { status: 'loading' } : { status: 'idle' },
  );

  useEffect(() => {
    if (!enabled) {
      return undefined;
    }

    let active = true;

    sessionApi
      .get()
      .then((data) => {
        clearAuthRecoveryMarker();
        if (active) {
          setState({ status: 'success', data });
        }
      })
      .catch((error: unknown) => {
        if (active) {
          setState({
            status: 'error',
            error: error instanceof Error ? error.message : 'Unknown error',
          });
        }
      });

    return () => {
      active = false;
    };
  }, [enabled]);

  return state;
}
