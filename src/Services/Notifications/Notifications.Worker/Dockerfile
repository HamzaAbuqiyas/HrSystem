# Notifications worker. Build from the REPO ROOT:
#   docker build -f src/Services/Notifications/Notifications.Worker/Dockerfile -t notifications-worker .

# ---------- Stage 1: BUILD ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/BuildingBlocks.Messaging/BuildingBlocks.Messaging.csproj src/BuildingBlocks.Messaging/
COPY src/Services/Notifications/Notifications.Worker/Notifications.Worker.csproj src/Services/Notifications/Notifications.Worker/
COPY src/BuildingBlocks.Observability/BuildingBlocks.Observability.csproj src/BuildingBlocks.Observability/
COPY src/BuildingBlocks.Email/BuildingBlocks.Email.csproj src/BuildingBlocks.Email/
RUN dotnet restore src/Services/Notifications/Notifications.Worker/Notifications.Worker.csproj
COPY src/BuildingBlocks.Messaging/ src/BuildingBlocks.Messaging/
COPY src/Services/Notifications/ src/Services/Notifications/
COPY src/BuildingBlocks.Observability/ src/BuildingBlocks.Observability/
COPY src/BuildingBlocks.Email/ src/BuildingBlocks.Email/
RUN dotnet publish src/Services/Notifications/Notifications.Worker/Notifications.Worker.csproj -c Release -o /app/publish --no-restore

# ---------- Stage 2: RUN (no web server needed: the plain .NET runtime is enough) ----------
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "Notifications.Worker.dll"]
