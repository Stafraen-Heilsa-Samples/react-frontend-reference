# Architecture — React Thin Client

> **Sources:** Technology Policy for Digital Solutions, 1st edition, April 2026; Þróunarhandbók 6. útg. (January 2027)
> **Core principle:** The frontend is a thin presentation layer. All logic, security, and state of truth live in the backend.

---

## 1. High-Level Overview

```
┌──────────────────────────────────────────────────────────┐
│                     User / Browser                       │
│  ┌────────────────────────────────────────────────────┐  │
│  │         React Frontend (TypeScript strict)         │  │
│  │                                                    │  │
│  │  • Presentation layer only (UI rendering)          │  │
│  │  • No business logic                               │  │
│  │  • No authorization decisions                      │  │
│  │  • Static built bundle (no Node.js at runtime)     │  │
│  │  • WCAG 2.2 AA accessible                          │  │
│  └──────────────────────┬─────────────────────────────┘  │
└─────────────────────────┼────────────────────────────────┘
                          │ REST API + JSON (HTTPS/TLS)
                          │ OpenAPI contract
                          ▼
┌──────────────────────────────────────────────────────────┐
│              .NET Backend (C# / ASP.NET LTS)             │
│                                                          │
│  • All business logic and rules                          │
│  • Authorization (claims-based / RBAC)                   │
│  • Authentication (centralized + MFA)                    │
│  • Data access (Dapper.NET + hand-written SQL)           │
│  • Event-driven messaging where applicable               │
│  • Health and status check endpoints                     │
│  • Encrypted communications                              │
└──────────────────────────┬───────────────────────────────┘
                           │
                           ▼
┌──────────────────────────────────────────────────────────┐
│                    MS SQL Server                          │
│  • Hand-written SQL (Dapper.NET)                         │
│  • Version-controlled migrations                         │
│  • AES-256 encryption at rest                            │
│  • No Stored Procedures with business logic              │
│  • No Triggers or Scheduled Jobs                         │
└──────────────────────────────────────────────────────────┘
```

---

## 2. Frontend Layer Structure

The frontend is a thin client — it fetches data, renders it, and sends user actions to the backend. It makes no decisions on its own.

Folder layout follows Þróunarhandbók 6. útg., kafli 9.5.5 and Viðaukar 16.4 (hosted React UI). Keep it flat, with no more than three levels. Name sub-folders of `pages/`, `components/` and `api/` after the backend feature areas in `Endpoints/` or `Controllers/`. Components shared across feature areas go in `components/Sameiginlegt/`.

```
src/
├── main.tsx                    # Entry point
├── App.tsx                     # LocaleProvider + RouterProvider
├── pages/                      # Screens and routing (= Endpoints/ layer)
│   ├── routes.tsx              # Route table (RouteObject[])
│   └── Home.tsx
├── components/                 # React components that do not know where data comes from
│   └── Sameiginlegt/           # Shared: Layout, LocaleProvider, shadcn/ui primitives
├── hooks/                      # Custom hooks (useLocale, useIsMobile, use<Domain>)
├── api/                        # Backend communication (= Repositories/ApiAccess layer)
│   ├── client.ts               # Base client: base URL, headers, error handling
│   └── <FeatureArea>.ts        # One file per backend feature area
├── types/                      # Types, generated from OpenAPI where possible (= Core/)
│   └── api.ts                  # ApiError, ApiRequestError, PaginatedResponse, QueryState
├── locales/                    # is.ts (default), en.ts, messages.ts (kafli 10.3)
└── styles/                     # CSS: tailwind, theme, fonts
Tests/
└── UnitTests/                  # Vitest + React Testing Library, mirrors src/
```

Prohibited folders and concepts: `Store/`, `Redux/` or similar state layers; Node.js `Server/`, `API/` or `middleware/` layers; `pages/api/` (Viðaukar 16.4).

ESLint (`import/no-restricted-paths` in `eslint.config.js`) enforces the import direction. `pages/` may import `components/`, `hooks/` and `api/`, never the reverse. `types/` and `locales/` import nothing internal.

### Hosting

Edition 6 (kafli 8.2.2.14) allows one deployment route: the built static files are served from `wwwroot` of the ASP.NET service that hosts the API. The front-end build is part of the .NET build (kafli 8.2.2.10). This sample still has a separate nginx container. See "Hosting" in `README.md`.

### API Layer Design

The API layer follows a **base client + domain modules** pattern:

```
┌─────────────────────────────────────────────────┐
│  api/client.ts  (base client)                   │
│                                                 │
│  Shared concerns only:                          │
│  • Base URL configuration                       │
│  • Auth headers (Bearer token / cookies)        │
│  • Standard error handling & response parsing   │
│  • Retry logic                                  │
│  • Request/response interceptors                │
└────────────┬────────────────────────────────────┘
             │  imported by
     ┌───────┼───────┬───────────────┐
     ▼       ▼       ▼               ▼
  domain1  domain2  domain3        auth
  .api.ts  .api.ts  .api.ts       .api.ts
```

Each domain module imports the base client and exposes typed functions for its endpoints:

```typescript
// api/Examples.ts (one file per backend feature area)
import { client } from './client';
import type { Example, CreateExampleRequest } from '@/types/examples';

export const exampleApi = {
  list:   (params?: ListParams) => client.get<Example[]>('/api/v1/examples', { params }),
  getById: (id: string)         => client.get<Example>(`/api/v1/examples/${id}`),
  create:  (data: CreateExampleRequest) => client.post<Example>('/api/v1/examples', data),
};
```

---

## 3. State Management

- Use `useState`, `useReducer`, React Context — avoid Redux, MobX, Zustand.
- If complex state is needed, that is a sign the logic belongs in the backend.

### Custom Hook Pattern

```typescript
// hooks/useExamples.ts
import { useState, useEffect } from 'react';
import { exampleApi } from '@/api/Examples';
import type { QueryState } from '@/types/api';
import type { Example } from '@/types/examples';

export function useExamples() {
  const [state, setState] = useState<QueryState<Example[]>>({ status: 'idle' });

  useEffect(() => {
    setState({ status: 'loading' });
    exampleApi
      .list()
      .then((data) => setState({ status: 'success', data }))
      .catch((error) => setState({ status: 'error', error: error.message }));
  }, []);

  return state;
}
```

---

## 4. Security Rules

| Rule | Description |
|------|-------------|
| No tokens in code | Never store secrets or tokens in source code |
| Sanitize output | Prevent XSS — sanitize all data before rendering |
| No secrets in query params | Use the request body for sensitive data |
| Backend enforces auth | Frontend only displays permissions, never enforces |
| No health data in console | Sensitive data must never be logged in the frontend |
