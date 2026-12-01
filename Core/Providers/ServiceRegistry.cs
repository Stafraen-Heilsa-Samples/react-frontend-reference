using System.Diagnostics.CodeAnalysis;
using Digital.Health.Library.DependencyInjection.Abstractions;
using Directorate.Health.TemplateUI.Core.Providers.Interfaces.Providers;
using Directorate.Health.TemplateUI.Core.Providers.Providers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Directorate.Health.TemplateUI.Core.Providers;

/// <summary>
/// Registers the providers in this project. Discovered by <c>AddServiceRegistries</c> at startup.
/// </summary>
[ExcludeFromCodeCoverage]
public class ServiceRegistry : IServiceRegistry
{
    /// <inheritdoc />
    public void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddTransient<IAuthenticatedUserProvider, AuthenticatedUserProvider>();
    }
}
