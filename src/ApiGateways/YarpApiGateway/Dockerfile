# YARP API Gateway. Build from the REPO ROOT:
#   docker build -f src/ApiGateways/YarpApiGateway/Dockerfile -t yarp-gateway .

# ---------- Stage 1: BUILD ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/BuildingBlocks/BuildingBlocks.csproj src/BuildingBlocks/
COPY src/ApiGateways/YarpApiGateway/YarpApiGateway.csproj src/ApiGateways/YarpApiGateway/
COPY src/BuildingBlocks.Observability/BuildingBlocks.Observability.csproj src/BuildingBlocks.Observability/
RUN dotnet restore src/ApiGateways/YarpApiGateway/YarpApiGateway.csproj
COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/ApiGateways/ src/ApiGateways/
COPY src/BuildingBlocks.Observability/ src/BuildingBlocks.Observability/
RUN dotnet publish src/ApiGateways/YarpApiGateway/YarpApiGateway.csproj -c Release -o /app/publish --no-restore

# ---------- Stage 2: RUN ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "YarpApiGateway.dll"]
