# .kube - Kubernetes and Argo CD deployment

Helm chart used to deploy `TEMPLATE-ui-web` through Argo CD (GitOps). There is one chart because there is one service: the ASP.NET service that provides the API and serves the React UI from `wwwroot` (Þróunarhandbók 6. útg., kafli 8.2.2.14). There is no separate UI container.

This is a reference copy: every environment-specific value is a placeholder.

## Folder structure

```
.kube/
└── deployments/
    └── TEMPLATE-ui-web/
        ├── Chart.yaml                # Helm chart metadata
        ├── values.yaml               # Default values (image tag, registry, environment)
        └── templates/
            ├── deployment.yaml       # Deployment, Service and pod annotations
            └── serviceaccount.yml    # Per-service ServiceAccount used as the Vault identity
```

## Deployment flow

1. CI builds and tests the solution, then runs `dotnet publish`. The MSBuild target builds the React UI into `wwwroot` as part of that.
2. The workflow packages the publish output into a Docker image (no build inside Docker) and pushes it to the container registry (`ghcr.io/<org>`).
3. The workflow updates the image tag in the Argo CD infrastructure repository for the target environment (`<env>-argo-infra-repo`).
4. Argo CD syncs the change to the cluster.

| Branch prefix | Environment | Docker tag |
|---------------|-------------|------------|
| `test/*` | Development | `latest-dev` |
| `qa/*` | QA / pre-production | `latest-qa` |
| `release/*` | Production | `latest` |

## Vault secrets

The complete `appsettings.json` for each environment is stored in HashiCorp Vault at `<vault-secret-path>`.
The Vault Agent init container writes it to `/vault/secret/appsettings.json`, and the container start
command copies it to `appsettings.override.json`, which the .NET configuration system loads.

The pod runs under its own ServiceAccount (`serviceaccount.yml`) and authenticates to Vault with the
`<vault-role>` role. The ServiceAccount name must match the service segment of `<vault-secret-path>`.

Stafræn Heilsa operations creates the secret and configures the Vault role for a new service; request this before the first deploy.

## Environment values

- `ASPNETCORE_ENVIRONMENT` - the .NET environment name
- `CONTAINER_TAG` / `CONTAINER_REGISTRY` - image tag and registry, set in `values.yaml`

The React UI has no runtime configuration of its own. It calls the API on the same origin (`/api/...`), so no API base URL is baked into the bundle.

## Health checks and metrics

- Liveness: `/system/alive`
- Readiness: `/system/ready`
- Prometheus: `/system/metrics` (scrape annotations on the Service)

## Cluster ingress

The service is published at `https://your-service.example.is`. The ingress rule lives in the
infrastructure repository, not in this repository, and looks similar to:

```yaml
- host: your-service.example.is
  http:
    paths:
      - path: /
        pathType: Prefix
        backend:
          service:
            name: TEMPLATE-ui-web  # metadata.name of the Service in templates/deployment.yaml
            port:
              number: 80           # spec.ports.port of the same Service
```

New hostnames are set up by Stafræn Heilsa operations.
