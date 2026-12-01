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

## Related documentation

- [`.kube/README.md`](../.kube/README.md): Kubernetes and Argo CD deployment
- [`.agent/`](../.agent/README.md): product context and coding standards for AI tools
- [`.agent/standards/deployment/hosting.md`](../.agent/standards/deployment/hosting.md): how the UI is built and served
