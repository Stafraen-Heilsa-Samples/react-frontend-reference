namespace Directorate.Health.TemplateUI.Core.Contracts.Session;

/// <summary>
/// Response from <c>GET /api/session</c>: who is signed in and what the server lets them do.
/// The TypeScript type in <c>src/types/session.ts</c> mirrors this contract.
/// </summary>
/// <remarks>
/// The national id is deliberately not part of this contract. The browser only needs a name to show and the
/// list of permissions, so it can show the actions the server has allowed (Þróunarhandbók 6. útg., kafli
/// 8.2.2.5). The server still checks the permission on every request.
/// </remarks>
public class SessionResponse
{
    /// <summary>
    /// Display name of the signed-in user, from the <c>name</c> claim.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// The <c>&lt;Scope&gt;-&lt;Operation&gt;</c> permissions the user holds, e.g. <c>Overview-Read</c>.
    /// </summary>
    public required IReadOnlyList<string> Permissions { get; init; }
}
