using System.Net;
using Directorate.Health.TemplateUI.Clients.TemplateWebClient.Middleware;
using FluentAssertions;
using Microsoft.Net.Http.Headers;

namespace Directorate.Health.TemplateUI.Tests.IntegrationTests.Api;

/// <summary>
/// An antiforgery token pair as the browser holds it after <c>GET /api/session</c>: the HttpOnly
/// antiforgery cookie, and the request token from the readable <c>XSRF-TOKEN</c> cookie.
/// </summary>
/// <param name="AntiforgeryCookie">Value of the HttpOnly antiforgery cookie.</param>
/// <param name="RequestToken">The request token, URL-decoded, as the React UI puts it in the header.</param>
internal sealed record AntiforgeryTestTokens(string AntiforgeryCookie, string RequestToken)
{
    /// <summary>
    /// Calls <c>GET /api/session</c> and returns the token pair it issues.
    /// </summary>
    /// <param name="client">A client from <see cref="TemplateWebClientFactory.CreateNonRedirectingClient"/>.</param>
    /// <param name="claimsHeader">Optional <see cref="TestAuthenticationHandler.ClaimsHeader"/> value, to be another user.</param>
    /// <returns>The token pair.</returns>
    public static async Task<AntiforgeryTestTokens> FetchAsync(HttpClient client, string? claimsHeader = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/session");
        if (claimsHeader is not null)
        {
            request.Headers.Add(TestAuthenticationHandler.ClaimsHeader, claimsHeader);
        }

        using var response = await client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var cookies = SetCookies(response);
        return new AntiforgeryTestTokens(
                                         cookies.Single(c => c.Name == ApiAntiforgeryMiddleware.CookieName).Value.ToString(),
                                         Uri.UnescapeDataString(cookies.Single(c => c.Name == ApiAntiforgeryMiddleware.RequestTokenCookieName).Value.ToString()));
    }

    /// <summary>
    /// The cookies a response sets.
    /// </summary>
    /// <param name="response">The response.</param>
    /// <returns>The parsed <c>Set-Cookie</c> headers; empty when there are none.</returns>
    public static IList<SetCookieHeaderValue> SetCookies(HttpResponseMessage response)
        => response.Headers.TryGetValues(HeaderNames.SetCookie, out var values)
               ? SetCookieHeaderValue.ParseList(values.ToList())
               : [];

    /// <summary>
    /// Adds the antiforgery cookie and, when <paramref name="withHeader"/> is set, the request token header.
    /// </summary>
    /// <param name="request">The request to send.</param>
    /// <param name="withCookie">Send the HttpOnly antiforgery cookie.</param>
    /// <param name="withHeader">Send the request token in the <c>X-XSRF-TOKEN</c> header.</param>
    public void AddTo(HttpRequestMessage request, bool withCookie = true, bool withHeader = true)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (withCookie)
        {
            request.Headers.Add(HeaderNames.Cookie, $"{ApiAntiforgeryMiddleware.CookieName}={AntiforgeryCookie}");
        }

        if (withHeader)
        {
            request.Headers.Add(ApiAntiforgeryMiddleware.HeaderName, RequestToken);
        }
    }
}
