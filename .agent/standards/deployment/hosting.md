# Hosting the React UI

The React UI is static files in `wwwroot` of the one ASP.NET service that also provides its API; the .NET build builds the UI (Þróunarhandbók 6. útg., kafli 8.2.2.10 and 8.2.2.14).

## Where things live

| Path | What |
|------|------|
| `package.json`, `src/`, `Tests/UnitTests/**/*.test.ts(x)`, `vite.config.ts`, `eslint.config.js` | React source and tooling, repository root (Viðaukar 16.1, 16.4) |
| `Clients/TemplateWebClient/` | ASP.NET composition root: API + static UI |
| `Clients/TemplateWebClient/wwwroot/` | Vite output. Generated, git-ignored, never edited by hand |
| `Endpoints/<FeatureArea>/` | FastEndpoints (REPR) under `/api`; one folder per feature area |
| `src/api/<FeatureArea>.ts` | Calls to that feature area; same name as the `Endpoints/` folder |

## MSBuild target

`TemplateWebClient.csproj` holds three targets:

```xml
<Target Name="NpmInstall" Inputs="package-lock.json" Outputs="node_modules\.package-lock.json">
  <Exec Command="npm ci --no-audit --no-fund" WorkingDirectory="$(FrontendRoot)" />
</Target>
<Target Name="BuildFrontend" BeforeTargets="Build" DependsOnTargets="NpmInstall"
        Inputs="@(FrontendInputs)" Outputs="wwwroot\index.html;$(IntermediateOutputPath)frontend.build.stamp">
  <Exec Command="npm run build" WorkingDirectory="$(FrontendRoot)" />
</Target>
<Target Name="PublishFrontend" AfterTargets="ComputeResolvedFilesToPublishList"> <!-- adds wwwroot\** except *.map --> </Target>
```

- `npm run build` is `tsc --noEmit && vite build`, so a type error fails `dotnet build`.
- Debug builds write source maps; Release builds and `dotnet publish` do not ship them.
- `EnableDefaultContentItems` is `false` so a stale `wwwroot` is never picked up as static web assets at evaluation time. The Razor system pages are listed as `Content` explicitly.
- `-p:SkipFrontendBuild=true` skips the npm targets (used by the Release-absence test; design-time builds skip them too).

## Runtime

```csharp
app.UseReactUiAssets();        // UseStaticFiles for /assets/* only (hashed, cached 1 year), before authentication
app.UseRouting(); app.UseSession(); app.UseTracingMiddleware();
app.UseHealthMonitoring();     // /system/alive, /system/ready (anonymous)
app.UsePrometheusMetrics();    // /system/metrics (anonymous)
app.UseAuthentication();
app.UseMiddleware<ApiUnauthorizedMiddleware>();   // unauthenticated /api -> 401, not a redirect
app.UseAuthorization();
app.UseFastEndpoints(c => c.Endpoints.RoutePrefix = "api");
app.MapRazorPages();           // /accessdenied, /signedout, /Error (anonymous)
app.MapReactUiFallback();      // MapFallbackToFile("index.html") behind the fallback policy; unknown /api/* and /system/* stay 404
```

`index.html` is never served as a static file: only the fallback route serves it, so the shell only reaches a signed-in, authorized user. See `../security/authentication.md`.

## Development

- `dotnet run --project Clients/TemplateWebClient` builds everything and serves UI + API on one origin. Without a registered Ísland.is client, turn on the development authentication handler first: `dotnet user-secrets set DevAuthentication:Enabled true --project Clients/TemplateWebClient`.
- Optional hot reload: run `dotnet run` and `npm run dev` together. Vite proxies `/api` to `https://localhost:5001`. This is a development convenience only; sign-in still happens on the ASP.NET origin.

## Docker and Kubernetes

- `Dockerfile` copies the `dotnet publish` output into `mcr.microsoft.com/dotnet/aspnet` and runs as `$APP_UID`. No build, no Node.js in the image (Viðaukar 6.5, 19.2).
- `.kube/deployments/TEMPLATE-ui-web/` is the only chart. There is no separate UI deployment.

## Rules

- Never add a second container, nginx, or Node.js server for the UI.
- Never commit `wwwroot` output; it is rebuilt by `dotnet build`.
- Never call an API on another origin from the UI; use relative `/api/...` paths.
- Always keep `Inputs`/`Outputs` on the npm targets current when adding front-end config files.
- Always put new API routes under `/api` so the SPA fallback does not answer them.
