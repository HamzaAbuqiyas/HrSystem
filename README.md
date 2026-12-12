# 🏢 HrSystem — HR / Employee Management as Microservices (.NET 10 + Angular)

[![CI](https://github.com/HamzaAbuqiyas/HrSystem/actions/workflows/ci.yml/badge.svg)](https://github.com/HamzaAbuqiyas/HrSystem/actions/workflows/ci.yml)

An HR system split into **15 independent .NET services** behind an API gateway, with an Angular front end.
Employee profiles and an org chart, leave requests with manager approval, leave balances counted in working days
(weekends + public holidays), a team calendar, attendance (check-in / check-out), **monthly payroll with PDF payslips**,
admin reports with charts, **recruitment** (public careers page + hiring pipeline), **expense claims** paid back through payroll,
**equipment tracking**, **onboarding / offboarding checklists**, **goals (OKRs)**, **training and certificates**, **announcements and anonymous pulse surveys**,
an **audit log** of every business event, in-app notifications and emails, login with roles. Everything runs with **one command** in Docker.

> **📈 Load-tested for a 5,000-employee company:** 5,000 logins, the 9:00 rush (5,729 arrivals in 5 minutes) and
> **600 users at the same time** (147,864 requests): **0% failed requests, 95% answered in 160 ms**.
> Proof (k6 reports + screenshots): [Load test](#-load-test-5000-employees).

It was built **one phase at a time** (see [`docs/ROADMAP.md`](docs/ROADMAP.md)), so each pattern is used where it makes sense
rather than everywhere.

![Dashboard](docs/screenshots/05-dashboard-manager.png)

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
    GW --> REC["Recruitment.Api"]
    GW --> EXP["Expenses.Api"]
    GW --> AST["Assets.Api"]
    GW --> AUD["Audit.Api"]
    GW --> ONB["Onboarding.Api"]
    GW --> DEV["Development.Api<br/>goals · training"]
    GW --> ENG["Engagement.Api<br/>news · surveys"]

    LV -->|gRPC| LP["LeavePolicy.Grpc"]
    PAY -->|"Refit (salaries)"| EMP
    PAY -->|"Refit (unpaid days)"| LV
    PAY -->|"Refit (approved claims)"| EXP
    REC -->|"Refit (hire = create employee)"| EMP

    EMP -. "EmployeeCreated (Outbox)" .-> MQ[(RabbitMQ)]
    LV -. "LeaveRequested / Approved / Rejected" .-> MQ
    PAY -. "PayslipIssued / ExpensesReimbursed (Outbox)" .-> MQ
    REC -. "CandidateApplied (Outbox)" .-> MQ
    EXP -. "ExpenseClaimDecided (Outbox)" .-> MQ
    MQ -. "EmployeeDeactivated" .-> AST
    MQ -. "EmployeeCreated / Deactivated" .-> ONB
    MQ -. "EmployeeCreated" .-> DEV
    DEV -. "TrainingAssigned" .-> MQ
    MQ -. "every event" .-> AUD
    MQ -. "ExpensesReimbursed" .-> EXP
    MQ -.-> NOT["Notifications.Worker"]
    NOT -->|Refit + service JWT| EMP
    NOT -->|login| ID

    ID --- SQL1[(SQL Server<br/>IdentityDb)]
    EMP --- SQL2[(SQL Server<br/>EmployeesDb)]
    LV --- PG1[(PostgreSQL<br/>Marten documents)]
    ATT --- PG2[(PostgreSQL<br/>attendancedb)]
    PAY --- PG3[(PostgreSQL<br/>payrolldb)]
    REC & EXP & AST & AUD & ONB & DEV & ENG --- PG4[(PostgreSQL<br/>one database each)]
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
| **Recruitment.Api** | Minimal APIs, pipeline rule in the entity (forward only, final stages) | PostgreSQL (EF Core) | anonymous careers endpoints (rate limited), Refit to Employees on "Hire", Outbox |
| **Expenses.Api** | Minimal APIs, claim life cycle Submitted → Approved/Rejected → Paid | PostgreSQL (EF Core) | read by Payroll; consumes `ExpensesReimbursed` (idempotent bulk update) |
| **Assets.Api** | Minimal APIs, assignment history (never overwritten) | PostgreSQL (EF Core) | consumes `EmployeeDeactivated` → returns the equipment automatically |
| **Audit.Api** | one **generic consumer** registered for every integration event type (reflection), one queue | PostgreSQL (`jsonb` payloads) | consumes everything; serves the audit log + the notification bell |
| **Onboarding.Api** | Minimal APIs, templates copied into per-person checklists | PostgreSQL (EF Core) | consumes `EmployeeCreated` / `EmployeeDeactivated` (idempotent by event id), publishes `ChecklistCompleted` |
| **Development.Api** | Minimal APIs: OKR goals (progress computed, never stored) + training with certificate expiry | PostgreSQL (EF Core) | consumes `EmployeeCreated` (assigns mandatory courses), publishes `TrainingAssigned` |
| **Engagement.Api** | Minimal APIs: announcements + anonymous pulse surveys (eNPS) | PostgreSQL (EF Core) | publishes `AnnouncementPublished` |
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
- **Recruitment** — public careers page (no login; only 2 anonymous gateway routes, rate limited), Kanban pipeline Applied → Screening → Interview → Offer → Hired, ratings and notes, rules in the entity (forward only, `Hired` only through "Hire"). **Hire** calls the Employees API with the admin's token: the candidate becomes an employee and gets the welcome email.
- **Expenses** — employees claim back money spent for work (90-day window, 10,000 max), a manager approves (never their own claim), the next payroll run pays approved claims **on top of net pay, untaxed**, then publishes `ExpensesReimbursed` and Expenses marks them Paid: a small saga across two services through events.
- **Assets** — equipment register with tags (LAP-0001), assign / return / repair / retire, full history. When Employees publishes `EmployeeDeactivated`, Assets returns the person's equipment by itself: nobody has to remember.
- **Audit log + notifications** — Audit.Api subscribes to **every** integration event with one generic `AuditConsumer<T>` (new events are audited with no code change), stores them append-only with a `jsonb` payload, deduplicated by event Id. Admins get a filterable timeline; every employee gets a **notification bell** with the events about them.
- **Onboarding / offboarding** — when Employees announces a hire or a departure, a checklist appears by itself (HR, IT, manager and employee tasks with due dates relative to the start date). HR edits the templates; employees tick their own tasks; a completed checklist publishes an event.
- **Goals (OKRs)** — an objective measured by 1-5 key results; progress works in both directions ("load time 3000 → 800 ms" counts going down) and is computed, never stored.
- **Training** — a course catalog, self-enrollment, manager assignment (email + bell), certificates that **expire** (states: To do, Overdue, Completed, Expires soon, Expired), a **compliance matrix** of mandatory courses per employee; every new hire gets the mandatory courses automatically.
- **Announcements + pulse surveys** — company news on the dashboard; eNPS / rating surveys that are **anonymous by design** (who answered and what was answered are two unlinked tables, no timestamps, results hidden under 3 answers).
- **Messaging fix worth knowing** — queues are named per service (`notifications-employee-created`, `onboarding-employee-created`): with one shared queue, two services became *competing consumers* and each event reached only one of them.
- **CI** — GitHub Actions: build, all tests, Angular build, Docker images.

## 🚀 Try it in 2 minutes

**Requirements:** Docker Desktop (about 8 GB of memory for Docker).

```bash
git clone https://github.com/HamzaAbuqiyas/HrSystem.git && cd HrSystem
cp .env.example .env          # example passwords: fine to try it locally (change them for anything real)
docker compose up -d --build  # first time: a few minutes
```

Open **http://localhost:4200**. A small **demo company** is already there (5 employees, 2 departments, leave requests waiting):

| Log in as | Email | Password | Try this |
|---|---|---|---|
| **Admin (HR)** | `admin@hrsystem.local` | `ChangeMe_Admin1!` (from `.env.example`) | hire an employee, run payroll, reports, settings |
| **Manager** | `manager@hrsystem.local` | `Demo#2026` | approve the 2 waiting leave requests, see the team calendar |
| **Employee** | `employee@hrsystem.local` | `Demo#2026` | check in, request a leave, see your balance and payslips |

Then open **http://localhost:8025** (Mailpit) to see the emails the system sent, and **http://localhost:18888** (Aspire)
to follow one request as a trace across the services.

The demo data comes from [`seed/demo`](seed/demo) and is loaded **only into an empty system**. `SEED_DEMO=false` in `.env`
starts a clean company instead; the production setup never loads it.

### Everything that runs

| What | URL |
|---|---|
| **The app** | http://localhost:4200 — log in with the accounts above |
| Public careers page (no login) | http://localhost:4200/careers |
| API gateway | http://localhost:8000 (`/api/...`, `/health/employees`, ...) |
| Aspire dashboard (traces, logs, metrics) | http://localhost:18888 |
| RabbitMQ UI | http://localhost:15672 (user `hrsystem`, password `RABBITMQ_PASSWORD`) |
| **Mailpit** (fake inbox: every email the system sends) | http://localhost:8025 |

Your own people: as admin, hire employees (pick a manager), then create their logins with
`POST /api/auth/register` and make a manager with `POST /api/auth/users/{id}/roles` (see `Identity.Api.http`).

Stop: `docker compose down` (data is kept) — reset everything: `docker compose down -v`.

### Production-style run (HTTPS)

```bash
./scripts/make-dev-cert.sh                                               # once: self-signed cert for localhost in ./certs
docker compose -f docker-compose.yml -f docker-compose.prod.yml up -d --build
```

Open **https://localhost** (the browser warns about the self-signed certificate; on a server, put a real one in `certs/`).
`docker-compose.prod.yml` layers on top of the normal file:

- every .NET service runs as **Production** (no OpenAPI page, no exception details in error responses)
- **one public door**: nginx on 80/443 terminates TLS, redirects HTTP → HTTPS, adds **HSTS** and security headers
  (Content-Security-Policy, X-Frame-Options, nosniff, Referrer-Policy, Permissions-Policy)
- databases, RabbitMQ, Redis, the gateway, the dashboard and Mailpit have **no host port**
- real email: set `SMTP_HOST`, `SMTP_PORT`, `SMTP_USE_TLS`, `SMTP_USERNAME`, `SMTP_PASSWORD`, `PUBLIC_URL` in `.env`

### Backups

`./scripts/backup.sh` (all databases + files), `./scripts/restore-test.sh` (restore drill into throwaway containers),
`./scripts/restore.sh backups/<timestamp>`. RPO/RTO, scheduling and the 3-2-1 rule: [docs/BACKUP.md](docs/BACKUP.md).

## 🧪 Tests

```bash
dotnet test HrSystem.slnx     # 146 tests; needs Docker running (Testcontainers)
```

| Level | What | Where |
|---|---|---|
| Unit | domain rules, validators, calculators (no database) | `*.UnitTests` |
| Integration | the real API in memory + a real database (Testcontainers), test JWTs, MassTransit test harness: rules, permissions, outbox, consumers, reference data, login / refresh-token rotation / password reset (Identity), demo seeding | `*.IntegrationTests` |
| End-to-end | the whole stack in Docker, 23 pages in a real browser (Playwright) | `tests/e2e` — runs in CI |
| Load | a 5,000-person company: the 9:00 rush and 600 users at once (k6). **0% errors, p95 160 ms** after the fixes it found | [`tests/load`](tests/load/README.md), [results](#-load-test-5000-employees) |

Browser smoke test locally (stack running): `cd tests/e2e && npm ci && npx playwright install chromium && ADMIN_PASSWORD=... node smoke.mjs`

## 📈 Load test (5,000 employees)

A script hires a whole company through the API (50 departments, 250 managers, 4,750 employees, **5,000 logins**),
then [k6](https://k6.io) plays a real working day against the full Docker stack. Goal: **< 1% failed requests and p95 < 1 s**.

| Scenario | Before the fixes | After |
|---|---|---|
| **9:00 rush**: everyone logs in, opens the dashboard, checks in (5,729 arrivals, 58,290 requests) | stopped at 47%, timeouts, 55% failed | **0.00% failed**, p95 **161 ms** |
| **600 users at the same time**, clicking 16 different pages (147,864 requests) | p95 3.06 s, Leave pages 6.5 s | **0.00% failed**, p95 **160 ms**, every page < 1 s |

**k6's console output, before and after** (copied from the saved run files):

![k6 console output before and after](docs/screenshots/load-test/01-console-before-after.png)

**600 users at once**: users ramp 100 → 300 → 600, requests reach ~750/s, and the failed-request line stays at 0:

![k6 report: 600 concurrent users](docs/screenshots/load-test/02-600-users-graphs.png)

![k6 summary: 147.9k requests, 0.0% failed, 600 max users](docs/screenshots/load-test/03-600-users-summary.png)

**9:00 rush**: steady ~200 requests/s for 5 minutes, p95 between 100 and 200 ms:

![k6 report: morning rush](docs/screenshots/load-test/04-morning-rush-graphs.png)

Measured on **one laptop** (12 CPUs, 8 GB for Docker) running all 22 containers **and** k6, so the numbers are a floor.
What the test found and fixed (per-IP rate limit, "download all 5,000 employees", N+1 calls, too many database connections),
how to run it and the known limits: [`tests/load/README.md`](tests/load/README.md).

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

| Employee: performance review | Admin: profile + documents |
|---|---|
| ![Review](docs/screenshots/16-review-employee.png) | ![Documents](docs/screenshots/17-documents.png) |

| Manager: recruitment pipeline | Public careers page |
|---|---|
| ![Recruitment](docs/screenshots/18-recruitment.png) | ![Careers](docs/screenshots/19-careers.png) |

| Employee: expenses | Admin: equipment |
|---|---|
| ![Expenses](docs/screenshots/20-expenses.png) | ![Assets](docs/screenshots/21-assets.png) |

| Employee: goals (OKRs) | Employee: training |
|---|---|
| ![Goals](docs/screenshots/24-goals.png) | ![Training](docs/screenshots/25-training.png) |

| Admin: training compliance | Admin: onboarding / offboarding |
|---|---|
| ![Compliance](docs/screenshots/26-compliance.png) | ![Onboarding](docs/screenshots/27-onboarding.png) |

| Pulse survey (anonymous) | Announcements |
|---|---|
| ![Surveys](docs/screenshots/28-surveys.png) | ![Announcements](docs/screenshots/29-announcements.png) |

| Admin: audit log | Notification bell |
|---|---|
| ![Audit](docs/screenshots/22-audit.png) | ![Notifications](docs/screenshots/23-notifications.png) |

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
    Recruitment/ Recruitment.Api
    Expenses/    Expenses.Api
    Assets/      Assets.Api
    Audit/       Audit.Api
    Onboarding/  Onboarding.Api
    Development/ Development.Api
    Engagement/  Engagement.Api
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
Benefits enrollment · shift scheduling + overtime · HR helpdesk tickets · e-signatures · succession planning · multi-tenancy (SaaS) · Kubernetes.

---

Built by **Hamza Abuqiyas** · [GitHub](https://github.com/HamzaAbuqiyas) · [Portfolio](https://hamzaabuqiyas.github.io)
