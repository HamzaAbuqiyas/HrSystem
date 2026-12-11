# How to turn Employees.Api into a Docker image.
# Build it from the REPO ROOT (so Docker can see BuildingBlocks too):
#   docker build -f src/Services/Employees/Employees.Api/Dockerfile -t employees-api .

# ---------- Stage 1: BUILD (big image with the .NET SDK) ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# 1. Copy ONLY the project files first, then restore the NuGet packages.
#    Docker caches this step: if no .csproj changed, the next build skips the slow restore.
COPY src/BuildingBlocks/BuildingBlocks.csproj src/BuildingBlocks/
COPY src/BuildingBlocks.Messaging/BuildingBlocks.Messaging.csproj src/BuildingBlocks.Messaging/
COPY src/Services/Employees/Employees.Domain/Employees.Domain.csproj src/Services/Employees/Employees.Domain/
COPY src/Services/Employees/Employees.Application/Employees.Application.csproj src/Services/Employees/Employees.Application/
COPY src/Services/Employees/Employees.Infrastructure/Employees.Infrastructure.csproj src/Services/Employees/Employees.Infrastructure/
COPY src/Services/Employees/Employees.Api/Employees.Api.csproj src/Services/Employees/Employees.Api/
COPY src/BuildingBlocks.Observability/BuildingBlocks.Observability.csproj src/BuildingBlocks.Observability/
RUN dotnet restore src/Services/Employees/Employees.Api/Employees.Api.csproj

# 2. Now copy the code and publish (compile in Release mode into /app/publish).
COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/BuildingBlocks.Messaging/ src/BuildingBlocks.Messaging/
COPY src/Services/Employees/ src/Services/Employees/
COPY src/BuildingBlocks.Observability/ src/BuildingBlocks.Observability/
RUN dotnet publish src/Services/Employees/Employees.Api/Employees.Api.csproj -c Release -o /app/publish --no-restore

# ---------- Stage 2: RUN (small image with only the ASP.NET runtime) ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Take ONLY the compiled app from stage 1. The SDK and the source code stay behind.
COPY --from=build /app/publish .

# The app listens on port 8080 inside the container, and runs as a normal user (not root).
EXPOSE 8080
# Folder for uploaded documents (a volume in docker-compose), owned by the non-root user so it can write there.
RUN mkdir -p /app/files && chown app:app /app/files
USER app

ENTRYPOINT ["dotnet", "Employees.Api.dll"]
