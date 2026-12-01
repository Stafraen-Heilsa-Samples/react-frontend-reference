import { client } from '@/api/client';
import type { OverviewResponse } from '@/types/overview';

/** Calls to the `Overview` feature area (`Endpoints/OverviewEndpoints/` in the backend). */
export const overviewApi = {
  get: () => client.get<OverviewResponse>('/api/overview'),
};
