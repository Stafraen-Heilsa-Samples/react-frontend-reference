using System.Diagnostics.CodeAnalysis;
using Digital.Health.Library.DependencyInjection.Abstractions;
using Directorate.Health.Library.StandardProviders;
using Directorate.Health.Library.StandardProviders.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Directorate.Health.TemplateUI.DependencyInjection.Registries;

/// <summary>
/// Registers the shared providers from <c>Directorate.Health.Library.StandardProviders</c>
/// (Þróunarhandbók 6. útg., Viðaukar 12.7). Add the providers a project needs here rather than writing
/// its own JSON, date or GUID helpers.
/// </summary>
[ExcludeFromCodeCoverage]
public class SharedProvidersLibraryRegistry : IServiceRegistry
{
    /// <inheritdoc />
    public void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddTransient<IJsonSerializer, JsonSerializer>();
    }
}
