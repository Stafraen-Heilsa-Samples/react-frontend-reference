import { createBrowserRouter, RouterProvider } from 'react-router';

import { LocaleProvider } from '@/components/Sameiginlegt/LocaleProvider';
import { routes } from '@/pages/routes';

const router = createBrowserRouter(routes);

export function App() {
  return (
    <LocaleProvider>
      <RouterProvider router={router} />
    </LocaleProvider>
  );
}
