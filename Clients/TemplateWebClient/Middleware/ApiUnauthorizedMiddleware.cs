namespace Directorate.Health.TemplateUI.Clients.TemplateWebClient.Middleware;

/// <summary>
/// Answers an unauthenticated request to <c>/api</c> with a bare 401 instead of letting the authorization
/// middleware challenge it with a 302 to Ísland.is.
/// <para>
/// <b>Why.</b> A redirect to an HTML sign-in page is the right answer for a browser navigation and the wrong
/// one for a <c>fetch</c>: the React UI cannot follow it and cannot tell "the session expired" from "the server
/// is broken". A 401 says exactly one thing, and <c>src/api/client.ts</c> reacts to it by reloading the page
/// once, which takes the normal sign-in path through the fallback route.
/// </para>
/// <para>
/// <b>Why the test is on the principal and not on the response status.</b> Signing out of OpenID Connect is a
/// redirect on purpose. Rewriting every 302 under <c>/api</c> into a 401 would break
/// <c>POST /api/session/signout</c>; testing whether the caller is authenticated on the way in does not.
/// </para>
/// <para>
/// An authenticated caller without the required claim is not handled here: that is a 403, and the
/// authorization middleware answers it.
/// </para>
/// </summary>
/// <param name="next">The rest of the pipeline.</param>
public sealed class ApiUnauthorizedMiddleware(RequestDelegate next)
{
    /// <summary>
    /// The path prefix of the JSON API.
    /// </summary>
    public const string ApiPathPrefix = "/api";

    /// <summary>
    /// Decides whether this is an unauthenticated request to the JSON API.
    /// </summary>
    /// <param name="context">The current request.</param>
    /// <returns><see langword="true"/> when the request must be answered with a 401.</returns>
    public static bool ShouldChallengeAsUnauthorized(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // StartsWithSegments, not StartsWith: "/apifoo" is a different first segment.
        return context.Request.Path.StartsWithSegments(ApiPathPrefix, StringComparison.OrdinalIgnoreCase) &&
               context.User?.Identity?.IsAuthenticated != true;
    }

    /// <summary>
    /// Short-circuits an unauthenticated API request with a 401 and an empty body, or passes it on.
    /// </summary>
    /// <param name="context">The current request. Must already have passed <c>UseAuthentication()</c>.</param>
    /// <returns>A task that completes when the request has been handled.</returns>
    public Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!ShouldChallengeAsUnauthorized(context))
        {
            return next(context);
        }

        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.ContentLength = 0;
        return Task.CompletedTask;
    }
}
