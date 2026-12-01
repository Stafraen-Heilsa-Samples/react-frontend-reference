# Core

The innermost layer (Þróunarhandbók 6. útg., Viðaukar 16.1 and 16.2). Core references no other layer.

| Project | Contents |
|---------|----------|
| `Configuration/` | Shared definitions: `Authorization/PermissionClaims.cs` holds the `<Scope>-<Operation>` permission names and the application access claim (kafli 12.3). Strongly typed options classes go here too. |
| `Contracts/` | Request and response contracts of the API, one folder per feature area (`Overview/`, `Session/`). `src/types/` in the React UI mirrors them. |
| `Providers/` | Small services shared by the layers above. `IAuthenticatedUserProvider` reads the signed-in user's name, national id and permissions from the request claims. Registered by `ServiceRegistry.cs`. |

## Rules

- Contracts never carry the national id unless a screen must show it.
- Permission names are constants in `PermissionClaims`; never write a claim name as a string literal elsewhere.
