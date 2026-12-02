using System.Security.Claims;
using System.Text.Encodings.Web;
using Directorate.Health.TemplateUI.Clients.TemplateWebClient;
using Directorate.Health.TemplateUI.Core.Configuration.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Directorate.Health.TemplateUI.Tests.IntegrationTests.Api;

/// <summary>
/// Stands in for Ísland.is and Saga in endpoint tests, so a test can choose per request who the caller is.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><description>No <see cref="AnonymousHeader"/>: signed in as a synthetic user (a Þjóðskrá test
/// person) with the application access claim and every permission.</description></item>
/// <item><description><see cref="AnonymousHeader"/>: no result, which is what an expired session looks
/// like.</description></item>
/// <item><description><see cref="ClaimsHeader"/>: signed in with exactly the listed claim types (comma
/// separated, may be empty), to test a missing claim.</description></item>
/// </list>
/// A challenge is a 302 to an external sign-in page, as the real OpenID Connect challenge is. That is what
/// <c>ApiUnauthorizedMiddleware</c> exists to turn into a 401 on <c>/api</c>. The type lives in the test
/// assembly and never ships.
/// </remarks>
/// <param name="options">Scheme options.</param>
/// <param name="logger">Logger factory for the base handler.</param>
/// <param name="encoder">URL encoder for the base handler.</param>
internal sealed class TestAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    /// <summary>
    /// Name of the test scheme.
    /// </summary>
    public const string SchemeName = "Test";

    /// <summary>
    /// Request header that makes the request unauthenticated.
    /// </summary>
    public const string AnonymousHeader = "X-Test-Anonymous";

    /// <summary>
    /// Request header listing the claim types to issue, replacing the defaults.
    /// </summary>
    public const string ClaimsHeader = "X-Test-Claims";

    /// <summary>
    /// Where a challenge redirects to. Stands in for the identity provider's authorize endpoint.
    /// </summary>
    public const string ChallengeLocation = "https://identity-provider.invalid/connect/authorize";

    /// <summary>
    /// Synthetic national id: a Þjóðskrá test person. Asserted never to appear in a response body.
    /// </summary>
    public const string NationalId = "0101303019";

    /// <summary>
    /// Synthetic display name.
    /// </summary>
    public const string UserName = "Prófun Prófunarson";

    /// <summary>
    /// The claim types issued when <see cref="ClaimsHeader"/> is absent.
    /// </summary>
    public static IReadOnlyList<string> DefaultClaimTypes { get; } =
        [PermissionClaims.ApplicationAccessClaim(Program.ApplicationName), .. PermissionClaims.All];

    /// <inheritdoc />
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (Request.Headers.ContainsKey(AnonymousHeader))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        IEnumerable<string> claimTypes = Request.Headers.TryGetValue(ClaimsHeader, out var listed)
                                             ? listed.ToString().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                                             : DefaultClaimTypes;

        List<Claim> claims = [new("nationalId", NationalId), new("name", UserName)];
        claims.AddRange(claimTypes.Select(type => new Claim(type, bool.TrueString)));

        var identity = new ClaimsIdentity(claims, Scheme.Name, "name", roleType: null);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
    }

    /// <inheritdoc />
    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.Redirect(ChallengeLocation);
        return Task.CompletedTask;
    }
}
