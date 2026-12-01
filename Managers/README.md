# Managers

Flow control and business rules behind the endpoints (Þróunarhandbók 6. útg., Viðaukar 16.1 and 16.2). Managers never reference `Endpoints/` or `Clients/`.

| Project | Contents |
|---------|----------|
| `OverviewManager/` | `IOverviewManager.GetOverview()`: service name, environment and server time for the Home page |

Each manager has an interface, is registered as transient in the project's `ServiceRegistry.cs`, and is unit tested with its dependencies mocked. When data lives in another service, add a `Repositories/<Name>ApiAccess` project and call it from here (see ADR 0002, section 5).
