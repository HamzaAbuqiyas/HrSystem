# Attendance API. Build from the REPO ROOT:
#   docker build -f src/Services/Attendance/Attendance.Api/Dockerfile -t attendance-api .

# ---------- Stage 1: BUILD ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/BuildingBlocks/BuildingBlocks.csproj src/BuildingBlocks/
COPY src/Services/Attendance/Attendance.Api/Attendance.Api.csproj src/Services/Attendance/Attendance.Api/
COPY src/BuildingBlocks.Observability/BuildingBlocks.Observability.csproj src/BuildingBlocks.Observability/
RUN dotnet restore src/Services/Attendance/Attendance.Api/Attendance.Api.csproj
COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/Services/Attendance/ src/Services/Attendance/
COPY src/BuildingBlocks.Observability/ src/BuildingBlocks.Observability/
RUN dotnet publish src/Services/Attendance/Attendance.Api/Attendance.Api.csproj -c Release -o /app/publish --no-restore

# ---------- Stage 2: RUN ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "Attendance.Api.dll"]
