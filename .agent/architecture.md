# Architecture — React Thin Client

> **Source:** Technology Policy for Digital Solutions, 1st edition, April 2026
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

```
src/
├── api/                        # All backend communication
│   ├── client.ts               # Base client — shared concerns only
│   │                           #   (base URL, auth headers, error handling,
│   │                           #    response parsing, retry logic)
│   ├── types.ts                # Shared API types (ApiError, PaginatedResponse, etc.)
│   └── endpoints/              # Domain-specific API modules
│       ├── example.api.ts      # Example domain endpoints
│       └── auth.api.ts         # Auth endpoints (login, logout, refresh)
│
├── app/
│   ├── App.tsx                 # Application root
│   ├── routes.tsx              # Route definitions
│   ├── components/             # Reusable UI components
│   │   ├── ui/                 # Primitives (Button, Input, Modal, Table…)
│   │   └── Layout.tsx          # App shell (sidebar nav + content area)
│   ├── contexts/               # React contexts (auth, theme, etc.)
│   ├── hooks/                  # Custom React hooks (data fetching, local state)
│   ├── pages/                  # Pages / views — one page per route
│   └── utils/                  # Helper functions (formatting, sanitization)
│
├── styles/                     # CSS: tailwind, theme, fonts
└── main.tsx                    # Entry point
```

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
// api/endpoints/example.api.ts
import { client } from '../client';
import type { Example, CreateExampleRequest } from './example.types';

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
import { exampleApi } from '../api/endpoints/example.api';
import type { Example } from '../api/endpoints/example.types';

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
