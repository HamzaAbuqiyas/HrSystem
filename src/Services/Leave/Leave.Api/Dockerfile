# How to turn Leave.Api into a Docker image.
# Build it from the REPO ROOT (so Docker can see BuildingBlocks too):
#   docker build -f src/Services/Leave/Leave.Api/Dockerfile -t leave-api .

# ---------- Stage 1: BUILD (big image with the .NET SDK) ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# 1. Project files first, then restore (cached when no .csproj changed).
COPY src/BuildingBlocks/BuildingBlocks.csproj src/BuildingBlocks/
COPY src/BuildingBlocks.Messaging/BuildingBlocks.Messaging.csproj src/BuildingBlocks.Messaging/
COPY src/Services/Leave/Leave.Api/Leave.Api.csproj src/Services/Leave/Leave.Api/
COPY src/BuildingBlocks.Observability/BuildingBlocks.Observability.csproj src/BuildingBlocks.Observability/
RUN dotnet restore src/Services/Leave/Leave.Api/Leave.Api.csproj

# 2. The code, then publish.
COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/BuildingBlocks.Messaging/ src/BuildingBlocks.Messaging/
COPY src/Services/Leave/ src/Services/Leave/
# The gRPC contract lives in LeavePolicy; Leave generates its client from it.
COPY src/Services/LeavePolicy/LeavePolicy.Grpc/Protos/ src/Services/LeavePolicy/LeavePolicy.Grpc/Protos/
COPY src/BuildingBlocks.Observability/ src/BuildingBlocks.Observability/
RUN dotnet publish src/Services/Leave/Leave.Api/Leave.Api.csproj -c Release -o /app/publish --no-restore

# ---------- Stage 2: RUN (small image with only the ASP.NET runtime) ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

EXPOSE 8080
USER app

ENTRYPOINT ["dotnet", "Leave.Api.dll"]
