# DependencyInjection

Service registration with the ServiceRegistry pattern from `Digital.Health.Library.DependencyInjection` (Þróunarhandbók 6. útg., Viðaukar 12.7).

Each project registers its own services in a class implementing `IServiceRegistry`; `builder.Services.AddServiceRegistries(builder.Configuration)` in `Program.cs` discovers and runs all of them. This project holds the registries for the standard libraries, which belong to no project of their own:

| Registry | Registers |
|----------|-----------|
| `LibraryFastEndpointsRegistry` | `IVersionInfo` for the standard `/api/version` endpoint |
| `LibraryPrometheusRegistry` | The metric providers the Prometheus library expects |
| `SharedProvidersLibraryRegistry` | Providers from `Directorate.Health.Library.StandardProviders` (`IJsonSerializer`) |

```csharp
public class ServiceRegistry : IServiceRegistry
{
    public void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddTransient<IOverviewManager, OverviewManager>();
    }
}
```

Never build a central registration file; a project that is not registered by its own `ServiceRegistry` fails at the first request that needs it, not at build time.
