using Directorate.Health.TemplateUI.Core.Contracts.Session;
using Directorate.Health.TemplateUI.Core.Providers.Interfaces.Providers;
using FastEndpoints;
using Microsoft.AspNetCore.Http;

namespace Directorate.Health.TemplateUI.Endpoints.SessionEndpoints.Endpoints;

/// <summary>
/// Tells the React UI who is signed in and which permissions the server has granted
/// (<c>src/api/Session.ts</c>).
/// </summary>
/// <remarks>
/// Protected by the default policy: an authenticated user with the application access claim. An
/// unauthenticated call is answered 401 by <c>ApiUnauthorizedMiddleware</c>, which is how the UI learns that
/// the session has expired.
/// </remarks>
public class GetSessionEndpoint(IAuthenticatedUserProvider authenticatedUserProvider) : EndpointWithoutRequest<SessionResponse>
{
    /// <summary>
    /// Route of the endpoint, relative to the <c>/api</c> prefix.
    /// </summary>
    public const string Route = "/session";

    /// <inheritdoc />
    public override void Configure()
    {
        Get(Route);

        Description(d => d.Produces<SessionResponse>(contentType: "application/json")
                          .Produces(StatusCodes.Status401Unauthorized)
                          .Produces(StatusCodes.Status403Forbidden));
        Summary(s =>
                {
                    s.Summary = "Get the signed-in session";
                    s.Description = "Returns the display name of the signed-in user and the permissions the server has granted. Requires the application access claim.";
                });
    }

    /// <inheritdoc />
    public override async Task HandleAsync(CancellationToken ct)
    {
        // Only the display name and the permissions. The national id stays on the server.
        var response = new SessionResponse
        {
            Name = authenticatedUserProvider.FullName ?? string.Empty,
            Permissions = authenticatedUserProvider.GetPermissions(),
        };

        await Send.OkAsync(response, cancellation: ct);
    }
}
