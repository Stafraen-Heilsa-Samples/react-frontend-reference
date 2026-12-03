using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using Digital.Health.Library.DependencyInjection;
using Directorate.Health.Library.AspMiddleware;
using Directorate.Health.Library.CoreAuthentication;
using Directorate.Health.Library.FastEndpoints.Swagger;
using Directorate.Health.Library.HealthChecks;
using Directorate.Health.Library.IslandIsAuthentication;
using Directorate.Health.Library.Prometheus;
using Directorate.Health.Library.SagaAuthentication;
using Directorate.Health.Library.Serilog;
using Directorate.Health.TemplateUI.Clients.TemplateWebClient.Authentication;
using Directorate.Health.TemplateUI.Clients.TemplateWebClient.Authorization;
using Directorate.Health.TemplateUI.Clients.TemplateWebClient.Hosting;
using Directorate.Health.TemplateUI.Clients.TemplateWebClient.Middleware;
using Directorate.Health.TemplateUI.Core.Contracts.Overview;
using FastEndpoints;
using FastEndpoints.Swagger;
#if DEBUG
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
#endif
using Serilog;
using SerilogTracing;

namespace Directorate.Health.TemplateUI.Clients.TemplateWebClient;

/// <summary>
/// Entry point. One ASP.NET service provides the API (FastEndpoints under <c>/api</c>), signs users in
/// (Ísland.is or Saga, then a cookie session) and hosts the React UI as static files from <c>wwwroot</c>
/// (Þróunarhandbók 6. útg., kafli 8.2.2.14 and 12.2–12.4).
/// </summary>
/// <remarks>
/// Excluded from coverage: composition root that only wires libraries together. The resulting pipeline is
/// exercised end to end by <c>Tests/UnitTests/Clients/TemplateWebClient/AuthenticationPipelineTests</c>.
/// </remarks>
[ExcludeFromCodeCoverage]
#pragma warning disable S1118
public class Program
#pragma warning restore S1118
{
    /// <summary>
    /// The name of the application. Used in logs, in the application access claim
    /// (<c>Authorized.TemplateUiWeb</c>) and in the token exchange with the authorization service.
    /// </summary>
    public static readonly string ApplicationName = "TemplateUiWeb";

    /// <summary>
    /// Main entry point into the application.
    /// </summary>
    /// <param name="args"></param>
    /// <returns>The return code to the console</returns>
    public static async Task<int> Main(string[] args)
    {
        // Start with the logger creation, and create a mutable logger instance
        Log.Logger = new LoggerConfiguration()
                     .WriteTo.Console()
                     .Enrich.WithProperty("Application", ApplicationName)
                     .Enrich.WithSpanTimingMilliseconds() // Adds elapsed information to request logging
                     .CreateBootstrapLogger();

        // Enable request logging for ASP.NET
        using var loggingListener = LoggingExtensions.StartSerilogRequestLogging();

        Log.Information("Starting up");
        try
        {
            var builder = WebApplication.CreateBuilder(args);
            builder.Configuration
                   .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
                   .AddJsonFile("appsettings.override.json", optional: true, reloadOnChange: false) // Delivered by the deployment for pre-production and raunumhverfi; holds the secrets
                   .AddEnvironmentVariables();

            // Disable the built in logging that happens in ASP.NET at startup, it writes unstructured text to the console
            builder.Services.Configure<ConsoleLifetimeOptions>(o => { o.SuppressStatusMessages = true; });

            // Local secrets (client secret, the development authentication opt-in) live in user secrets, never in files
            builder.Configuration.AddUserSecrets<Program>();

            builder.Services.AddTracingMiddleware();
            builder.Services.ConfigureHttpJsonOptions();
            builder.AddLoggingConfiguration();

            // Register all dependencies through the IServiceRegistry classes in each project
            builder.Services.AddServiceRegistries(builder.Configuration);

            builder.Services.AddMemoryCache();
            builder.Services.AddHttpClient();
            builder.Services.AddHttpContextAccessor();

            AddAuthentication(builder);

            // Default and fallback policy: signed in with the application access claim. One policy per
            // <Scope>-<Operation> permission (kafli 12.3). See Authorization/AuthorizationPolicies.cs.
            builder.Services.AddApplicationAuthorization(ApplicationName);

            builder.Services.Configure<CookiePolicyOptions>(options => { options.Secure = CookieSecurePolicy.Always; });

            // CSRF protection for the cookie session: every unsafe /api request needs the antiforgery token,
            // which GET /api/session hands to the UI. See Middleware/ApiAntiforgeryMiddleware.cs.
            ApiAntiforgeryMiddleware.AddApiAntiforgery(builder.Services);

            // /accessdenied, /signedout and /Error. Served before or instead of the React UI, so they must not
            // depend on the bundle. They are the only Razor pages.
            builder.Services.AddRazorPages();

            // Standard ProblemDetails responses for unhandled exceptions on /api
            builder.Services.AddProblemDetails();

            // Discover the REPR endpoints and generate the OpenAPI document the React types are built from (kafli 8.2.2.10)
            builder.Services.AddFastEndpoints(o => { o.Assemblies = AssemblyExtensions.LoadedAssemblies.Value; })
                   .ConfigureSwagger(
                                     s =>
                                     {
                                         s.Title = "Directorate of Health | TEMPLATE UI Web";
                                         s.Version = "v1";
                                     },
                                     contractAssemblies: [typeof(OverviewResponse).Assembly]);

            // Connect metric services and checks
            builder.Services.AddPrometheusMetrics()
                   .AddHealthMonitoring();

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Error");
                app.UseHsts();
            }

            // The API answers with ProblemDetails in every environment, never with an HTML error page
            app.UseWhen(
                        context => context.Request.Path.StartsWithSegments(ApiUnauthorizedMiddleware.ApiPathPrefix, StringComparison.OrdinalIgnoreCase),
                        branch => branch.UseExceptionHandler());

            // The hashed bundles under /assets, ahead of routing and authentication. index.html is not served
            // here: it is the fallback route below, behind sign-in.
            app.UseReactUiAssets();

            app.UseRouting();

            // The Ísland.is library keeps the id token in the session for sign-out
            app.UseSession();

            // Add all trace identifiers to the request, this must come after UseSession()
            app.UseTracingMiddleware();

            // Liveness and readiness probes (/system/alive, /system/ready) and metrics (/system/metrics),
            // ahead of authentication so Kubernetes and Prometheus need no credentials
            app.UseHealthMonitoring();
            app.UsePrometheusMetrics();

            app.UseAuthentication();

            // An expired session on /api becomes a bare 401 the React UI can act on, instead of a 302 to the
            // identity provider that fetch cannot follow. Between authentication and authorization on purpose.
            app.UseMiddleware<ApiUnauthorizedMiddleware>();

            app.UseAuthorization();

            // Antiforgery, default on: POST/PUT/PATCH/DELETE under /api without a valid token is a 400 and never
            // reaches the endpoint. After authorization, so 401 and 403 come first.
            app.UseMiddleware<ApiAntiforgeryMiddleware>();

            app.UseFastEndpoints(c =>
                                 {
                                     c.Serializer.Options.Converters.Add(new JsonStringEnumConverter());
                                     c.Serializer.Options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                                     c.Serializer.Options.PropertyNameCaseInsensitive = true;
                                     c.Serializer.Options.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;

                                     c.Endpoints.ShortNames = true;
                                     c.Endpoints.RoutePrefix = "api";

                                     c.Errors.UseProblemDetails();
                                 })
               .UseSwaggerGen();

            app.MapRazorPages();

            // Client-side routes fall back to index.html (behind sign-in); unknown /api and /system paths stay 404
            app.MapReactUiFallback();

            app.UseCookiePolicy();

            app.UseHttpsRedirection();

            await app.RunAsync();
            Log.Information("Shutdown complete");
            return 0;
        }
        catch (Exception ex) when (ex is not HostAbortedException)
        {
            Log.Fatal(ex, "Unhandled exception occurred and the service must be terminated.");
            return 1;
        }
        finally
        {
            await Log.CloseAndFlushAsync();
        }
    }

    /// <summary>
    /// Registers the authentication schemes: a policy scheme that picks the handler per request (cookie,
    /// Saga or Ísland.is OpenID Connect), Ísland.is with token exchange, Saga with token exchange, and the
    /// cookie session that both sign-ins end in (kafli 12.2 and 12.4, Viðaukar 12.6).
    /// </summary>
    /// <param name="builder">The web application builder.</param>
    private static void AddAuthentication(WebApplicationBuilder builder)
    {
#if DEBUG
        // The scheme the policy selector falls back to when neither a cookie nor an Authorization header
        // identifies the caller. Null keeps the library default, which is Ísland.is (OpenID Connect).
        string? defaultAuthenticationScheme = null;

        // Development-only bypass: compiled out of Release builds, and also needs the Development
        // environment and the DevAuthentication:Enabled opt-in. See Authentication/DevelopmentAuthenticationHandler.cs.
        if (builder.ShouldUseDevelopmentAuthentication())
        {
            builder.Services.AddAuthentication().AddDevelopmentAuthentication();
            defaultAuthenticationScheme = DevelopmentAuthenticationHandler.SchemeName;

            Log.Warning("Development authentication bypass is ACTIVE. All requests are signed in as a synthetic user without Ísland.is.");
        }
#endif

        builder.Services

               // The Release build calls this with no arguments, so the library's own default scheme applies
#if DEBUG
               .AddMultiAuthentication(defaultAuthenticationScheme ?? OpenIdConnectDefaults.AuthenticationScheme)
#else
               .AddMultiAuthentication()
#endif

               // Ísland.is (OpenID Connect); the Ísland.is token is exchanged for a token from the buyer's
               // authorization service, which carries the application access claim and the permissions
               .AddIslandIsAuthenticationWithTokenExchange(builder.Configuration, ApplicationName)

               // Saga tokens, exchanged the same way, for users who open the application from Saga
               .AddSagaTokenAuthentication(builder.Configuration, ApplicationName, builder.Configuration.GetValue("AuthorizationService:SagaTokenExchangeName", string.Empty))

               // The HttpOnly session cookie that both sign-ins end in (Session:Cookie.* settings). A forbidden
               // /api request gets a 403 the React UI can show, not a redirect to /accessdenied.
               .AddCookieAuthentication(builder.Configuration, ApiCookieAuthenticationEvents.AnswerApiRequestsWithStatusCodes);
    }
}
