/**
 * Response from `GET /api/overview`. Mirrors `OverviewResponse` in
 * `Core/Contracts/Overview/` of the hosting ASP.NET service; generate it from the
 * OpenAPI document (`/swagger`) when the contract grows (Þróunarhandbók 6. útg., kafli 8.2.2.10).
 */
export interface OverviewResponse {
  /** Name of the ASP.NET service that hosts this UI and its API. */
  serviceName: string;
  /** ASP.NET environment name, e.g. `Development` or `Production`. */
  environmentName: string;
  /** Server time in UTC, ISO 8601. */
  serverTimeUtc: string;
}
