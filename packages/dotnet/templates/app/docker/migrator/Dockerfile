FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /app
COPY . ./
RUN dotnet restore Src/Host/MyApp.Host.Migrator/MyApp.Host.Migrator.csproj \
    && dotnet publish -o out -c Release Src/Host/MyApp.Host.Migrator/MyApp.Host.Migrator.csproj

FROM mcr.microsoft.com/dotnet/runtime:11.0
WORKDIR /app
COPY --from=build --chown=app:app /app/out .
COPY --chown=app:app --chmod=755 docker/migrator/entrypoint.sh /entrypoint.sh

USER app
ENTRYPOINT ["/entrypoint.sh"]
