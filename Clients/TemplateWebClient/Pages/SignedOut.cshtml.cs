using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Directorate.Health.TemplateUI.Clients.TemplateWebClient.Pages;

/// <summary>
/// Shown after sign-out. Anonymous, because the user no longer has a session.
/// </summary>
[AllowAnonymous]
public class SignedOut : PageModel
{
}
