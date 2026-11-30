# Tech Stack — React Thin Client

> **Source:** Technology Policy for Digital Solutions, 1st edition, April 2026
> **Premise:** Frontend code is built exclusively with AI development tools and must be simple enough for full reconstruction in very short time.

---

## 1. Approved Stack — Frontend

| Component | Choice | Notes |
|-----------|--------|-------|
| **Language** | TypeScript (`strict: true`) | Only permitted language on the frontend |
| **UI framework** | React | Only permitted SPA framework |
| **Backend communication** | REST API + JSON | All data fetched/sent via .NET API |
| **API documentation** | OpenAPI (Swagger) | Frontend builds against a documented contract |
| **Accessibility** | WCAG 2.2 AA + selected AAA | WAI-ARIA attributes mandatory |

### Runtime

- **No Node.js in production.** The React frontend is a statically built bundle served from a container/CDN.
- **Built in CI/CD** — the frontend is a compiled artifact, not a running Node process.

---

## 2. DOs — What you MUST do

### TypeScript & Code Quality

- **DO** set `strict: true` in `tsconfig.json` — no implicit any, null, or undefined
- **DO** type all props, state, API responses, and event handlers
- **DO** use discriminated unions for complex states (e.g. loading / success / error)
- **DO** keep components small and focused — one purpose per component
- **DO** auto-generate types from the OpenAPI schema where possible

### Architecture & Design

- **DO** keep the frontend as a thin presentation layer — no business logic
- **DO** fetch all data from the .NET backend API — the frontend is a thin client
- **DO** let the backend handle all authorization — the frontend displays but never enforces
- **DO** handle all form submissions as API calls, not `<form action>`
- **DO** use React error boundaries to catch UI errors
- **DO** have loading, success, and error states for every API call
- **DO** follow KISS, DRY, and YAGNI — radically simple

### Accessibility (WCAG)

- **DO** use semantic HTML (`<main>`, `<nav>`, `<button>`, `<label>`)
- **DO** add `aria-*` attributes where semantic HTML is insufficient
- **DO** ensure keyboard accessibility on all interactive elements
- **DO** test with a screen reader (e.g. NVDA, VoiceOver) before every release
- **DO** run automated accessibility tests in CI (e.g. axe-core, jest-axe)
- **DO** meet WCAG AA contrast ratio requirements

### Security

- **DO** never store tokens or secrets in source code
- **DO** sanitize all data before rendering to prevent XSS
- **DO** never send sensitive data in query parameters — use the request body
- **DO** rely exclusively on the backend for authorization decisions

### AI Crafting & Reconstructability

- **DO** build frontend code with AI development tools (Claude, Cursor, Devin, etc.)
- **DO** keep the codebase simple enough for full reconstruction in very short time
- **DO** avoid deep component trees and complex state management patterns
- **DO** document which AI tools were used during development

---

## 3. DON'Ts — What you MUST NOT do

### Strictly prohibited — frameworks & runtime

| Prohibited | Reason |
|------------|--------|
| **Angular, Vue, Svelte** | Not part of the approved tech stack |
| **Next.js, Remix, Gatsby, Astro** | Node.js-based meta-frameworks — prohibited |
| **Node.js in production** | No Node.js runtime in the production environment |
| **NestJS, Express, Fastify** | Backend work is exclusively in .NET/C# |
| **JavaScript (not TypeScript)** | TypeScript strict mode only |

### Strictly prohibited — architecture & patterns

| Prohibited | Reason |
|------------|--------|
| **Business logic in the frontend** | All logic belongs in the .NET backend |
| **Authorization in the frontend** | Frontend displays permissions — backend enforces them |
| **Direct database connections** | Frontend communicates only with the REST API |
| **Server-side rendering via Node** | Frontend is a static build, not a Node SSR process |
| **GraphQL, tRPC, or similar** | REST API + JSON is the baseline |

### Strictly prohibited — security

| Prohibited | Reason |
|------------|--------|
| **Tokens/secrets in code** | Never in source code or environment files committed to repo |
| **Custom auth solutions** | Use only recognized, stable libraries |
| **Health data in console.log** | Sensitive data must never be logged on the frontend |
| **Unsanitized data rendered to DOM** | XSS prevention — sanitize everything |

### Strictly prohibited  (red flags)

| Prohibited | Why |
|-------|-----|
| **Heavy state management (e.g. Redux Saga)** | Increases complexity, reduces reconstructability |
| **Deeply nested component trees (>4-5 levels)** | Hinders reconstruction and maintenance |
| **Third-party UI libraries not in active LTS** | Obsolescence risk, framework churn |
| **CSS-in-JS runtime libraries** | Unnecessary complexity; plain CSS/CSS Modules suffice |
| **Custom routing frameworks** | Use a recognized, maintained library |

---

## 4. Approved Libraries

| Library | Purpose |
|---------|---------|
| React 18 | UI framework |
| TypeScript | Language (strict mode) |
| Vite | Build tool and dev server |
| Tailwind CSS v4 | Utility-first CSS framework |
| React Router v7 | Client-side routing |
| Radix UI (shadcn/ui) | Accessible UI primitives |
| Lucide React | Icon library |
| Recharts | Charts and data visualization |
| React Hook Form | Form state management |
| date-fns | Date utilities |
| clsx + tailwind-merge | CSS class composition |
| class-variance-authority | Component variants |
