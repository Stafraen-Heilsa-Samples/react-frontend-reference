using Directorate.Health.TemplateUI.Core.Configuration.Authorization;
using Microsoft.AspNetCore.Authorization;

namespace Directorate.Health.TemplateUI.Clients.TemplateWebClient.Authorization;

/// <summary>
/// The authorization policies of the application (Þróunarhandbók 6. útg., kafli 12.3).
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><description><b>Application access</b> (default and fallback policy): an authenticated user with the
/// <c>Authorized.&lt;ApplicationName&gt;</c> claim. Applies to every endpoint, page and the React shell unless
/// it is marked anonymous, so nothing is reachable by forgetting an attribute.</description></item>
/// <item><description><b>One policy per permission</b> in <see cref="PermissionClaims.All"/>, named after it:
/// application access plus the <c>&lt;Scope&gt;-&lt;Operation&gt;</c> claim. An endpoint opts in with
/// <c>Policies(PermissionClaims.X)</c>.</description></item>
/// </list>
/// Claims-based only, never role-based (kafli 12.3.4).
/// </remarks>
public static class AuthorizationPolicies
{
    /// <summary>
    /// Registers the application access policy as default and fallback, and one policy per permission.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="applicationName">The application name registered with the authorization service.</param>
    /// <returns>The authorization builder, for chaining.</returns>
    public static AuthorizationBuilder AddApplicationAuthorization(this IServiceCollection services, string applicationName)
    {
        var applicationAccess = new AuthorizationPolicyBuilder()
                                .RequireAuthenticatedUser()
                                .RequireClaim(PermissionClaims.ApplicationAccessClaim(applicationName))
                                .Build();

        var builder = services.AddAuthorizationBuilder()
                              .SetDefaultPolicy(applicationAccess)
                              .SetFallbackPolicy(applicationAccess);

        foreach (var permission in PermissionClaims.All)
        {
            builder.AddPolicy(permission, policy => policy.Combine(applicationAccess).RequireClaim(permission));
        }

        return builder;
    }
}
