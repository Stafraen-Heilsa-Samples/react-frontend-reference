using Directorate.Health.TemplateUI.Endpoints.SessionEndpoints.Endpoints;
using Microsoft.AspNetCore.Antiforgery;

namespace Directorate.Health.TemplateUI.Clients.TemplateWebClient.Middleware;

/// <summary>
/// Cross-site request forgery (CSRF, CWE-352) protection for the JSON API: every unsafe request to
/// <c>/api</c> must carry a valid antiforgery token, and the React UI gets that token from
/// <c>GET /api/session</c>.
/// <para>
/// <b>Why.</b> The session is a cookie, and the browser sends it with every request to this host, including
/// a request that another site's page makes the browser send (a hidden form, an image, a script). The token
/// is the part such a page cannot produce: it is bound to the signed-in user and to an HttpOnly antiforgery
/// cookie, and the attacker's page can neither read it nor set the request header that carries it.
/// </para>
/// <para>
/// <b>Default on.</b> Validation is decided here by the HTTP method and the path, not by the endpoint, so a
/// new <c>POST</c>, <c>PUT</c>, <c>PATCH</c> or <c>DELETE</c> endpoint is protected without doing anything,
/// and there is no opt-out. Safe methods (<c>GET</c>, <c>HEAD</c>, <c>OPTIONS</c>, <c>TRACE</c>) are never
/// validated, so they must never change state. FastEndpoints' own <c>EnableAntiforgery()</c> /
/// <c>UseAntiforgeryFE()</c> is not used: it is opt-in per endpoint and only checks form posts.
/// </para>
/// <para>
/// <b>How the token reaches the UI (the standard ASP.NET Core SPA pattern).</b> On <c>GET /api/session</c>,
/// which the layout calls on every page load, the middleware issues a token pair: the HttpOnly antiforgery
/// cookie (<see cref="CookieName"/>) and the request token in a cookie the UI can read
/// (<see cref="RequestTokenCookieName"/>, not HttpOnly, <c>SameSite=Strict</c>). <c>src/api/client.ts</c>
/// copies the request token into the <see cref="HeaderName"/> header; the sign-out form sends it as the
/// <see cref="FormFieldName"/> field. The request token is not authentication data: on its own it signs
/// nobody in, and the authentication cookie stays HttpOnly (kafli 12.4).
/// </para>
/// <para>
/// Runs after <c>UseAuthorization()</c>: an unauthenticated call has already been answered 401 by
/// <see cref="ApiUnauthorizedMiddleware"/> and a forbidden one 403, so the token is checked only for a
/// caller who may call the endpoint. A failed check is a 400 ProblemDetails, and the endpoint never runs.
/// </para>
/// </summary>
/// <param name="next">The rest of the pipeline.</param>
/// <param name="antiforgery">The ASP.NET Core antiforgery service.</param>
/// <param name="logger">Logs failed checks, without the token values.</param>
public sealed class ApiAntiforgeryMiddleware(RequestDelegate next, IAntiforgery antiforgery, ILogger<ApiAntiforgeryMiddleware> logger)
{
    /// <summary>
    /// The request header that carries the request token on <c>fetch</c> calls.
    /// </summary>
    public const string HeaderName = "X-XSRF-TOKEN";

    /// <summary>
    /// The form field that carries the request token on a form post (the sign-out form). The ASP.NET Core default.
    /// </summary>
    public const string FormFieldName = "__RequestVerificationToken";

    /// <summary>
    /// The readable cookie that hands the request token to the React UI.
    /// </summary>
    public const string RequestTokenCookieName = "XSRF-TOKEN";

    /// <summary>
    /// The HttpOnly antiforgery cookie that the request token is paired with. <c>__Host-</c>: Secure, path
    /// <c>/</c>, no domain, so no other host can set or read it.
    /// </summary>
    public const string CookieName = "__Host-Antiforgery";

    /// <summary>
    /// Title of the 400 ProblemDetails returned when the check fails.
    /// </summary>
    public const string ValidationFailedTitle = "Antiforgery token validation failed";

    /// <summary>
    /// The path whose <c>GET</c> issues a new token pair.
    /// </summary>
    public static readonly PathString TokenIssuingPath = ApiUnauthorizedMiddleware.ApiPathPrefix + GetSessionEndpoint.Route;

    /// <summary>
    /// Registers the antiforgery services with the names and cookie settings this middleware expects.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddApiAntiforgery(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddAntiforgery(options =>
        {
            options.HeaderName = HeaderName;
            options.FormFieldName = FormFieldName;
            options.Cookie.Name = CookieName;
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.Path = "/";
        });

        return services;
    }

    /// <summary>
    /// Decides whether the request must carry a valid antiforgery token: an unsafe method on <c>/api</c>.
    /// </summary>
    /// <param name="context">The current request.</param>
    /// <returns><see langword="true"/> when the token must be validated.</returns>
    public static bool RequiresValidation(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var method = context.Request.Method;
        var isSafeMethod = HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method) || HttpMethods.IsTrace(method);

        // StartsWithSegments, not StartsWith: "/apifoo" is a different first segment.
        return !isSafeMethod && context.Request.Path.StartsWithSegments(ApiUnauthorizedMiddleware.ApiPathPrefix, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Decides whether to issue a token pair: an authenticated <c>GET /api/session</c>.
    /// </summary>
    /// <param name="context">The current request.</param>
    /// <returns><see langword="true"/> when the response should carry a new token pair.</returns>
    public static bool ShouldIssueToken(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return HttpMethods.IsGet(context.Request.Method) &&
               context.Request.Path.Equals(TokenIssuingPath, StringComparison.OrdinalIgnoreCase) &&
               context.User?.Identity?.IsAuthenticated == true;
    }

    /// <summary>
    /// Validates the token on unsafe <c>/api</c> requests and issues a token pair on <c>GET /api/session</c>.
    /// </summary>
    /// <param name="context">The current request. Must already have passed <c>UseAuthorization()</c>.</param>
    /// <returns>A task that completes when the request has been handled.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (RequiresValidation(context))
        {
            try
            {
                await antiforgery.ValidateRequestAsync(context);
            }
            catch (AntiforgeryValidationException ex)
            {
                // The exception says what was missing or wrong; it never contains the token values
                logger.LogWarning(ex, "Antiforgery validation failed for {Method} {Path}", context.Request.Method, context.Request.Path);

                await TypedResults.Problem(
                                           statusCode: StatusCodes.Status400BadRequest,
                                           title: ValidationFailedTitle,
                                           detail: "Reload the page and try again.")
                                  .ExecuteAsync(context);
                return;
            }
        }
        else if (ShouldIssueToken(context))
        {
            var tokens = antiforgery.GetAndStoreTokens(context);

            // S3330: not HttpOnly on purpose. This cookie carries only the request token, which the React UI
            // must read to send it back in the header. It is not authentication data: the session cookie and
            // the antiforgery cookie it is paired with are both HttpOnly.
#pragma warning disable S3330
            context.Response.Cookies.Append(
                                            RequestTokenCookieName,
                                            tokens.RequestToken ?? string.Empty,
                                            new CookieOptions
                                            {
                                                HttpOnly = false, // The React UI reads it and copies it into the header
                                                Secure = true,
                                                SameSite = SameSiteMode.Strict,
                                                Path = "/",
                                                IsEssential = true,
                                            });
#pragma warning restore S3330
        }

        await next(context);
    }
}
