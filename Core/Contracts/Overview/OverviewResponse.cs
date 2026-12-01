namespace Directorate.Health.TemplateUI.Core.Contracts.Overview;

/// <summary>
/// Response from <c>GET /api/overview</c>, shown on the Home page of the React UI.
/// The TypeScript type in <c>src/types/overview.ts</c> mirrors this contract.
/// </summary>
public class OverviewResponse
{
    /// <summary>
    /// Name of the ASP.NET service that hosts the UI and the API.
    /// </summary>
    public required string ServiceName { get; init; }

    /// <summary>
    /// ASP.NET environment name, e.g. <c>Development</c>, <c>PreProduction</c> or <c>Production</c>.
    /// </summary>
    public required string EnvironmentName { get; init; }

    /// <summary>
    /// Current server time in UTC, serialized as ISO 8601.
    /// </summary>
    public required DateTimeOffset ServerTimeUtc { get; init; }
}
