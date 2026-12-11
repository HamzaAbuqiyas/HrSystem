# LeavePolicy gRPC service. Build from the REPO ROOT:
#   docker build -f src/Services/LeavePolicy/LeavePolicy.Grpc/Dockerfile -t leavepolicy-grpc .

# ---------- Stage 1: BUILD ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Services/LeavePolicy/LeavePolicy.Grpc/LeavePolicy.Grpc.csproj src/Services/LeavePolicy/LeavePolicy.Grpc/
COPY src/BuildingBlocks/BuildingBlocks.csproj src/BuildingBlocks/
COPY src/BuildingBlocks.Observability/BuildingBlocks.Observability.csproj src/BuildingBlocks.Observability/
RUN dotnet restore src/Services/LeavePolicy/LeavePolicy.Grpc/LeavePolicy.Grpc.csproj
COPY src/Services/LeavePolicy/ src/Services/LeavePolicy/
COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/BuildingBlocks.Observability/ src/BuildingBlocks.Observability/
RUN dotnet publish src/Services/LeavePolicy/LeavePolicy.Grpc/LeavePolicy.Grpc.csproj -c Release -o /app/publish --no-restore

# ---------- Stage 2: RUN ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
# The SQLite file lives in /app/data (a volume). The "app" user must be allowed to write there.
RUN mkdir -p /app/data && chown app /app/data
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "LeavePolicy.Grpc.dll"]
