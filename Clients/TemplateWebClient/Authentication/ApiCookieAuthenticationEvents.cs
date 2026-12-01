using Microsoft.AspNetCore.Authentication.Cookies;

namespace Directorate.Health.TemplateUI.Clients.TemplateWebClient.Authentication;

/// <summary>
/// Makes the cookie session answer a forbidden <c>/api</c> request with a 403 instead of a 302 to
/// <c>/accessdenied</c>.
/// </summary>
/// <remarks>
/// A signed-in user who lacks a permission (for example <c>Overview-Read</c>) is forbidden. For a page that
/// means the <c>/accessdenied</c> page; for a <c>fetch</c> from the React UI a redirect would be followed
/// silently and return HTML with status 200. The UI must see the 403 and show its own message. Everything
/// outside <c>/api</c> keeps the library's redirect.
/// </remarks>
public static class ApiCookieAuthenticationEvents
{
    /// <summary>
    /// Wraps <see cref="CookieAuthenticationEvents.OnRedirectToAccessDenied"/> so that <c>/api</c> requests get
    /// a bare 403. Pass it as the continuation of <c>AddCookieAuthentication</c>.
    /// </summary>
    /// <param name="options">The cookie options configured by the library.</param>
    public static void AnswerApiRequestsWithStatusCodes(CookieAuthenticationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var redirectToAccessDenied = options.Events.OnRedirectToAccessDenied;
        options.Events.OnRedirectToAccessDenied = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            }

            return redirectToAccessDenied(context);
        };
    }
}
