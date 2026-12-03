using Directorate.Health.TemplateUI.Clients.TemplateWebClient;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Directorate.Health.TemplateUI.Tests.IntegrationTests.Api;

/// <summary>
/// Runs the real <c>Program.cs</c> pipeline in process, with one change: requests are authenticated and
/// challenged by <see cref="TestAuthenticationHandler"/> instead of Ísland.is.
/// </summary>
/// <remarks>
/// Everything else is the production wiring: the fallback and default policies, the permission policies,
/// <c>ApiUnauthorizedMiddleware</c>, the cookie scheme's forbid handling, FastEndpoints, the Razor system pages
/// and the React fallback route. The environment is <c>Testing</c>, so the development authentication handler
/// is never active here.
/// </remarks>
public sealed class TemplateWebClientFactory : WebApplicationFactory<Program>
{
    /// <summary>
    /// Creates a client that does not follow redirects, so a test can see a 302. It talks HTTPS, as the
    /// browser does (the antiforgery cookie is Secure-only), and keeps no cookies: a test sends the cookies it
    /// means to send.
    /// </summary>
    /// <returns>An HTTP client for the in-process server.</returns>
    public HttpClient CreateNonRedirectingClient()
        => CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false,
            BaseAddress = new Uri("https://localhost"),
        });

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(services =>
        {
            services.AddAuthentication()
                    .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(TestAuthenticationHandler.SchemeName, configureOptions: null);

            // Authenticate and challenge with the test scheme. Forbid is left to the application's own
            // schemes, so the 403 the tests see is the one production produces.
            services.PostConfigure<AuthenticationOptions>(options =>
            {
                options.DefaultAuthenticateScheme = TestAuthenticationHandler.SchemeName;
                options.DefaultChallengeScheme = TestAuthenticationHandler.SchemeName;
            });
        });
    }
}

/// <summary>
/// One in-process server for every test class that uses it.
/// </summary>
[CollectionDefinition(Name)]
public sealed class TemplateWebClientCollection : ICollectionFixture<TemplateWebClientFactory>
{
    /// <summary>
    /// Name of the collection.
    /// </summary>
    public const string Name = "TemplateWebClient";
}
