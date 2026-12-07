# Packages the published output of Clients/TemplateWebClient: the ASP.NET service that provides
# the API and serves the built React UI from wwwroot (Þróunarhandbók 6. útg., kafli 8.2.2.14).
#
# Nothing is built here. CI runs `dotnet publish`, whose MSBuild target has already run
# `npm ci` and `npm run build` into wwwroot, and the Docker build context is that publish
# folder (Viðaukar 6.3 and 19.2). There is no Node.js in this image.
#
# Build locally:
#   dotnet publish Clients/TemplateWebClient/TemplateWebClient.csproj -c Release -o publish
#   docker build -f Dockerfile -t template-ui-web:local publish
#   docker run --rm -p 8080:8080 template-ui-web:local
FROM mcr.microsoft.com/dotnet/aspnet:10.0.15 AS base
WORKDIR /app
EXPOSE 8080

COPY . .

# Pull in Debian security fixes released after the base image was published
RUN apt-get update && apt-get upgrade -y && rm -rf /var/lib/apt/lists/*

# Grant the non-root user ownership of the app folder so that the deployment
# can copy appsettings.override.json (from Vault) next to the application
RUN chown $APP_UID:$APP_UID /app

# Run as the limited, non-root user that the .NET images provide
# https://github.com/dotnet/dotnet-docker/discussions/4995
USER $APP_UID

ENTRYPOINT ["dotnet", "Directorate.Health.TemplateUI.Clients.TemplateWebClient.dll"]
