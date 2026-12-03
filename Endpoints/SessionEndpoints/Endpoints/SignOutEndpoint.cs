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
/// A <c>POST</c>, protected by the antiforgery token like every unsafe <c>/api</c> request
/// (<c>ApiAntiforgeryMiddleware</c> in the client). A <c>GET</c> sign-out would let any other site sign the
/// user out with an image or a link (log-out CSRF). The UI submits a form with the token in the
/// <c>__RequestVerificationToken</c> field: a full navigation, not <c>fetch</c>, because an OpenID Connect
/// end-session flow is a chain of redirects that an XHR cannot follow. The 302 answer to a form post is
/// followed with a <c>GET</c>, so the identity provider's end-session page and <c>/signedout</c> work as
/// before. <c>Cache-Control: no-store</c> keeps proxies from storing the answer.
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
        Post(Route);

        Description(d => d.Produces(StatusCodes.Status302Found)
                          .Produces(StatusCodes.Status400BadRequest)
                          .Produces(StatusCodes.Status401Unauthorized));
        Summary(s =>
                {
                    s.Summary = "Sign out";
                    s.Description = "Ends the cookie session and the Ísland.is session, and redirects the browser. Submit a form to it with the antiforgery token in the __RequestVerificationToken field; do not call it with fetch.";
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
