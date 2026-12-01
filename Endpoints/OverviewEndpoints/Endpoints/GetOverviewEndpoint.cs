using Directorate.Health.TemplateUI.Core.Configuration.Authorization;
using Directorate.Health.TemplateUI.Core.Contracts.Overview;
using Directorate.Health.TemplateUI.Managers.OverviewManager.Interfaces;
using FastEndpoints;
using Microsoft.AspNetCore.Http;

namespace Directorate.Health.TemplateUI.Endpoints.OverviewEndpoints.Endpoints;

/// <summary>
/// Returns the overview that the Home page of the React UI shows (<c>src/api/Overview.ts</c>).
/// </summary>
/// <remarks>
/// Requires the <see cref="PermissionClaims.OverviewRead"/> permission (Þróunarhandbók 6. útg., kafli 12.3). The
/// policy of the same name also requires an authenticated user with the application access claim, see
/// <c>Clients/TemplateWebClient/Authorization/AuthorizationPolicies.cs</c>. Unauthenticated: 401. Missing
/// claim: 403.
/// </remarks>
public class GetOverviewEndpoint(IOverviewManager overviewManager) : EndpointWithoutRequest<OverviewResponse>
{
    /// <summary>
    /// Route of the endpoint, relative to the <c>/api</c> prefix.
    /// </summary>
    public const string Route = "/overview";

    /// <inheritdoc />
    public override void Configure()
    {
        Get(Route);
        Policies(PermissionClaims.OverviewRead);

        Description(d => d.Produces<OverviewResponse>(contentType: "application/json")
                          .Produces(StatusCodes.Status401Unauthorized)
                          .Produces(StatusCodes.Status403Forbidden)
                          .ProducesProblem(StatusCodes.Status500InternalServerError));
        Summary(s =>
                {
                    s.Summary = "Get overview";
                    s.Description = $"Returns the service name, environment and current server time shown on the Home page of the UI. Requires the '{PermissionClaims.OverviewRead}' claim.";
                });
    }

    /// <inheritdoc />
    public override async Task HandleAsync(CancellationToken ct)
    {
        await Send.OkAsync(overviewManager.GetOverview(), cancellation: ct);
    }
}
