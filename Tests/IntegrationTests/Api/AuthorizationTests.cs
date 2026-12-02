using System.Net;
using System.Net.Http.Json;
using Directorate.Health.TemplateUI.Clients.TemplateWebClient;
using Directorate.Health.TemplateUI.Core.Configuration.Authorization;
using Directorate.Health.TemplateUI.Core.Contracts.Session;
using FluentAssertions;
using Xunit;

namespace Directorate.Health.TemplateUI.Tests.IntegrationTests.Api;

/// <summary>
/// Authentication and authorization through the real pipeline (Þróunarhandbók 6. útg., kafli 12.2–12.4):
/// unauthenticated API calls get 401, a missing claim gets 403, the React shell is behind sign-in, and the
/// system pages and probes are anonymous.
/// </summary>
[Collection(TemplateWebClientCollection.Name)]
public class AuthorizationTests(TemplateWebClientFactory factory)
{
    private static readonly string ApplicationAccess = PermissionClaims.ApplicationAccessClaim(Program.ApplicationName);

    public static TheoryData<string> ApiRoutes => new("/api/overview", "/api/session");

    [Theory]
    [MemberData(nameof(ApiRoutes))]
    public async Task Get_Unauthenticated_Returns401WithEmptyBodyAndNoRedirectAsync(string route)
    {
        using var client = factory.CreateNonRedirectingClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, route);
        request.Headers.Add(TestAuthenticationHandler.AnonymousHeader, "1");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Headers.Location.Should().BeNull("fetch cannot follow a redirect to the identity provider");
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task GetOverview_WithoutOverviewReadClaim_Returns403Async()
    {
        using var client = factory.CreateNonRedirectingClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/overview");
        request.Headers.Add(TestAuthenticationHandler.ClaimsHeader, ApplicationAccess);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        response.Headers.Location.Should().BeNull("a forbidden API call must not be redirected to /accessdenied");
    }

    [Fact]
    public async Task GetOverview_WithoutApplicationAccessClaim_Returns403Async()
    {
        using var client = factory.CreateNonRedirectingClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/overview");
        request.Headers.Add(TestAuthenticationHandler.ClaimsHeader, PermissionClaims.OverviewRead);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetOverview_WithOverviewReadClaim_Returns200Async()
    {
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync(new Uri("/api/overview", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetSession_Authenticated_ReturnsNameAndPermissionsButNotTheNationalIdAsync()
    {
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync(new Uri("/api/session", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().NotContain(TestAuthenticationHandler.NationalId);

        var session = await response.Content.ReadFromJsonAsync<SessionResponse>();
        session!.Name.Should().Be(TestAuthenticationHandler.UserName);
        session.Permissions.Should().Equal(PermissionClaims.OverviewRead);
    }

    [Fact]
    public async Task GetSession_WithoutPermissions_ReturnsEmptyPermissionListAsync()
    {
        using var client = factory.CreateNonRedirectingClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/session");
        request.Headers.Add(TestAuthenticationHandler.ClaimsHeader, ApplicationAccess);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<SessionResponse>())!.Permissions.Should().BeEmpty();
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/some/client-side/route")]
    public async Task GetUiRoute_Unauthenticated_RedirectsToSignInAsync(string route)
    {
        using var client = factory.CreateNonRedirectingClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, route);
        request.Headers.Add(TestAuthenticationHandler.AnonymousHeader, "1");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.ToString().Should().Be(TestAuthenticationHandler.ChallengeLocation);
    }

    [Theory]
    [InlineData("/accessdenied")]
    [InlineData("/signedout")]
    public async Task GetSystemPage_Unauthenticated_Returns200HtmlAsync(string route)
    {
        using var client = factory.CreateNonRedirectingClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, route);
        request.Headers.Add(TestAuthenticationHandler.AnonymousHeader, "1");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("text/html");
    }

    [Fact]
    public async Task GetLivenessProbe_Unauthenticated_Returns200Async()
    {
        using var client = factory.CreateNonRedirectingClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/system/alive");
        request.Headers.Add(TestAuthenticationHandler.AnonymousHeader, "1");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetUnknownApiPath_Authenticated_Returns404NotTheShellAsync()
    {
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync(new Uri("/api/does-not-exist", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SignOut_DevelopmentStyleSession_RedirectsToSignedOutPageAsync()
    {
        // No authentication cookie, so there is no Ísland.is session to end: straight to /signedout.
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync(new Uri("/api/session/signout", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.ToString().Should().Be("/signedout");
        response.Headers.CacheControl!.NoStore.Should().BeTrue();
    }
}
