# syntax=docker/dockerfile:1

# =========================================================
# MinhaApi (.NET 8) - Dockerfile multi-stage
#   target "dev"   -> dotnet watch com hot reload (uso local)
#   target "build" -> restore + publish (valida a compilação no CI)
#   target "final" -> imagem enxuta de runtime (produção)
# =========================================================

ARG DOTNET_VERSION=8.0

# ---------- Desenvolvimento (hot reload) ----------
FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS dev
WORKDIR /src
ENV ASPNETCORE_URLS=http://0.0.0.0:8080 \
    DOTNET_USE_POLLING_FILE_WATCHER=true \
    DOTNET_WATCH_RESTART_ON_RUDE_EDIT=true \
    DOTNET_CLI_TELEMETRY_OPTOUT=1
COPY MinhaApi.csproj ./
RUN dotnet restore MinhaApi.csproj
COPY . .
EXPOSE 8080
CMD ["dotnet", "watch", "run", "--project", "MinhaApi.csproj", "--no-launch-profile"]

# ---------- Build / Publish ----------
FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS build
WORKDIR /src
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1
# restore em camada separada para aproveitar cache
COPY MinhaApi.csproj ./
RUN dotnet restore MinhaApi.csproj
COPY . .
RUN dotnet publish MinhaApi.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false /p:TreatWarningsAsErrors=false

# ---------- Runtime (produção) ----------
# Variante Alpine: imagem menor e com wget (busybox) para o HEALTHCHECK
FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION}-alpine AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://0.0.0.0:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true \
    DOTNET_EnableDiagnostics=0
COPY --from=build --chown=root:root /app/publish .
# usuário não-root já existente nas imagens .NET 8
USER app
EXPOSE 8080
HEALTHCHECK --interval=15s --timeout=5s --start-period=30s --retries=5 \
  CMD wget -qO- http://127.0.0.1:8080/health > /dev/null || exit 1
ENTRYPOINT ["dotnet", "MinhaApi.dll"]
