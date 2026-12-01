#if DEBUG
using System.Security.Claims;
using System.Text.Encodings.Web;
using Directorate.Health.TemplateUI.Core.Configuration.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Directorate.Health.TemplateUI.Clients.TemplateWebClient.Authentication;

/// <summary>
/// Development-only authentication handler that signs every request in as a fixed, synthetic user.
/// <para>
/// Ísland.is is an interactive electronic-ID flow that cannot be completed without a registered client and a
/// real person, which makes the application hard to run locally or from an automated browser. This handler is
/// the local substitute: it issues a ticket with the claims the application reads (<c>nationalId</c>,
/// <c>name</c>, <c>Authorized.&lt;ApplicationName&gt;</c> and the <c>&lt;Scope&gt;-&lt;Operation&gt;</c>
/// permissions) without any round trip to an identity provider.
/// </para>
/// <para>
/// The identity is synthetic. The default national id is a Þjóðskrá test person; never replace it with a
/// real kennitala or a real person's name.
/// </para>
/// <para>
/// <b>Three gates, all required:</b>
/// <list type="number">
/// <item><description><c>#if DEBUG</c>: the file is compiled out of Release builds, so no configuration can
/// reach it in a deployed image. <c>DevelopmentAuthenticationAbsenceTests</c> checks the Release assembly.</description></item>
/// <item><description>The hosting environment must be <c>Development</c>.</description></item>
/// <item><description><c>DevAuthentication:Enabled</c> must be <see langword="true"/>, from the developer's
/// user secrets or environment. It is in no configuration file.</description></item>
/// </list>
/// </para>
/// </summary>
/// <param name="options">Scheme options supplied by the authentication framework.</param>
/// <param name="logger">Factory used by the base handler to create its logger.</param>
/// <param name="encoder">URL encoder used by the base handler.</param>
/// <param name="configuration">Application configuration, used to read the overridable identity values.</param>
public class DevelopmentAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IConfiguration configuration)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    /// <summary>
    /// Name of the authentication scheme. Passed to <c>AddMultiAuthentication</c> as the default scheme, which
    /// is what activates the bypass.
    /// </summary>
    public const string SchemeName = "DevelopmentBypass";

    /// <summary>
    /// Configuration key of the opt-in that must be <see langword="true"/> for the bypass to run.
    /// </summary>
    public const string EnabledConfigurationKey = "DevAuthentication:Enabled";

    /// <summary>
    /// Configuration key that overrides the synthetic national id.
    /// </summary>
    public const string NationalIdConfigurationKey = "DevAuthentication:NationalId";

    /// <summary>
    /// Configuration key that overrides the synthetic display name.
    /// </summary>
    public const string NameConfigurationKey = "DevAuthentication:Name";

    /// <summary>
    /// Configuration key that overrides the permissions, as a comma-separated list such as
    /// <c>Overview-Read</c>. Set it to <c>none</c> to sign in with the application access claim only, which is
    /// how a 403 is tried out locally.
    /// </summary>
    public const string PermissionsConfigurationKey = "DevAuthentication:Permissions";

    /// <summary>
    /// The synthetic national id used when none is configured: a Þjóðskrá test person.
    /// </summary>
    public const string DefaultNationalId = "0101302989";

    /// <summary>
    /// The synthetic display name used when none is configured. Deliberately not a plausible person's name.
    /// </summary>
    public const string DefaultName = "Þróunarnotandi (Development User)";

    /// <summary>
    /// Issues a ticket for the synthetic development user. No credential is inspected, which is why the three
    /// gates on the type are not optional.
    /// </summary>
    /// <returns>A successful result carrying the claims the application reads.</returns>
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var nationalId = configuration[NationalIdConfigurationKey];
        if (string.IsNullOrWhiteSpace(nationalId))
        {
            nationalId = DefaultNationalId;
        }

        var name = configuration[NameConfigurationKey];
        if (string.IsNullOrWhiteSpace(name))
        {
            name = DefaultName;
        }

        List<Claim> claims =
        [
            new("nationalId", nationalId),
            new("name", name),
            new(PermissionClaims.ApplicationAccessClaim(Program.ApplicationName), bool.TrueString),
        ];
        claims.AddRange(ReadPermissions().Select(permission => new Claim(permission, bool.TrueString)));

        var identity = new ClaimsIdentity(claims, Scheme.Name, "name", roleType: null);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    /// <summary>
    /// The permissions to issue: every permission the application defines, unless configured otherwise.
    /// </summary>
    /// <returns>The permission claim types.</returns>
    private IEnumerable<string> ReadPermissions()
    {
        var configured = configuration[PermissionsConfigurationKey];
        if (string.IsNullOrWhiteSpace(configured))
        {
            return PermissionClaims.All;
        }

        return configured.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                         .Where(permission => !string.Equals(permission, "none", StringComparison.OrdinalIgnoreCase));
    }
}
#endif
