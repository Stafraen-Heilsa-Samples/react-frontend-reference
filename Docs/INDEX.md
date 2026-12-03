# Documentation index

Documentation for the React front-end reference (hosted React UI). The root [README](../README.md) covers the summary, build and run commands.

## Contents

- [Architecture decisions](#architecture-decisions)
- [Related documentation](#related-documentation)

## Architecture decisions

ADRs follow Þróunarhandbók 6. útg., kafli 15.2.2.

| ADR | Decision |
|-----|----------|
| [0001](adr/0001-hosted-react-ui.md) | Hosted React UI served by the ASP.NET API service: build route, TypeScript version, client-side routing, runtime dependencies |
| [0002](adr/0002-authentication-and-authorization.md) | Ísland.is and Saga sign-in with token exchange and a cookie session, `<Scope>-<Operation>` claims, 401 handling in the UI, the development-only authentication handler, why the API stays in this service |
| [0003](adr/0003-antiforgery.md) | Antiforgery (CSRF) protection: default-on token check for every unsafe `/api` request, token from `GET /api/session`, sign-out as `POST` |

## Related documentation

- [`.kube/README.md`](../.kube/README.md): Kubernetes and Argo CD deployment
- [`.agent/`](../.agent/README.md): product context and coding standards for AI tools
- [`.agent/standards/deployment/hosting.md`](../.agent/standards/deployment/hosting.md): how the UI is built and served
- [`.agent/standards/security/authentication.md`](../.agent/standards/security/authentication.md): authentication and authorization rules for AI tools
- Per-folder READMEs: [`Clients/`](../Clients/README.md), [`Core/`](../Core/README.md), [`Endpoints/`](../Endpoints/README.md), [`Managers/`](../Managers/README.md), [`DependencyInjection/`](../DependencyInjection/README.md), [`Tests/`](../Tests/README.md)
