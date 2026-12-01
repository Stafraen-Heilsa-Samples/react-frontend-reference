namespace Directorate.Health.TemplateUI.Core.Providers.Interfaces.Providers;

/// <summary>
/// Reads identity information about the signed-in user from the claims of the current request.
/// The identity is established by Ísland.is or Saga sign-in and the token exchange that follows it.
/// </summary>
public interface IAuthenticatedUserProvider
{
    /// <summary>
    /// Gets the user's national id (kennitala) from the <c>nationalId</c> claim.
    /// </summary>
    /// <remarks>
    /// Personal data. Use it for calls that need it and for audit logging only; never return it to the browser
    /// unless a screen has to show it (Þróunarhandbók 6. útg., kafli 16).
    /// </remarks>
    string? NationalId { get; }

    /// <summary>
    /// Gets the user's display name from the <c>name</c> claim.
    /// </summary>
    string? FullName { get; }

    /// <summary>
    /// Returns the permissions from <c>PermissionClaims.All</c> that the user holds, in the order they are defined.
    /// </summary>
    /// <returns>The permission claim types the user holds; empty when not signed in.</returns>
    IReadOnlyList<string> GetPermissions();
}
