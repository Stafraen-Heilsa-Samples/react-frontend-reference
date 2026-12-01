using System.Diagnostics.CodeAnalysis;
using Microsoft.Net.Http.Headers;

namespace Directorate.Health.TemplateUI.Clients.TemplateWebClient.Hosting;

/// <summary>
/// Serves the built React UI from <c>wwwroot</c> of this service (Þróunarhandbók 6. útg., kafli 8.2.2.14).
/// No Node.js runs in production; the files are produced by <c>npm run build</c> during the .NET build.
/// </summary>
/// <remarks>
/// Excluded from coverage: thin wiring of ASP.NET static-file middleware with no branching logic.
/// It is checked by running the service and requesting <c>/</c> (see README).
/// </remarks>
[ExcludeFromCodeCoverage]
public static class ReactUiHostingExtensions
{
    /// <summary>
    /// The entry page that Vite writes to wwwroot.
    /// </summary>
    public const string IndexFile = "index.html";

    /// <summary>
    /// Vite writes content-hashed bundles to this folder, so they can be cached for a long time.
    /// </summary>
    private const string HashedAssetsPath = "/assets/";

    /// <summary>
    /// Serves files from wwwroot. Hashed bundles are cached for a year; everything else is revalidated.
    /// </summary>
    /// <param name="app">The application pipeline.</param>
    /// <returns>The same pipeline, for chaining.</returns>
    public static IApplicationBuilder UseReactUiStaticFiles(this IApplicationBuilder app)
    {
        return app.UseStaticFiles(new StaticFileOptions
        {
            OnPrepareResponse = context =>
            {
                context.Context.Response.Headers[HeaderNames.CacheControl] =
                    context.Context.Request.Path.StartsWithSegments(HashedAssetsPath.TrimEnd('/'), StringComparison.OrdinalIgnoreCase)
                        ? "public, max-age=31536000, immutable"
                        : "no-cache";
            },
        });
    }

    /// <summary>
    /// Returns index.html for every path the server does not know, so client-side routes work on reload
    /// (client-side routing is allowed for a hosted React UI with an ADR, kafli 8.2.2.4).
    /// Unknown <c>/api</c> and <c>/system</c> paths return 404 instead of the HTML page.
    /// </summary>
    /// <param name="app">The endpoint route builder.</param>
    /// <returns>The same route builder, for chaining.</returns>
    public static IEndpointRouteBuilder MapReactUiFallback(this IEndpointRouteBuilder app)
    {
        app.MapFallback("api/{**path}", () => Results.NotFound());
        app.MapFallback("system/{**path}", () => Results.NotFound());
        app.MapFallbackToFile(
                              IndexFile,
                              new StaticFileOptions
                              {
                                  OnPrepareResponse = context =>
                                  {
                                      context.Context.Response.Headers[HeaderNames.CacheControl] = "no-cache";
                                  },
                              });
        return app;
    }
}
