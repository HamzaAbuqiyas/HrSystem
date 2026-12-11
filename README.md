# 🏢 HrSystem — HR / Employee Management as Microservices (.NET 10 + Angular)

[![CI](https://github.com/HamzaAbuqiyas/HrSystem/actions/workflows/ci.yml/badge.svg)](https://github.com/HamzaAbuqiyas/HrSystem/actions/workflows/ci.yml)

An HR system split into **8 independent .NET services** behind an API gateway, with an Angular front end.
Employee profiles and an org chart, leave requests with manager approval, leave balances counted in working days
(weekends + public holidays), a team calendar, attendance (check-in / check-out), **monthly payroll with PDF payslips**,
admin reports with charts, email notifications, login with roles. Everything runs with **one command** in Docker.

It was built **one phase at a time** (see [`docs/ROADMAP.md`](docs/ROADMAP.md)), so each pattern is used where it makes sense
rather than everywhere.

![Leave approvals](docs/screenshots/04-approvals.png)

---

## 🗺️ Architecture

```mermaid
flowchart LR
    UI["Angular UI<br/>(nginx)"] -->|/api| GW["YARP API Gateway<br/>JWT check · rate limit"]

    GW --> ID["Identity.Api<br/>ASP.NET Identity · JWT"]
    GW --> EMP["Employees.Api<br/>Clean Architecture · DDD · CQRS"]
    GW --> LV["Leave.Api<br/>Vertical Slice · Carter"]
    GW --> ATT["Attendance.Api<br/>Minimal API · Decorator"]
    GW --> PAY["Payroll.Api<br/>Minimal API · QuestPDF"]

    LV -->|gRPC| LP["LeavePolicy.Grpc"]
    PAY -->|"Refit (salaries)"| EMP
    PAY -->|"Refit (unpaid days)"| LV

    EMP -. "EmployeeCreated (Outbox)" .-> MQ[(RabbitMQ)]
    LV -. "LeaveRequested / Approved / Rejected" .-> MQ
    PAY -. "PayslipIssued (Outbox)" .-> MQ
    MQ -.-> NOT["Notifications.Worker"]
    NOT -->|Refit + service JWT| EMP
    NOT -->|login| ID

    ID --- SQL1[(SQL Server<br/>IdentityDb)]
    EMP --- SQL2[(SQL Server<br/>EmployeesDb)]
    LV --- PG1[(PostgreSQL<br/>Marten documents)]
    ATT --- PG2[(PostgreSQL<br/>attendancedb)]
    PAY --- PG3[(PostgreSQL<br/>payrolldb)]
    ATT --- RD[(Redis cache)]
    NOT --- RD
    LP --- SL[(SQLite)]
```

Every service also sends **traces, metrics and logs** (OpenTelemetry) to the **.NET Aspire dashboard**.

| Service | Style | Data | Talks to |
|---|---|---|---|
| **Employees.Api** | Clean Architecture + DDD (value objects, aggregates, domain events) + CQRS with MediatR | SQL Server (EF Core) | publishes events through the **MassTransit Outbox** |
| **Leave.Api** | Vertical Slice (one folder per feature), Minimal APIs + Carter | PostgreSQL as a document DB (Marten) | **gRPC** client of LeavePolicy, publishes events |
| **LeavePolicy.Grpc** | small gRPC server (Protobuf contract): entitlements, weekend days, public holidays | SQLite (EF Core) | — |
| **Attendance.Api** | Minimal APIs, cached repository **decorator** (cache-aside) | PostgreSQL (EF Core) + Redis | — |
| **Payroll.Api** | Minimal APIs, pure calculator (unit tested), PDF payslips with **QuestPDF**, token propagation | PostgreSQL (EF Core) | Refit to Employees + Leave, publishes `PayslipIssued` through the **Outbox** |
| **Identity.Api** | ASP.NET Core Identity, issues JWTs with roles | SQL Server (EF Core) | — |
| **Notifications.Worker** | background worker, no HTTP endpoints, real emails with **MailKit** (Mailpit in Docker) | Redis (idempotency) | consumes RabbitMQ events, calls Employees with **Refit** |
| **YarpApiGateway** | reverse proxy: routes, auth, rate limiting | — | the only public API entry |
| **hr-ui** | Angular 22 (standalone, zoneless, signals) | — | calls the gateway only |

## ✨ What's inside

- **DDD + CQRS** — `Email` / `EmployeeId` value objects, rich entities with private setters, aggregate roots, domain events dispatched by an EF Core interceptor; MediatR commands / queries with a **validation** (FluentValidation) and a **logging** pipeline behavior; Mapster for DTOs.
- **Two architectures on purpose** — Clean Architecture where the rules are rich (Employees), Vertical Slice where features are independent (Leave).
- **Sync + async communication** — gRPC between Leave and LeavePolicy; RabbitMQ + MassTransit for events; Refit for REST.
- **Domain events vs integration events** — `EmployeeHired` stays inside Employees; `EmployeeCreatedIntegrationEvent` goes to other services.
- **Reliability** — transactional **Outbox** (an employee saved while RabbitMQ is down is still announced later), message retry, **idempotent consumers** (Redis `SET NX`), **Polly** retry / timeout / circuit breaker on HTTP and gRPC clients (Leave answers `503`, not `500`, when LeavePolicy is down).
- **Security** — short JWTs (15 min) + **refresh tokens** (7 days, stored hashed, rotated on every use, reuse = stolen = all of the user's tokens revoked; the Angular interceptor refreshes silently on a 401), roles (Admin / Manager / Employee / Service), secure by default (every endpoint needs a token unless marked anonymous), employees can only request their own leave, managers approve, a service account for Notifications. Passwords and keys only in `.env` / User Secrets, never in git.
- **Edge** — YARP gateway with JWT check and a fixed-window rate limiter (`429`).
- **Caching** — Redis cache-aside through a repository decorator (Scrutor), invalidated on writes.
- **Errors** — one `ProblemDetails` shape for every error (global `IExceptionHandler`), health checks on every service.
- **Observability** — OpenTelemetry → .NET Aspire dashboard: one request = one trace across 6 services.
- **Tests** — unit tests (domain + validators) and integration tests with **Testcontainers** (real SQL Server / PostgreSQL), MassTransit test harness and a fake gRPC client.
- **HR features** — employee profiles (job title, phone, birth date, salary visible only to Admin / the employee themself), recursive **org chart**, leave **balance** per type, leave counted in **working days**, month **team calendar** with holidays, admin-managed public holidays.
- **Performance reviews** — a new DDD aggregate in Employees (Draft → Submitted → Acknowledged, rules inside the entity), only the direct manager or an admin writes, drafts are invisible to the employee, a domain event becomes an integration event (outbox) and an email.
- **Employee documents** — upload contracts / IDs / certificates (PDF, PNG, JPG, 5 MB): the real type is checked from the file's first bytes (a renamed .exe is refused), files are stored under random names behind an `IFileStorage` interface (local Docker volume today, Blob/S3 tomorrow), only the admin or the employee themself can see them.
- **Payroll** — one run per month (`409` on a second try): salary from Employees, unpaid leave days from Leave, social security + income tax rates from configuration, payslip **PDF**, email to every employee.
- **Reports** — KPI tiles and charts (headcount and payroll by department, leave days per month by type, hires), color-blind-safe palette, hover tooltips, table view.
- **CI** — GitHub Actions: build, all tests, Angular build, Docker images.

## 🚀 Run it (one command)

**Requirements:** Docker Desktop.

```bash
cp .env.example .env          # then open .env and put your own passwords / key
docker compose up -d --build  # first time: a few minutes
```

| What | URL |
|---|---|
| **The app** | http://localhost:4200 — log in as `admin@hrsystem.local` with your `ADMIN_PASSWORD` |
| API gateway | http://localhost:8000 (`/api/...`, `/health/employees`, ...) |
| Aspire dashboard (traces, logs, metrics) | http://localhost:18888 |
| RabbitMQ UI | http://localhost:15672 (user `hrsystem`, password `RABBITMQ_PASSWORD`) |
| **Mailpit** (fake inbox: every email the system sends) | http://localhost:8025 |

As admin: create a department, hire employees (pick a manager), then create logins for them in
`POST /api/auth/register` and make a manager with `POST /api/auth/users/{id}/roles` (see `Identity.Api.http`).

Stop: `docker compose down` (data is kept) — reset everything: `docker compose down -v`.

## 🧪 Tests

```bash
dotnet test HrSystem.slnx     # needs Docker running (Testcontainers)
```

## 📸 Screenshots

| Employee: request a leave | Manager: dashboard |
|---|---|
| ![Leave](docs/screenshots/03-leave-request.png) | ![Dashboard](docs/screenshots/05-dashboard-manager.png) |

| Admin: employees | One request traced across 6 services |
|---|---|
| ![Employees](docs/screenshots/06-employees-admin.png) | ![Trace](docs/screenshots/07-trace.png) |

| Admin: reports | Team calendar |
|---|---|
| ![Reports](docs/screenshots/10-reports.png) | ![Calendar](docs/screenshots/09-calendar.png) |

| Admin: payroll | Org chart |
|---|---|
| ![Payroll](docs/screenshots/11-payroll.png) | ![Org chart](docs/screenshots/08-org-chart.png) |

| Employee: leave balance | Employee: profile |
|---|---|
| ![Balance](docs/screenshots/12-leave-balance.png) | ![Profile](docs/screenshots/14-profile.png) |

| Employee: performance review | Employee: documents |
|---|---|
| ![Review](docs/screenshots/16-review-employee.png) | ![Documents](docs/screenshots/17-documents.png) |

## 📁 Structure

```
src/
  BuildingBlocks/                 behaviors, exceptions, ProblemDetails handler, JWT auth setup
  BuildingBlocks.Messaging/       integration events + MassTransit setup
  BuildingBlocks.Observability/   OpenTelemetry setup
  Services/
    Employees/   Domain · Application · Infrastructure · Api
    Leave/       Leave.Api (Features/RequestLeave, ApproveLeave, ...)
    LeavePolicy/ LeavePolicy.Grpc (Protos/leavepolicy.proto)
    Attendance/  Attendance.Api
    Payroll/     Payroll.Api
    Identity/    Identity.Api
    Notifications/ Notifications.Worker
  ApiGateways/YarpApiGateway
web/hr-ui/                        Angular app (+ nginx for Docker)
tests/                            unit + integration tests
docs/                             ROADMAP.md, LEARNING.md, screenshots
```

## 🛠️ Tech stack
C# · .NET 10 · ASP.NET Core (controllers + Minimal APIs) · Carter · MediatR · FluentValidation · Mapster · EF Core ·
SQL Server · PostgreSQL · Marten · SQLite · gRPC / Protobuf · RabbitMQ · MassTransit · Refit · Polly · Redis · Scrutor · QuestPDF · MailKit · Mailpit ·
ASP.NET Core Identity · JWT · YARP · OpenTelemetry · .NET Aspire dashboard · xUnit · Testcontainers ·
Angular 22 · nginx · Docker · docker compose · GitHub Actions

## 🔮 Future ideas
Multi-tenancy (SaaS) · Kubernetes.

---

Built by **Hamza Abuqiyas** · [GitHub](https://github.com/HamzaAbuqiyas) · [Portfolio](https://hamzaabuqiyas.github.io)
