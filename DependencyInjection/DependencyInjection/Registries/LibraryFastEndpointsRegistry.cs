using System.Diagnostics.CodeAnalysis;
using Digital.Health.Library.DependencyInjection.Abstractions;
using Directorate.Health.Library.FastEndpoints.VersionEndpoint;
using Directorate.Health.Library.FastEndpoints.VersionEndpoint.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Directorate.Health.TemplateUI.DependencyInjection.Registries;

/// <summary>
/// Registers the services behind the standard <c>/api/version</c> endpoint.
/// </summary>
[ExcludeFromCodeCoverage]
public class LibraryFastEndpointsRegistry : IServiceRegistry
{
    /// <inheritdoc />
    public void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IVersionInfo, VersionInfo>();
    }
}
