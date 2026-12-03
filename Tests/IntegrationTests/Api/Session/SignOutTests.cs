using System.Net;
using Directorate.Health.TemplateUI.Clients.TemplateWebClient.Middleware;
using FluentAssertions;
using Xunit;

namespace Directorate.Health.TemplateUI.Tests.IntegrationTests.Api.Session;

/// <summary>
/// <c>POST /api/session/signout</c>: protected by the antiforgery token (a GET sign-out is log-out CSRF),
/// sent either as the header or, as the UI's sign-out form does, as a form field.
/// </summary>
[Collection(TemplateWebClientCollection.Name)]
public class SignOutTests(TemplateWebClientFactory factory)
{
    private const string Route = "/api/session/signout";

    [Fact]
    public async Task PostSignOut_TokenInFormField_RedirectsToSignedOutPageAsync()
    {
        // No authentication cookie, so there is no Ísland.is session to end: straight to /signedout.
        using var client = factory.CreateNonRedirectingClient();
        var tokens = await AntiforgeryTestTokens.FetchAsync(client);
        using var request = new HttpRequestMessage(HttpMethod.Post, Route)
        {
            Content = new FormUrlEncodedContent([new(ApiAntiforgeryMiddleware.FormFieldName, tokens.RequestToken)]),
        };
        tokens.AddTo(request, withHeader: false);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.ToString().Should().Be("/signedout");
        response.Headers.CacheControl!.NoStore.Should().BeTrue();
    }

    [Fact]
    public async Task PostSignOut_TokenInHeader_RedirectsAndDeletesTheCookiesAsync()
    {
        using var client = factory.CreateNonRedirectingClient();
        var tokens = await AntiforgeryTestTokens.FetchAsync(client);
        using var request = new HttpRequestMessage(HttpMethod.Post, Route);
        tokens.AddTo(request);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.ToString().Should().Be("/signedout");
        AntiforgeryTestTokens.SetCookies(response)
                             .Where(c => c.Name == ApiAntiforgeryMiddleware.CookieName)
                             .Should().ContainSingle(c => c.Expires < DateTimeOffset.UtcNow, "sign-out deletes every cookie it was sent");
    }

    [Fact]
    public async Task PostSignOut_WithoutToken_Returns400AndDoesNotSignOutAsync()
    {
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.PostAsync(new Uri(Route, UriKind.Relative), content: null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Headers.Location.Should().BeNull();
        AntiforgeryTestTokens.SetCookies(response).Should().BeEmpty();
    }

    [Fact]
    public async Task GetSignOut_IsNoLongerASignOutAsync()
    {
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync(new Uri(Route, UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound, "only POST signs out; a GET must not");
        response.Headers.Location.Should().BeNull();
    }
}
