import type { RouteObject } from 'react-router';

import { Layout } from '@/components/Sameiginlegt/Layout';
import { Home } from '@/pages/Home';

/** Route table. Kept separate from the router instance so tests can use a memory router. */
export const routes: RouteObject[] = [
  {
    path: '/',
    Component: Layout,
    children: [{ index: true, Component: Home }],
  },
];
