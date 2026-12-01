# Code Style — React Gold Standard

> **Applies to:** React + TypeScript + Tailwind CSS frontends
> **Principle:** Code must be simple enough for full AI reconstruction. Clarity over cleverness.

---

## 1. File & Folder Naming

| Item | Convention | Example |
|------|-----------|---------|
| **Components** | PascalCase `.tsx` | `PatientCard.tsx` |
| **Hooks** | camelCase with `use` prefix `.ts` | `usePatients.ts` |
| **API modules** | `src/api/`, named after the backend feature area | `Patients.ts` |
| **Utility files** | camelCase `.ts` | `formatKennitala.ts` |
| **Type files** | `src/types/`, one file per feature area | `patients.ts` |
| **Test files** | Same name with `.test.tsx` / `.test.ts`, under `Tests/UnitTests/` mirroring `src/` | `Tests/UnitTests/components/Patients/PatientCard.test.tsx` |
| **Feature-area folders** | Same name as the backend feature area (`Endpoints/` or `Controllers/`); shared components in `components/Sameiginlegt/` (Viðaukar 16.4) | `components/Patients/` |

---

## 2. Component Structure

Every component file follows this order:

```tsx
// 1. Imports
import { useState } from 'react';
import { StatusBadge } from '@/components/Patients/StatusBadge';

// 2. Types / interfaces
interface PatientCardProps {
  name: string;
  kennitala: string;
  status: 'active' | 'inactive';
}

// 3. Component (named export)
export function PatientCard({ name, kennitala, status }: PatientCardProps) {
  // hooks first
  const [expanded, setExpanded] = useState(false);

  // handlers
  function handleToggle() {
    setExpanded((prev) => !prev);
  }

  // render
  return (
    <article aria-label={`Patient: ${name}`}>
      <h3>{name}</h3>
      <p>{kennitala}</p>
      <button onClick={handleToggle} aria-expanded={expanded}>
        {expanded ? 'Collapse' : 'Expand'}
      </button>
    </article>
  );
}
```

### Rules

- **Named exports only** — no `export default`. This keeps imports explicit and grep-friendly.
- **One component per file.** Small helper components used only by the parent are the sole exception — keep them in the same file, unexported.
- **No barrel files** (`index.ts` that re-exports). Import directly from the source file.
- **Props interface above the component**, in the same file. Name it `{ComponentName}Props`.
- **Destructure props** in the function signature.
- **Function declarations** (`function Foo()`) for components, not arrow functions assigned to variables.

---

## 3. TypeScript

### Strict Mode

`tsconfig.json` follows Þróunarhandbók 6. útg., Viðaukar 15.5.2 and 15.5.3 (hosted React UI). No exceptions without a buyer-approved ADR.

- Set to `true`: `strict`, `noImplicitReturns`, `noUnusedLocals`, `noUnusedParameters`, `exactOptionalPropertyTypes`, `noUncheckedSideEffectImports`. This sample also enables `noUncheckedIndexedAccess`.
- `strict` already covers `alwaysStrict`, `noImplicitAny`, `strictNullChecks`, `strictFunctionTypes` and `useUnknownInCatchVariables`. Do not list them separately and never switch one off.
- Hosted React UI values: `jsx: react-jsx`, `module: ESNext`, `moduleResolution: bundler`, `isolatedModules: true`, `target` ES2020 or newer, `noEmit: true`. Vite emits the output, so `outDir` and `sourceMap` are not set in tsconfig.
- With `exactOptionalPropertyTypes`, write optional properties that may receive `undefined` as `prop?: T | undefined`.

### Linting

- `npm run lint` runs ESLint with `--max-warnings 0`: warnings are errors (Viðaukar 15.4).
- All React, hooks and jsx-a11y rules are errors (Viðaukar 15.3.2). Do not add `eslint-disable` comments without a documented, approved exception.
- Formatting is Prettier's job (`npm run format:check`). Do not add layout rules to ESLint.

### Types vs Interfaces

| Use | When |
|-----|------|
| `interface` | Object shapes (props, API responses, domain models) |
| `type` | Unions, intersections, mapped types, primitives |

### General Rules

- **No `any`** — use `unknown` and narrow with type guards when the type is truly unknown.
- **No non-null assertions** (`!`) — handle null/undefined explicitly.
- **No type assertions** (`as`) unless interfacing with untyped third-party code. Prefer type guards.
- **Discriminated unions** for state:

```tsx
type QueryState<T> =
  | { status: 'idle' }
  | { status: 'loading' }
  | { status: 'success'; data: T }
  | { status: 'error'; error: string };
```

---

## 4. Hooks

### Custom Hook Pattern

```tsx
// hooks/usePatients.ts
import { useState, useEffect } from 'react';
import { patientsApi } from '@/api/Patients';
import type { QueryState } from '@/types/api';
import type { Patient } from '@/types/patients';

export function usePatients() {
  const [state, setState] = useState<QueryState<Patient[]>>({ status: 'idle' });

  useEffect(() => {
    setState({ status: 'loading' });
    patientsApi
      .list()
      .then((data) => setState({ status: 'success', data }))
      .catch((error) => setState({ status: 'error', error: error.message }));
  }, []);

  return state;
}
```

### Rules

- Hooks always start with `use`.
- One hook per file.
- Hooks call API modules — never `fetch` directly.
- Always return typed state, never raw promises.

---

## 5. Styling (Tailwind CSS)

### Rules

- **Tailwind utility classes** are the primary styling method.
- **No inline `style` props** unless truly dynamic (e.g. calculated widths).
- **No CSS-in-JS** runtime libraries.
- **No global CSS** except for Tailwind's base/components/utilities layers and CSS custom properties.

### Class Organization

Order Tailwind classes consistently: layout > sizing > spacing > typography > colors > borders > effects > responsive > state.

```tsx
// Good — consistent order
<div className="flex items-center gap-4 p-4 text-sm text-gray-700 border rounded-lg hover:bg-gray-50">

// Avoid — random order
<div className="hover:bg-gray-50 text-sm flex rounded-lg border p-4 gap-4 text-gray-700 items-center">
```

### Extracting Repeated Styles

- Extract repeated class combinations into shared components, not `@apply` CSS.
- For component variants, map a typed prop to class strings in the component. Do not add a variants library without an ADR (kafli 8.2.2.11).

---

## 6. Import Order

```tsx
// 1. React
import { useState, useEffect } from 'react';

// 2. Third-party libraries
import { useNavigate } from 'react-router';
import { Calendar } from 'lucide-react';

// 3. Internal: components, hooks, API
import { Layout } from '@/components/Sameiginlegt/Layout';
import { usePatients } from '@/hooks/usePatients';
import { patientsApi } from '@/api/Patients';

// 4. Types (type-only imports)
import type { Patient } from '@/types/patients';

// 5. Styles (if any)
import './PatientCard.css';
```

---

## 7. Accessibility

- Use semantic HTML elements (`<main>`, `<nav>`, `<section>`, `<button>`, `<label>`).
- Add `aria-*` attributes where semantic HTML is insufficient.
- All interactive elements must be keyboard-accessible.
- Form inputs must have associated `<label>` elements.
- Images must have `alt` text.
- Use `role` attributes sparingly — prefer semantic elements.
