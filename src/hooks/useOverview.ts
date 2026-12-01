import { useEffect, useState } from 'react';

import { overviewApi } from '@/api/Overview';
import { ApiRequestError, type QueryState } from '@/types/api';
import type { OverviewResponse } from '@/types/overview';

/** Loads the overview from the backend once and exposes loading, success and error states. */
export function useOverview(): QueryState<OverviewResponse> {
  const [state, setState] = useState<QueryState<OverviewResponse>>({ status: 'loading' });

  useEffect(() => {
    let active = true;

    overviewApi
      .get()
      .then((data) => {
        if (active) {
          setState({ status: 'success', data });
        }
      })
      .catch((error: unknown) => {
        if (active) {
          setState({
            status: 'error',
            error: error instanceof Error ? error.message : 'Unknown error',
            ...(error instanceof ApiRequestError ? { httpStatus: error.status } : {}),
          });
        }
      });

    return () => {
      active = false;
    };
  }, []);

  return state;
}
