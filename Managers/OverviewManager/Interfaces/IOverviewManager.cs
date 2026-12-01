using Directorate.Health.TemplateUI.Core.Contracts.Overview;

namespace Directorate.Health.TemplateUI.Managers.OverviewManager.Interfaces;

/// <summary>
/// Builds the overview shown on the Home page of the React UI.
/// </summary>
public interface IOverviewManager
{
    /// <summary>
    /// Returns the name and environment of the running service and the current server time.
    /// </summary>
    /// <returns>The overview for the Home page.</returns>
    OverviewResponse GetOverview();
}
