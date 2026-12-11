# Engagement API. Build from the REPO ROOT:
#   docker build -f src/Services/Engagement/Engagement.Api/Dockerfile -t engagement-api .

# ---------- Stage 1: BUILD ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/BuildingBlocks/BuildingBlocks.csproj src/BuildingBlocks/
COPY src/Services/Engagement/Engagement.Api/Engagement.Api.csproj src/Services/Engagement/Engagement.Api/
COPY src/BuildingBlocks.Observability/BuildingBlocks.Observability.csproj src/BuildingBlocks.Observability/
COPY src/BuildingBlocks.Messaging/BuildingBlocks.Messaging.csproj src/BuildingBlocks.Messaging/
RUN dotnet restore src/Services/Engagement/Engagement.Api/Engagement.Api.csproj
COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/Services/Engagement/ src/Services/Engagement/
COPY src/BuildingBlocks.Observability/ src/BuildingBlocks.Observability/
COPY src/BuildingBlocks.Messaging/ src/BuildingBlocks.Messaging/
RUN dotnet publish src/Services/Engagement/Engagement.Api/Engagement.Api.csproj -c Release -o /app/publish --no-restore

# ---------- Stage 2: RUN ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "Engagement.Api.dll"]
