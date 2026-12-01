#if DEBUG
using Microsoft.AspNetCore.Authentication;

namespace Directorate.Health.TemplateUI.Clients.TemplateWebClient.Authentication;

/// <summary>
/// Registration helpers for <see cref="DevelopmentAuthenticationHandler"/>. Compiled out of Release builds,
/// like the handler.
/// </summary>
public static class DevelopmentAuthenticationExtensions
{
    /// <summary>
    /// Evaluates the two runtime gates of the development bypass: the Development environment and the
    /// <c>DevAuthentication:Enabled</c> opt-in. The third gate is the <c>#if DEBUG</c> around this file.
    /// </summary>
    /// <param name="builder">The web application builder.</param>
    /// <returns><see langword="true"/> when the bypass should be activated.</returns>
    public static bool ShouldUseDevelopmentAuthentication(this WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder.Environment.IsDevelopment() &&
               builder.Configuration.GetValue(DevelopmentAuthenticationHandler.EnabledConfigurationKey, false);
    }

    /// <summary>
    /// Registers <see cref="DevelopmentAuthenticationHandler"/> under
    /// <see cref="DevelopmentAuthenticationHandler.SchemeName"/>.
    /// </summary>
    /// <param name="builder">The authentication builder.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static AuthenticationBuilder AddDevelopmentAuthentication(this AuthenticationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder.AddScheme<AuthenticationSchemeOptions, DevelopmentAuthenticationHandler>(
                                                                                                DevelopmentAuthenticationHandler.SchemeName,
                                                                                                displayName: "Development authentication bypass",
                                                                                                configureOptions: null);
    }
}
#endif
