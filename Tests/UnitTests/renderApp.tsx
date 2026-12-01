import { render } from '@testing-library/react';
import { createMemoryRouter, RouterProvider } from 'react-router';

import { LocaleProvider } from '@/components/Sameiginlegt/LocaleProvider';
import type { Locale } from '@/locales/messages';
import { routes } from '@/pages/routes';

/** Renders the real route table in a memory router, as the app does in the browser. */
export function renderApp(path = '/', initialLocale: Locale = 'is') {
  const router = createMemoryRouter(routes, { initialEntries: [path] });
  return render(
    <LocaleProvider initialLocale={initialLocale}>
      <RouterProvider router={router} />
    </LocaleProvider>,
  );
}
