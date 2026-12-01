using Directorate.Health.TemplateUI.Core.Contracts.Overview;
using Directorate.Health.TemplateUI.Managers.OverviewManager.Interfaces;
using FastEndpoints;
using Microsoft.AspNetCore.Http;

namespace Directorate.Health.TemplateUI.Endpoints.OverviewEndpoints.Endpoints;

/// <summary>
/// Returns the overview that the Home page of the React UI shows (<c>src/api/Overview.ts</c>).
/// </summary>
/// <remarks>
/// Anonymous in this sample only. A delivered solution puts every endpoint behind the buyer's
/// standard authentication (see README, "Deviations").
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
        AllowAnonymous();

        Description(d => d.Produces<OverviewResponse>(contentType: "application/json")
                          .ProducesProblem(StatusCodes.Status500InternalServerError));
        Summary(s =>
                {
                    s.Summary = "Get overview";
                    s.Description = "Returns the service name, environment and current server time shown on the Home page of the UI.";
                });
    }

    /// <inheritdoc />
    public override async Task HandleAsync(CancellationToken ct)
    {
        await Send.OkAsync(overviewManager.GetOverview(), cancellation: ct);
    }
}
