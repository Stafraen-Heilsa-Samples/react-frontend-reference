using System.Diagnostics.CodeAnalysis;
using Digital.Health.Library.DependencyInjection.Abstractions;
using Directorate.Health.Library.Prometheus.Interfaces.MetricsProviders;
using Directorate.Health.Library.Prometheus.MetricsProviders;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Directorate.Health.TemplateUI.DependencyInjection.Registries;

/// <summary>
/// Registers the metric providers that the standard Prometheus library expects.
/// </summary>
[ExcludeFromCodeCoverage]
public class LibraryPrometheusRegistry : IServiceRegistry
{
    /// <inheritdoc />
    public void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddTransient<ICacheMetricsProvider, CacheMetricsProvider>();
        services.AddTransient<IApiMetricsProvider, ApiMetricsProvider>();
    }
}
