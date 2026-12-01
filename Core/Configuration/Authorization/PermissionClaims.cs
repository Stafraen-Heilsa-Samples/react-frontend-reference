namespace Directorate.Health.TemplateUI.Core.Configuration.Authorization;

/// <summary>
/// The claims this application authorizes against (Þróunarhandbók 6. útg., kafli 12.3).
/// </summary>
/// <remarks>
/// <para>
/// Permissions are claims-based and named <c>&lt;Scope&gt;-&lt;Operation&gt;</c>, where the operation is
/// <c>Read</c> or <c>Write</c> (kafli 12.3.3). They are never role names. Each permission is also the name
/// of the authorization policy that requires it, so an endpoint names exactly one constant from this class.
/// </para>
/// <para>
/// The claims are issued by the buyer's authorization service during the token exchange that follows
/// sign-in, and are managed there without code changes (kafli 12.3.2). A claim is matched on its type; its
/// value is not inspected.
/// </para>
/// </remarks>
public static class PermissionClaims
{
    /// <summary>
    /// Read the service overview shown on the Home page (<c>GET /api/overview</c>).
    /// </summary>
    public const string OverviewRead = "Overview-Read";

    /// <summary>
    /// Prefix of the claim that grants access to the application at all. The full claim type is
    /// <c>Authorized.&lt;ApplicationName&gt;</c>, see <see cref="ApplicationAccessClaim"/>.
    /// </summary>
    private const string ApplicationAccessClaimPrefix = "Authorized.";

    /// <summary>
    /// Every permission this application defines. A policy is registered for each one, and the session
    /// endpoint reports which of them the signed-in user holds.
    /// </summary>
    public static IReadOnlyList<string> All { get; } = [OverviewRead];

    /// <summary>
    /// The claim type that grants access to the application named <paramref name="applicationName"/>.
    /// Every request except the anonymous system pages must carry it.
    /// </summary>
    /// <param name="applicationName">The application name registered with the authorization service.</param>
    /// <returns>The claim type, <c>Authorized.&lt;ApplicationName&gt;</c>.</returns>
    public static string ApplicationAccessClaim(string applicationName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationName);
        return ApplicationAccessClaimPrefix + applicationName;
    }
}
