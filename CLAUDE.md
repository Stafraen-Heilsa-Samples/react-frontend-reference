# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

TEMPLATE UI Web (`TEMPLATE-ui-web`) — a React admin UI template for Iceland's Directorate of Health (Embætti landlæknis). This is a **thin client** presentation layer; all business logic, authorization, and data live in the .NET backend API.

## Build & Dev Commands

```bash
npm install       # Install dependencies
npm run dev       # Vite dev server
npm run build     # Production build (static bundle, no Node.js at runtime)
```

No test runner is configured yet. When added, use Vitest (see test rules in `.agent/test-rules.md`).

## Architecture & Key Rules

Detailed architecture and policy documents live in the `.agent/` folder:

| File | Contents |
|------|----------|
| [`.agent/architecture.md`](.agent/architecture.md) | Frontend layer structure, API layer design, data flow, state management, security |
| [`.agent/tech-stack.md`](.agent/tech-stack.md) | Approved/prohibited technologies, mandatory conditions |
| [`.agent/code-style.md`](.agent/code-style.md) | Naming conventions, component structure, TypeScript rules, Tailwind usage, import order |
| [`.agent/test-rules.md`](.agent/test-rules.md) | Coverage requirements, test types, CI quality gates, test data rules |

**Read these files before making significant changes.** Key points summarized below.

### Critical Constraints

- **No business logic in the frontend** — the UI fetches, displays, and sends user actions to the backend
- **No authorization decisions** — frontend shows/hides UI based on API permissions, backend enforces
- **TypeScript `strict: true`** — no `any`, no non-null assertions (`!`), no type assertions (`as`)
- **No Node.js in production** — output is a static bundle
- **Named exports only** — no `export default` (except `App.tsx` root)
- **No barrel files** (`index.ts` re-exports) — import directly from source files

### Tech Stack

- **React 18** + **TypeScript** + **Vite** + **Tailwind CSS v4**
- **React Router v7** (`react-router`) for routing
- **Radix UI** primitives (via shadcn/ui pattern in `src/app/components/ui/`)
- **Lucide React** for icons
- **Recharts** for charts
- Path alias: `@` → `./src` (configured in `vite.config.ts` and `tsconfig.json`)

### Source Structure

```
src/
├── main.tsx                    # Entry point
├── app/
│   ├── App.tsx                 # Router provider
│   ├── routes.tsx              # Route definitions (react-router)
│   ├── components/
│   │   ├── Layout.tsx          # Shell with sidebar nav + Outlet
│   │   └── ui/                 # Radix-based primitives (shadcn/ui)
│   ├── contexts/               # React contexts (auth, theme, etc.)
│   ├── hooks/                  # Custom hooks for data fetching
│   ├── pages/                  # Page components (one per route)
│   └── utils/                  # Helper functions
├── api/
│   ├── client.ts               # Base API client
│   ├── types.ts                # Shared API types
│   └── endpoints/              # Domain-specific API modules
└── styles/                     # CSS: tailwind, theme, fonts
```

### API Layer

Follow the **base client + domain modules** pattern from `.agent/architecture.md`:
- `api/client.ts` — shared concerns (base URL, auth headers, error handling)
- `api/endpoints/<domain>.api.ts` — typed functions per domain
- Custom hooks (`hooks/use<Domain>.ts`) wrap API modules — components never call `fetch` directly

### Component Conventions

- **Function declarations** for components (`function Foo()`, not `const Foo = () =>`)
- Props interface named `{ComponentName}Props`, defined above the component
- Destructure props in function signature
- Tailwind class order: layout > sizing > spacing > typography > colors > borders > effects > responsive > state
- Extract repeated styles into shared components, not `@apply` CSS

### State Management

- Use `useState`, `useReducer`, React Context — avoid Redux, MobX, Zustand
- If complex state is needed, that's a sign the logic belongs in the backend

### UI Language

The application UI is in **Icelandic**. Navigation labels, user-facing text, and form labels use Icelandic.
