using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Directorate.Health.TemplateUI.Clients.TemplateWebClient.Pages;

/// <summary>
/// The error page for requests outside <c>/api</c>.
/// </summary>
/// <remarks>
/// Anonymous on purpose: <c>UseExceptionHandler("/Error")</c> re-executes the pipeline, and without this an
/// exception in a request from a signed-out caller would be answered with a redirect to Ísland.is instead of
/// this page.
/// </remarks>
/// <param name="logger">Logger for the exception.</param>
[AllowAnonymous]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
#pragma warning disable S4502 // The ASP.NET Core template default for the error page, which accepts no form post.
[IgnoreAntiforgeryToken]
#pragma warning restore S4502
public class Error(ILogger<Error> logger) : PageModel
{
    /// <summary>
    /// The trace id of the failed request.
    /// </summary>
    public string? RequestId { get; private set; }

    /// <summary>
    /// Whether there is a request id to show.
    /// </summary>
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

    /// <summary>
    /// Records the request id and logs the exception.
    /// </summary>
    public void OnGet()
    {
        RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;

        var exceptionFeature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        if (exceptionFeature is not null)
        {
            logger.LogError(exceptionFeature.Error, "Unhandled exception for request {RequestId}", RequestId);
        }
    }
}
