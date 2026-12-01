/**
 * Response from `GET /api/session`. Mirrors `SessionResponse` in `Core/Contracts/Session/` of the
 * hosting ASP.NET service.
 */
export interface SessionResponse {
  /** Display name of the signed-in user. */
  name: string;
  /**
   * The `<Scope>-<Operation>` permissions the server has granted, e.g. `Overview-Read`. Use them only to
   * show or hide actions; the server checks the permission on every request (kafli 8.2.2.5 and 12.3.4).
   */
  permissions: string[];
}
