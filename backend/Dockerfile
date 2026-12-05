# --- Stage 1: build (SDK image, never shipped) ---
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore in its own layer so it stays cached until the csproj changes.
COPY ["FleMot.Api/FleMot.Api.csproj", "FleMot.Api/"]
RUN dotnet restore "FleMot.Api/FleMot.Api.csproj"

COPY . .
WORKDIR /src/FleMot.Api

# publish builds the project itself: a separate build step would compile twice.
RUN dotnet publish "FleMot.Api.csproj" -c Release -o /app/publish --no-restore /p:UseAppHost=false

# --- Stage 2: runtime (ASP.NET image only, no SDK, no extra tools) ---
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "FleMot.Api.dll"]

EXPOSE 8080
