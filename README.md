# 🏢 HrSystem — HR / Employee Management as Microservices (.NET 10)

A learning-and-portfolio project: an HR system split into independent .NET services, built **one phase at a time** so every concept is understood before the next one starts.

> 🚧 **Work in progress.** What's done and what's next is tracked in [`docs/ROADMAP.md`](docs/ROADMAP.md). My own notes for each phase (what I learned, problems I hit, how I fixed them) are in [`docs/LEARNING.md`](docs/LEARNING.md).

---

## ✅ What's built so far

### Employees service — Clean Architecture + CQRS
Departments and employees: create, read, update, deactivate / reactivate.

```
Employees.Api ──► Employees.Application ──► Employees.Domain
      │                    ▲
      └──► Employees.Infrastructure┘  (EF Core + SQL Server)
```

- **Domain** — `Employee`, `Department` (plain C#, no EF Core)
- **Application** — one folder per use case: commands and queries with **MediatR** (CQRS), validators with **FluentValidation** (the MediatR validation pipeline is being added), DTOs, `OperationResult`
- **Infrastructure** — EF Core with the Fluent API (configurations, relationships, migrations), SQL Server
- **Api** — thin controllers that only send commands / queries
- Business rules: **soft delete** (`IsActive`) because other services reference employees, and a manager hierarchy as a nullable self-reference (`ManagerId`) with checks against loops

### Leave service — Vertical Slice Architecture
Request leave, see history, get by id, approve, reject, cancel — **6 independent feature folders**.

```
Features/
├── RequestLeave/     endpoint + handler + request + result
├── GetLeaveHistory/
├── GetLeaveById/
├── ApproveLeave/
├── RejectLeave/
└── CancelLeave/
```

- **Minimal APIs** with **Carter** (each feature registers its own endpoint)
- **Marten** stores leave requests as JSON documents in **PostgreSQL** (no migrations)
- Leave keeps only the `EmployeeId` — each service owns its own database

Using **two different architectures on purpose** lets me compare them: Clean Architecture where the rules are rich and shared (Employees), Vertical Slice where features are independent (Leave).

## 🗺️ Coming next (see the roadmap)
DDD value objects & aggregates · Docker / docker-compose · gRPC · RabbitMQ + MassTransit · Notifications & Attendance services · Redis · Identity (JWT) · YARP API gateway · Polly & Outbox · OpenTelemetry · tests · Angular front end · CI.

## 🛠️ Tech stack
C# · .NET 10 · ASP.NET Core (Web API controllers + Minimal APIs) · Carter · MediatR · FluentValidation · Entity Framework Core · SQL Server · Marten · PostgreSQL · OpenAPI

## 🚀 Run it locally

**Requirements:** .NET 10 SDK, SQL Server LocalDB (comes with Visual Studio), PostgreSQL.

1. Open `HrSystem.slnx` in Visual Studio.
2. **Employees** — uses `(localdb)\mssqllocaldb` by default (`appsettings.json`). Create the database:
   ```bash
   dotnet ef database update --project src/Services/Employees/Employees.Infrastructure --startup-project src/Services/Employees/Employees.Api
   ```
3. **Leave** — add the PostgreSQL connection string to User Secrets (it is never stored in git):
   ```bash
   dotnet user-secrets set "ConnectionStrings:LeavePostgres" "Host=localhost;Database=leave;Username=postgres;Password=YOUR_PASSWORD" --project src/Services/Leave/Leave.Api
   ```
   Marten creates its tables on first use.
4. Run `Employees.Api` and/or `Leave.Api`. Each project has a `.http` file with ready-made requests.

---

Built by **Hamza Abuqiyas** · [GitHub](https://github.com/HamzaAbuqiyas) · [Portfolio](https://hamzaabuqiyas.github.io)
