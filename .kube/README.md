# Kubernetes deployment configuration

This folder contains the Helm chart and ArgoCD Application manifest used to
deploy `TEMPLATE-ui-web` to the Directorate of Health Kubernetes
cluster.

## Layout

- `deployments/TEMPLATE-ui-web/` — Helm chart rendered by ArgoCD.
  - `Chart.yaml`, `values.yaml`
  - `templates/deployment.yaml` — `Deployment` + `Service` with health
    probes and resource limits.
- `charts/root-app/templates/TEMPLATE-ui-web.yml` — ArgoCD
  `Application` manifest pointing at the Helm chart.

## Runtime configuration

The API base URL (`VITE_API_BASE_URL`) is baked into the static bundle at
Docker build time via the `--build-arg` flag. No runtime environment
variable injection is needed — the container serves the pre-built SPA
through nginx.
