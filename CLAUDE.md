# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

TEMPLATE UI Web (`TEMPLATE-ui-web`) is a React admin UI template for Iceland's Directorate of Health (Embætti landlæknis). It is a **hosted React UI** (Þróunarhandbók 6. útg., kafli 8.2.2) and a **thin client** presentation layer: all business logic, authorization and data live in the .NET backend API.

Edition 6 requires the built static files to be served from `wwwroot` of the ASP.NET service that hosts the API (kafli 8.2.2.14). This sample still ships a separate nginx container. See "Hosting" in `README.md` before changing deployment files.

## Build, Test & Quality Commands

```bash
npm ci                 # Install locked dependencies (Node.js >= 22.12)
npm run dev            # Vite dev server
npm run lint           # ESLint flat config, --max-warnings 0
npm run format:check   # Prettier
npm test               # Vitest + React Testing Library + coverage (thresholds 65%)
npm run typecheck      # tsc --noEmit
npm run build          # tsc --noEmit && vite build (static bundle, no Node.js at runtime)
```

All of these must pass before a PR. Never weaken ESLint rules, tsconfig flags or coverage thresholds without a documented, buyer-approved exception (Viðaukar 15.3.1 and 15.3.2).

## Architecture & Key Rules

Detailed architecture and policy documents live in the `.agent/` folder:

| File | Contents |
|------|----------|
| [`.agent/architecture.md`](.agent/architecture.md) | Front-end layer structure, API layer design, data flow, state management, security |
| [`.agent/tech-stack.md`](.agent/tech-stack.md) | Approved/prohibited technologies, mandatory conditions |
| [`.agent/code-style.md`](.agent/code-style.md) | Naming conventions, component structure, TypeScript rules, Tailwind usage, import order |
| [`.agent/test-rules.md`](.agent/test-rules.md) | Coverage requirements, test types, CI quality gates, test data rules |

**Read these files before making significant changes.** Key points are summarized below.

### Critical Constraints

- **No business logic in the front end.** The UI fetches, displays and sends user actions to the backend.
- **No authorization decisions.** The front end shows or hides UI based on API permissions; the backend enforces them.
- **TypeScript `strict`**, plus `exactOptionalPropertyTypes`, `noUncheckedSideEffectImports`, `noUncheckedIndexedAccess`. No `any`, no non-null assertions (`!`).
- **No Node.js in production.** The output is a static bundle.
- **Named exports only.** `import/no-default-export` is on; only `vite.config.ts` is exempt.
- **No barrel files** (`index.ts` re-exports). Import directly from source files.
- **All user-visible text comes from `src/locales/`.** Add every key to both `is.ts` and `en.ts`.

### Tech Stack

- **React 18** + **TypeScript** + **Vite** + **Tailwind CSS v4**
- **React Router v7** (`react-router`) in browser-only mode
- **Radix UI** primitives (shadcn/ui pattern in `src/components/Sameiginlegt/`)
- **Lucide React** for icons
- **Vitest**, **React Testing Library**, **axe-core** for tests; **ESLint 9** + **Prettier** for quality
- Path alias: `@` → `./src` (configured in `vite.config.ts` and `tsconfig.json`)

### Source Structure

```
src/
├── main.tsx                 # Entry point
├── App.tsx                  # LocaleProvider + RouterProvider
├── pages/                   # Screens and routes (routes.tsx, Home.tsx); sub-folders per feature area
├── components/
│   └── Sameiginlegt/        # Shared components: Layout, LocaleProvider, shadcn/ui primitives
├── hooks/                   # useLocale, useIsMobile, use<Domain> data hooks
├── api/                     # client.ts + one <FeatureArea>.ts per backend feature area
├── types/                   # API types (OpenAPI-generated where possible)
├── locales/                 # is.ts (default), en.ts, messages.ts
└── styles/                  # CSS: tailwind, theme, fonts
Tests/UnitTests/             # *.test.ts(x), mirrors src/
```

Keep it flat, with no more than three folder levels (kafli 9.5.5). ESLint `import/no-restricted-paths` enforces the layering: `components/` must not import `pages/`; `hooks/` must not import `pages/` or `components/`; `api/` must not import UI code; `types/` and `locales/` import nothing internal.

### API Layer

- `api/client.ts` handles shared concerns: base URL, headers, error handling. It throws `ApiRequestError` (see `types/api.ts`).
- `api/<FeatureArea>.ts` holds typed functions per backend feature area.
- Custom hooks (`hooks/use<Domain>.ts`) wrap API modules; components never call `fetch` directly.

### Component Conventions

- **Function declarations** for components (`function Foo()`, not `const Foo = () =>`)
- Props interface named `{ComponentName}Props`, defined above the component
- Destructure props in the function signature
- Tailwind class order: layout > sizing > spacing > typography > colors > borders > effects > responsive > state
- Extract repeated styles into shared components, not `@apply` CSS

### State Management

- Use `useState`, `useReducer`, React Context. Avoid Redux, MobX, Zustand (prohibited, kafli 8.2.2.9).
- If complex state is needed, the logic belongs in the backend.

### UI Language

The default UI language is **Icelandic**, with English as the second language (kafli 10.3). `LocaleProvider` keeps `<html lang>` in sync. Translation keys are prefixed by page or component, e.g. `layout.mainNavigation`.
