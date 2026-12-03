using System.Net;
using System.Net.Http.Json;
using Directorate.Health.TemplateUI.Clients.TemplateWebClient;
using Directorate.Health.TemplateUI.Clients.TemplateWebClient.Middleware;
using Directorate.Health.TemplateUI.Core.Configuration.Authorization;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using Xunit;

namespace Directorate.Health.TemplateUI.Tests.IntegrationTests.Api;

/// <summary>
/// CSRF protection through the real pipeline (<c>ApiAntiforgeryMiddleware</c>): <c>GET /api/session</c>
/// issues the token pair, every unsafe <c>/api</c> request without a valid token is a 400 before any endpoint
/// runs, and safe methods are never checked.
/// </summary>
[Collection(TemplateWebClientCollection.Name)]
public class AntiforgeryTests(TemplateWebClientFactory factory)
{
    /// <summary>
    /// Unsafe requests: the sign-out endpoint, and a path with no endpoint at all, which shows that the check
    /// does not depend on the endpoint opting in.
    /// </summary>
    public static TheoryData<string, string> UnsafeRequests => new()
    {
        { "POST", "/api/session/signout" },
        { "POST", "/api/does-not-exist" },
        { "PUT", "/api/does-not-exist" },
        { "PATCH", "/api/does-not-exist" },
        { "DELETE", "/api/does-not-exist" },
    };

    [Fact]
    public async Task GetSession_Authenticated_IssuesReadableRequestTokenAndHttpOnlyAntiforgeryCookieAsync()
    {
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync(new Uri("/api/session", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var cookies = AntiforgeryTestTokens.SetCookies(response);

        var requestToken = cookies.Single(c => c.Name == ApiAntiforgeryMiddleware.RequestTokenCookieName);
        requestToken.Value.ToString().Should().NotBeEmpty();
        requestToken.HttpOnly.Should().BeFalse("the React UI reads it and copies it into the header");
        requestToken.Secure.Should().BeTrue();
        requestToken.SameSite.Should().Be(SameSiteMode.Strict);
        requestToken.Path.ToString().Should().Be("/");

        var antiforgeryCookie = cookies.Single(c => c.Name == ApiAntiforgeryMiddleware.CookieName);
        antiforgeryCookie.HttpOnly.Should().BeTrue();
        antiforgeryCookie.Secure.Should().BeTrue();
        antiforgeryCookie.SameSite.Should().Be(SameSiteMode.Strict);
    }

    [Fact]
    public async Task GetOverview_Authenticated_IssuesNoTokenAsync()
    {
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync(new Uri("/api/overview", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        AntiforgeryTestTokens.SetCookies(response).Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(UnsafeRequests))]
    public async Task UnsafeRequest_WithoutToken_Returns400ProblemDetailsAsync(string method, string route)
    {
        using var client = factory.CreateNonRedirectingClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), route);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem!.Title.Should().Be(ApiAntiforgeryMiddleware.ValidationFailedTitle);
        AntiforgeryTestTokens.SetCookies(response).Should().BeEmpty("the endpoint must not have run");
    }

    [Theory]
    [MemberData(nameof(UnsafeRequests))]
    public async Task UnsafeRequest_Unauthenticated_Returns401NotAntiforgery400Async(string method, string route)
    {
        using var client = factory.CreateNonRedirectingClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), route);
        request.Headers.Add(TestAuthenticationHandler.AnonymousHeader, "1");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Post_CookieWithoutHeader_Returns400Async()
    {
        using var client = factory.CreateNonRedirectingClient();
        var tokens = await AntiforgeryTestTokens.FetchAsync(client);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/does-not-exist");
        tokens.AddTo(request, withHeader: false);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Post_HeaderWithoutCookie_Returns400Async()
    {
        using var client = factory.CreateNonRedirectingClient();
        var tokens = await AntiforgeryTestTokens.FetchAsync(client);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/does-not-exist");
        tokens.AddTo(request, withCookie: false);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Post_TokenIssuedToAnotherUser_Returns400Async()
    {
        using var client = factory.CreateNonRedirectingClient();
        var otherUsersTokens = await AntiforgeryTestTokens.FetchAsync(client, PermissionClaims.ApplicationAccessClaim(Program.ApplicationName));
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/does-not-exist");
        otherUsersTokens.AddTo(request);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task UnsafeRequest_WithValidToken_PassesTheCheckAsync(string method)
    {
        // No endpoint answers here, so passing the check shows as the API's 404 instead of the 400.
        using var client = factory.CreateNonRedirectingClient();
        var tokens = await AntiforgeryTestTokens.FetchAsync(client);
        using var request = new HttpRequestMessage(new HttpMethod(method), "/api/does-not-exist");
        tokens.AddTo(request);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("/api/overview")]
    [InlineData("/api/session")]
    public async Task Get_WithoutToken_IsNotCheckedAsync(string route)
    {
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync(new Uri(route, UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
