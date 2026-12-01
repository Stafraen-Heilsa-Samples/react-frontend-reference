using Directorate.Health.TemplateUI.Core.Configuration.Authorization;
using Directorate.Health.TemplateUI.Core.Providers.Interfaces.Providers;
using Microsoft.AspNetCore.Http;

namespace Directorate.Health.TemplateUI.Core.Providers.Providers;

/// <inheritdoc />
/// <param name="httpContextAccessor">Gives access to the principal of the current request.</param>
public class AuthenticatedUserProvider(IHttpContextAccessor httpContextAccessor)
    : IAuthenticatedUserProvider
{
    /// <summary>
    /// The claim type carrying the national id.
    /// </summary>
    public const string NationalIdClaimType = "nationalId";

    /// <summary>
    /// The claim type carrying the display name.
    /// </summary>
    public const string NameClaimType = "name";

    /// <inheritdoc />
    public string? NationalId => FindClaimValue(NationalIdClaimType);

    /// <inheritdoc />
    public string? FullName => FindClaimValue(NameClaimType);

    /// <inheritdoc />
    public IReadOnlyList<string> GetPermissions()
    {
        var user = httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            return [];
        }

        return PermissionClaims.All.Where(permission => user.HasClaim(claim => claim.Type == permission)).ToList();
    }

    /// <summary>
    /// Returns the value of the first claim of the given type, or <see langword="null"/>.
    /// </summary>
    /// <param name="claimType">The claim type to look for.</param>
    /// <returns>The claim value, or <see langword="null"/> when there is no such claim.</returns>
    private string? FindClaimValue(string claimType)
        => httpContextAccessor.HttpContext?.User?.FindFirst(claimType)?.Value;
}
