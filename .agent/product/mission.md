# Mission

Reference repository for a **hosted React UI** at the Directorate of Health in Iceland (Þróunarhandbók 6. útg., kafli 8.2.2.2). It shows how one ASP.NET service provides both the API and the static React UI, built and deployed as one unit.

## Purpose
- Show contractors the edition 6 hosting route: React UI in `wwwroot` of the ASP.NET service that serves its API (kafli 8.2.2.14)
- Show the .NET build owning the front-end build (MSBuild target, kafli 8.2.2.10)
- Give AI tools enough context in `.agent/` to rebuild the front end without specialist knowledge (kafli 8.2.2.11, 11.1.4)

## Key Principles
- Thin client: the UI displays what the API returns; business rules and authorization stay in .NET
- One solution, one build command, one container, one Kubernetes chart
- SH layered layout for the .NET part (`Clients/`, `Core/`, `Endpoints/`, `Managers/`, `DependencyInjection/`, `Tests/`)
- Few front-end dependencies, each one recorded in an ADR
- Icelandic first, English second (kafli 10.3)

## Reference Implementations
- Stafraen-Heilsa/template-repo-react-frontend - canonical template
- Stafraen-Heilsa-Samples/dotnet-frontend-reference - Razor Pages + HTMX sibling sample (shared .NET conventions)
- Stafraen-Heilsa-Samples/dotnet-backend-reference - FastEndpoints conventions
