using FastEndpoints;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace Directorate.Health.TemplateUI.Endpoints.SessionEndpoints.Endpoints;

/// <summary>
/// Signs the user out of the cookie session and of Ísland.is, then lets the identity provider redirect the
/// browser to <c>/signedout</c>.
/// </summary>
/// <remarks>
/// <para>
/// A <c>GET</c> on purpose: an OpenID Connect end-session flow is a chain of redirects that an XHR cannot
/// follow, so the UI navigates the browser here (a link, on an explicit user action). Anything that makes the
/// browser request this URL signs the user out; the impact is an interruption, not data loss or disclosure.
/// <c>Cache-Control: no-store</c> keeps proxies from replaying it.
/// </para>
/// <para>
/// The Ísland.is sign-out only runs for a session held in the authentication cookie, which is what every real
/// sign-in produces. A request authenticated some other way (the local development handler) is sent straight
/// to <c>/signedout</c>.
/// </para>
/// </remarks>
public class SignOutEndpoint : EndpointWithoutRequest
{
    /// <summary>
    /// Route of the endpoint, relative to the <c>/api</c> prefix.
    /// </summary>
    public const string Route = "/session/signout";

    /// <summary>
    /// Where the browser goes when the identity provider does not redirect it.
    /// </summary>
    public const string SignedOutPath = "/signedout";

    /// <inheritdoc />
    public override void Configure()
    {
        Get(Route);

        Description(d => d.Produces(StatusCodes.Status302Found)
                          .Produces(StatusCodes.Status401Unauthorized));
        Summary(s =>
                {
                    s.Summary = "Sign out";
                    s.Description = "Ends the cookie session and the Ísland.is session, and redirects the browser. Navigate to it; do not call it with fetch.";
                });
    }

    /// <inheritdoc />
    public override async Task HandleAsync(CancellationToken ct)
    {
        // Set before anything else touches the response: the OpenID Connect sign-out sets a redirect.
        HttpContext.Response.Headers[HeaderNames.CacheControl] = "no-store";

        var cookieSession = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        if (cookieSession.Succeeded)
        {
            await HttpContext.SignOutAsync(OpenIdConnectDefaults.AuthenticationScheme);
        }

        foreach (var cookie in HttpContext.Request.Cookies.Keys)
        {
            HttpContext.Response.Cookies.Delete(cookie);
        }

        HttpContext.Session.Clear();

        // The OpenID Connect handler has set the end-session redirect; keep it. Otherwise go to /signedout.
        var location = HttpContext.Response.Headers.Location.ToString();
        await Send.RedirectAsync(string.IsNullOrEmpty(location) ? SignedOutPath : location, isPermanent: false, allowRemoteRedirects: true);
    }
}
