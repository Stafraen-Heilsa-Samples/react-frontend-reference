using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using Digital.Health.Library.DependencyInjection;
using Directorate.Health.Library.AspMiddleware;
using Directorate.Health.Library.FastEndpoints.Swagger;
using Directorate.Health.Library.HealthChecks;
using Directorate.Health.Library.Prometheus;
using Directorate.Health.Library.Serilog;
using Directorate.Health.TemplateUI.Clients.TemplateWebClient.Hosting;
using Directorate.Health.TemplateUI.Core.Contracts.Overview;
using FastEndpoints;
using FastEndpoints.Swagger;
using Serilog;
using SerilogTracing;

namespace Directorate.Health.TemplateUI.Clients.TemplateWebClient;

/// <summary>
/// Entry point. One ASP.NET service provides the API (FastEndpoints under <c>/api</c>) and hosts the
/// React UI as static files from <c>wwwroot</c> (Þróunarhandbók 6. útg., kafli 8.2.2.14).
/// </summary>
/// <remarks>
/// Excluded from coverage: composition root that only wires libraries together. It is exercised by
/// running the service (see README, "Build, run and test").
/// </remarks>
[ExcludeFromCodeCoverage]
#pragma warning disable S1118
internal class Program
#pragma warning restore S1118
{
    /// <summary>
    /// The name of the application, used in logs.
    /// </summary>
    private const string ApplicationName = "TemplateUiWeb";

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
                   .AddJsonFile("appsettings.override.json", optional: true, reloadOnChange: false) // Override file comes from the deployment system (Vault) for PreProd and Prod
                   .AddEnvironmentVariables();

            // Disable the built in logging that happens in ASP.NET at startup, it writes unstructured text to the console
            builder.Services.Configure<ConsoleLifetimeOptions>(o => { o.SuppressStatusMessages = true; });

            builder.Configuration.AddUserSecrets<Program>();

            builder.Services.AddTracingMiddleware();
            builder.Services.ConfigureHttpJsonOptions();
            builder.AddLoggingConfiguration();

            // Register all dependencies through the IServiceRegistry classes in each project
            builder.Services.AddServiceRegistries(builder.Configuration);

            // Standard ProblemDetails responses for unhandled exceptions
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

            app.UseTracingMiddleware();
            app.UseExceptionHandler();

            // The built React UI: hashed bundles from wwwroot/assets are cached, index.html is not
            app.UseReactUiStaticFiles();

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

            // Liveness and readiness probes (/system/alive, /system/ready) and metrics (/system/metrics)
            app.UseHealthMonitoring();
            app.UsePrometheusMetrics();

            // Client-side routes fall back to index.html; unknown /api and /system paths stay 404
            app.MapReactUiFallback();

            await app.RunAsync();
            Log.Information("Shutdown complete");
            return 0;
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Unhandled exception occurred and the service must be terminated.");
            return 1;
        }
        finally
        {
            await Log.CloseAndFlushAsync();
        }
    }
}
