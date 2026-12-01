using Directorate.Health.TemplateUI.Core.Contracts.Overview;
using Directorate.Health.TemplateUI.Managers.OverviewManager.Interfaces;
using Microsoft.Extensions.Hosting;

namespace Directorate.Health.TemplateUI.Managers.OverviewManager;

/// <inheritdoc />
public class OverviewManager(
    IHostEnvironment hostEnvironment,
    TimeProvider timeProvider)
    : IOverviewManager
{
    /// <inheritdoc />
    public OverviewResponse GetOverview()
    {
        // The server decides what the UI shows; the React UI only displays it (kafli 8.2, thin client)
        return new OverviewResponse
        {
            ServiceName = hostEnvironment.ApplicationName,
            EnvironmentName = hostEnvironment.EnvironmentName,
            ServerTimeUtc = timeProvider.GetUtcNow(),
        };
    }
}
