using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.FileProviders;
using Microsoft.Net.Http.Headers;

namespace Directorate.Health.TemplateUI.Clients.TemplateWebClient.Hosting;

/// <summary>
/// Serves the built React UI from <c>wwwroot</c> of this service (Þróunarhandbók 6. útg., kafli 8.2.2.14).
/// No Node.js runs in production; the files are produced by <c>npm run build</c> during the .NET build.
/// </summary>
/// <remarks>
/// Excluded from coverage: thin wiring of ASP.NET static-file middleware. The behaviour (the shell is behind
/// sign-in, unknown <c>/api</c> paths are 404) is covered by <c>AuthenticationPipelineTests</c>.
/// </remarks>
[ExcludeFromCodeCoverage]
public static class ReactUiHostingExtensions
{
    /// <summary>
    /// The entry page that Vite writes to wwwroot.
    /// </summary>
    public const string IndexFile = "index.html";

    /// <summary>
    /// The request path, and the wwwroot sub-folder, holding Vite's content-hashed bundles.
    /// </summary>
    public const string HashedAssetsPath = "/assets";

    /// <summary>
    /// Serves the content-hashed bundles under <c>/assets</c> with a one-year immutable cache.
    /// </summary>
    /// <remarks>
    /// Only <c>/assets</c>, from its own file provider, and ahead of authentication: the bundles hold no data
    /// and no secrets, and the sign-in redirect must not be needed to load them. <c>index.html</c> is
    /// deliberately not served here. It is served by <see cref="MapReactUiFallback"/>, which is behind the
    /// fallback authorization policy, so the shell only ever reaches a signed-in, authorized user and the UI
    /// never renders a "signed out" first paint.
    /// </remarks>
    /// <param name="app">The application.</param>
    /// <returns>The same application, for chaining.</returns>
    public static WebApplication UseReactUiAssets(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var assetsFolder = Path.Combine(app.Environment.WebRootPath ?? string.Empty, HashedAssetsPath.TrimStart('/'));

        // Absent until the UI has been built. Nothing is created here: the container file system may be read-only.
        if (!Directory.Exists(assetsFolder))
        {
            return app;
        }

        app.UseStaticFiles(new StaticFileOptions
        {
            RequestPath = HashedAssetsPath,
            FileProvider = new PhysicalFileProvider(assetsFolder),
            OnPrepareResponse = context =>
            {
                context.Context.Response.Headers[HeaderNames.CacheControl] = "public, max-age=31536000, immutable";
            },
        });

        return app;
    }

    /// <summary>
    /// Returns index.html for every path the server does not know, so client-side routes work on reload
    /// (client-side routing is allowed for a hosted React UI with an ADR, kafli 8.2.2.4).
    /// Unknown <c>/api</c> and <c>/system</c> paths return 404 instead of the HTML page.
    /// </summary>
    /// <remarks>
    /// The fallback inherits the fallback authorization policy: an unauthenticated browser asking for any UI
    /// path is sent to Ísland.is, exactly like a Razor page would be.
    /// </remarks>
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
