using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Directorate.Health.TemplateUI.Clients.TemplateWebClient.Pages;

/// <summary>
/// Shown when sign-in succeeded but the user does not hold the application access claim. Anonymous, because
/// the caller has just been refused by the authorization policy.
/// </summary>
[AllowAnonymous]
public class AccessDenied : PageModel
{
}
