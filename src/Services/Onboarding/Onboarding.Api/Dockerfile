# Onboarding API. Build from the REPO ROOT:
#   docker build -f src/Services/Onboarding/Onboarding.Api/Dockerfile -t onboarding-api .

# ---------- Stage 1: BUILD ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/BuildingBlocks/BuildingBlocks.csproj src/BuildingBlocks/
COPY src/Services/Onboarding/Onboarding.Api/Onboarding.Api.csproj src/Services/Onboarding/Onboarding.Api/
COPY src/BuildingBlocks.Observability/BuildingBlocks.Observability.csproj src/BuildingBlocks.Observability/
COPY src/BuildingBlocks.Messaging/BuildingBlocks.Messaging.csproj src/BuildingBlocks.Messaging/
RUN dotnet restore src/Services/Onboarding/Onboarding.Api/Onboarding.Api.csproj
COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/Services/Onboarding/ src/Services/Onboarding/
COPY src/BuildingBlocks.Observability/ src/BuildingBlocks.Observability/
COPY src/BuildingBlocks.Messaging/ src/BuildingBlocks.Messaging/
RUN dotnet publish src/Services/Onboarding/Onboarding.Api/Onboarding.Api.csproj -c Release -o /app/publish --no-restore

# ---------- Stage 2: RUN ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "Onboarding.Api.dll"]
