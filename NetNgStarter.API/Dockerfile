FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files first for NuGet layer caching
COPY ["NetNgStarter.Domain/NetNgStarter.Domain.csproj", "NetNgStarter.Domain/"]
COPY ["NetNgStarter.Application/NetNgStarter.Application.csproj", "NetNgStarter.Application/"]
COPY ["NetNgStarter.Infrastructure/NetNgStarter.Infrastructure.csproj", "NetNgStarter.Infrastructure/"]
COPY ["NetNgStarter.Api/NetNgStarter.Api.csproj", "NetNgStarter.Api/"]
RUN dotnet restore "NetNgStarter.Api/NetNgStarter.Api.csproj"

# Copy remaining source and publish Release build
COPY . .
WORKDIR /src/NetNgStarter.Api
RUN dotnet publish "NetNgStarter.Api.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Install curl for container healthcheck + font libs for PDF rendering
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl libfontconfig1 libfreetype6 fonts-dejavu-core \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .
# Provide base non-secret configuration; container env vars override secrets & connection string
COPY ["NetNgStarter.Api/appsettings.example.json", "./appsettings.json"]

RUN mkdir -p /app/wwwroot/uploads/general /app/Logs

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

HEALTHCHECK --interval=15s --timeout=5s --start-period=25s --retries=5 \
    CMD curl -fsS http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "NetNgStarter.Api.dll"]
