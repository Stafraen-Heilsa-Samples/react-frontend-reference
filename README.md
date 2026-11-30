# React Front-end Reference (Leið B)

This repository is a reference copy of the Stafræn Heilsa React front-end template ([Stafraen-Heilsa/template-repo-react-frontend](https://github.com/Stafraen-Heilsa/template-repo-react-frontend)), the "Leið B" route in the development handbook (Þróunarhandbók). It is a thin-client presentation layer: all business logic, authorization and data reside in the .NET backend API.

- It is **illustrative**. Do not copy code from it into a delivery without review.
- Start new projects from the template, not from this repository.
- Infrastructure names are placeholders (`<env>-argo-infra-repo`, `ghcr.io/<org>`, `<review-prompt-repo>`), so the deployment files do not work as-is.
- Package versions in this repository are indicative. They show which packages are used, not which versions to pin. Projects delivered to Stafræn Heilsa must use versions that include the latest security patches and must keep them current, as described in the development handbook (Þróunarhandbók) and technology policy (Tæknistefna).
- The review criteria applied to this stack are published in the `gervigreind` repository (`kóðaskil/aspnet-frontend`).

## Tech Stack

- React 18, TypeScript (strict), Vite, Tailwind CSS v4
- React Router v7 for routing
- Radix UI primitives (shadcn/ui pattern) for UI components
- Lucide React for icons, Recharts for charts

## Getting Started

```bash
npm install       # Install dependencies
npm run dev       # Start Vite dev server
npm run build     # Production build (static bundle)
```

## Project Structure

```
src/
├── main.tsx                    # Entry point
├── app/
│   ├── App.tsx                 # Router provider
│   ├── routes.tsx              # Route definitions
│   ├── components/
│   │   ├── Layout.tsx          # App shell (sidebar nav + content area)
│   │   └── ui/                 # Reusable UI primitives (shadcn/ui)
│   ├── contexts/               # React contexts (auth, theme, etc.)
│   ├── hooks/                  # Custom hooks for data fetching
│   ├── pages/                  # Page components (one per route)
│   └── utils/                  # Helper functions
├── api/
│   ├── client.ts               # Base API client
│   ├── types.ts                # Shared API types
│   └── endpoints/              # Domain-specific API modules
└── styles/                     # Tailwind, theme, and font CSS
```

## Architecture Guidelines

Detailed architecture and coding policies are in the `.agent/` folder:

- [`.agent/architecture.md`](.agent/architecture.md) — Frontend layer structure, API design, data flow
- [`.agent/tech-stack.md`](.agent/tech-stack.md) — Approved and prohibited technologies
- [`.agent/code-style.md`](.agent/code-style.md) — Naming, component structure, TypeScript, Tailwind conventions
- [`.agent/test-rules.md`](.agent/test-rules.md) — Coverage requirements, test types, CI quality gates

## Using as a Template

When creating a new frontend project from this template:

1. Clone or copy this repository
2. Find and replace `TEMPLATE-ui-web` with your service name (e.g. `my-service-ui-web`)
3. Update `index.html` title
4. Update `CLAUDE.md` project overview
5. Update `.kube/` Vault paths and ArgoCD references
6. Set `VITE_API_BASE_URL` build arg in your CI/CD pipeline to point to your backend API
7. Add your domain-specific pages, API endpoints, and hooks
