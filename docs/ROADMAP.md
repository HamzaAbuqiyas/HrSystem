# HrSystem Roadmap

Each phase introduces a small number of new concepts. Finish (and understand) a phase before starting the next.

## Part A — Core services

### Phase 1 — Employees Service foundation ✅ DONE
Build: Employee + Department, CRUD, soft delete, ManagerId self-reference.
Learn: Clean Architecture layers, EF Core code-first, migrations, entity configurations, SQL Server.

### Phase 2 — DDD + CQRS in Employees ✅ DONE
Done: all Departments + Employees features on MediatR (commands/queries, one folder per feature),
FluentValidation validators + ValidationBehavior + ValidationExceptionHandler (400),
`Email` + `EmployeeId` value objects, rich entities (private setters + methods), AggregateRoot,
domain events (`EmployeeHired`, `EmployeeDeactivated`, recorded only), Mapster for DTO mapping.
Build: refactor Employees into proper domain model and commands/queries.
Learn: Tactical DDD (Entities, Value Objects e.g. `Email`/`EmployeeId`, Aggregates, Aggregate Roots),
domain events, CQRS with MediatR, FluentValidation, validation pipeline behavior, Mapster.

### Phase 3 — Cross-cutting concerns ✅ DONE
Done: src/BuildingBlocks (ValidationBehavior moved here, LoggingBehavior, global CustomExceptionHandler,
NotFound/BadRequest exceptions), Employees DomainExceptionHandler (400), one error shape for all 400s,
/health on Employees (EF Core check) and Leave (PostgreSQL check).
Build: shared BuildingBlocks project.
Learn: logging pipeline behavior, global exception handling (ProblemDetails), health checks.

### Phase 4 — Leave Service (Vertical Slice) ✅ DONE
Done: 6 slices (Request, History, Get by Id, Approve, Reject, Cancel), Minimal APIs + Carter, Marten on PostgreSQL.
Build: request leave, list my leaves, approve/reject leave.
Learn: Vertical Slice Architecture with feature folders, Minimal APIs, Carter,
Marten as a document DB on PostgreSQL. Compare consciously with Clean Architecture in Employees.

### Phase 5 — Docker ✅ DONE
Done: multi-stage Dockerfiles (Employees, Leave), .dockerignore, docker-compose with SQL Server + PostgreSQL,
passwords in .env (gitignored), healthchecks + depends_on, EF migrations on startup (Docker only).
Build: Dockerfile per service, docker-compose with SQL Server + PostgreSQL.
Learn: images vs containers, multi-container setup, networks, environment variable overrides,
auto-migrating the database on startup.

## Part B — Communication

### Phase 6 — gRPC (sync) ✅ DONE
Done: LeavePolicy.Grpc (leavepolicy.proto, EF Core + SQLite, seeded days per leave type: Annual 21, Sick 14, Unpaid 30).
Leave calls GetEntitlement before accepting a request (used + requested days must fit). Docker: HTTP/2 on 8080.
Simplified: entitlement is per leave type (Employees has no "employee type" yet).
Build: LeavePolicy gRPC server (leave entitlement per employee type, EF Core + SQLite).
Leave Service calls it to check remaining days before accepting a request.
Learn: Protobuf contracts, gRPC server/client, when gRPC beats REST.

### Phase 7 — RabbitMQ + MassTransit (async)
Build: BuildingBlocks.Messaging with integration events (`LeaveApproved`, `EmployeeCreated`, ...).
Leave publishes `LeaveApproved`; Employees publishes `EmployeeCreated`.
Learn: publish/subscribe, topic exchange, MassTransit abstraction, domain events vs integration events.

### Phase 8 — Notifications Service
Build: worker that consumes events and "sends" notifications (log/email stub).
Fetches employee email from Employees REST API using Refit.
Learn: consumers, Refit + HttpClientFactory, a service nobody calls directly.

### Phase 9 — Attendance Service + Redis ✅ DONE
Done: Attendance.Api (Minimal APIs, EF Core + PostgreSQL attendancedb), check-in / check-out / today / history,
CachedAttendanceRepository decorator (Scrutor Decorate) doing cache-aside in Redis + invalidation on writes.
Build: check-in / check-out, today's attendance.
Learn: Redis distributed cache, Cache-aside, Proxy and Decorator patterns (cached repository decorator).

## Part C — Security and edge

### Phase 10 — Identity Service ✅ DONE
Done: Identity.Api (ASP.NET Core Identity + EF Core, IdentityDb), login -> JWT (sub, email, role, employee_id),
seeded roles + admin + "notifications" service account (passwords from .env), admin-only register / assign role.
BuildingBlocks.Auth: shared AddJwtAuthentication, secure-by-default fallback policy, AdminOnly / ManagerOrAdmin.
Employees writes = Admin, approve/reject = Manager/Admin, employees can only request their own leave.
Notifications gets a service token through a DelegatingHandler.
Build: register/login, JWT with roles (Admin / Manager / Employee), protect all services.
Learn: authentication vs authorization, JWT structure, role/policy-based authorization.

### Phase 11 — YARP API Gateway ✅ DONE
Done: src/ApiGateways/YarpApiGateway on http://localhost:8000 (the only exposed API port in Docker).
Routes /api/auth, employees, departments, leaves, attendance -> 4 clusters; /health/{service} with a PathSet transform;
JWT checked at the gateway (anonymous only for /api/auth); FixedWindow rate limit 100 req / 10 s per IP -> 429.
Build: single entry point for all services.
Learn: gateway routing pattern, routes/clusters/transforms/destinations,
rate limiting with FixedWindowLimiter, auth at the gateway.

## Part D — Reliability and observability

### Phase 12 — Resilience and consistency ✅ DONE
Done: Polly via AddStandardResilienceHandler on the gRPC client (Leave -> 503 when LeavePolicy stays down) and the
Refit clients (Notifications). MassTransit EF Core Outbox in Employees (tested: employee saved while RabbitMQ was down,
event delivered when it came back). Message retry (1s, 3s, 5s) for all consumers. Idempotent consumers in
Notifications: a consume filter + Redis SET NX on the event Id (tested: same event twice -> one email).
Note: Leave (Marten) got its own outbox in Phase 18.
Learn: Polly (retry, timeout, circuit breaker) on HTTP/gRPC calls, Outbox pattern with MassTransit + EF Core,
idempotent consumers (handle duplicate messages).

### Phase 13 — Observability ✅ DONE
Done: BuildingBlocks.Observability (AddObservability: OpenTelemetry traces + metrics + structured logs, OTLP exporter),
used by all 7 services. .NET Aspire dashboard container on http://localhost:18888.
Tested: one leave request = one trace across gateway, leave, leavepolicy (gRPC), RabbitMQ, notifications, identity, employees.
Learn: structured logging, OpenTelemetry distributed tracing, .NET Aspire dashboard.

## Part E — Portfolio finish

### Phase 14 — Tests ✅ DONE
Done: xUnit v3. Employees.UnitTests (23: Email, Employee, Department, validator). Employees.IntegrationTests (6) and
Leave.IntegrationTests (5): WebApplicationFactory + Testcontainers (SQL Server / PostgreSQL), test JWTs,
MassTransit test harness instead of RabbitMQ, a fake gRPC client for LeavePolicy. Run: dotnet test HrSystem.slnx
Unit tests for Domain/Application, integration tests for key endpoints (Testcontainers).

### Phase 15 — Angular frontend ✅ DONE
Done: web/hr-ui (Angular 22, standalone + zoneless + signals, lazy routes): login, dashboard (check-in/out, leave stats),
employees (admin: hire, new department, deactivate), leave (request + history + cancel), manager approvals.
JWT interceptor + guards. Dev: ng serve proxies /api to the gateway. Docker: nginx on http://localhost:4200 proxies /api.
Tested end to end in a headless browser (employee requests -> manager approves -> emails sent).
Login, dashboard, employees list, request leave, manager approval screen. Calls the gateway only.

### Phase 16 — CI and presentation ✅ DONE
Done: .github/workflows/ci.yml (build + all tests incl. Testcontainers, Angular build, docker compose build),
README with a mermaid architecture diagram, service table, screenshots (docs/screenshots), one-command run.
Not done (optional): a live deployment.
GitHub Actions (build + tests on every push), README with architecture diagram,
screenshots, "how to run" with one command. Optional: deploy for a live link.

## Extra features (after phase 16, 2026-12-11)
Employee profile + org chart; leave balance, working days, public holidays, team calendar;
Payroll.Api (monthly runs, payslips, QuestPDF, outbox + email); admin reports with charts.
Then: real emails (MailKit + Mailpit), refresh tokens (rotation + reuse detection), performance reviews (DDD aggregate), employee documents (file upload + IFileStorage).
Then (2026-12-11): UI redesign (sidebar shell, icons, design tokens); 4 new services: Recruitment.Api (careers page + pipeline, hire -> Employees API),
Expenses.Api (claims -> manager approval -> paid by Payroll, ExpensesReimbursed event), Assets.Api (equipment, auto-return on EmployeeDeactivated),
Audit.Api (generic consumer for every integration event, audit log + notification bell).
Then: Onboarding.Api (checklists from EmployeeCreated/Deactivated), Development.Api (OKR goals + training/certificates, mandatory courses
for new hires), Engagement.Api (announcements + anonymous eNPS surveys). Fix: RabbitMQ queues prefixed per service (were competing consumers).

Then: reference data in the database (Lookups + Settings tables, admin endpoints), starting data from JSON files in seed/ (only into empty tables).
Angular reorganized into features/, layout/shell and shared/ components (page-header, stat-card, alerts).

## Part F — Pilot-ready (level 2: a small company could use it)
Goal: honest "a small team could run on this". One concept per phase.

### Phase 17 — Startup resilience ✅ DONE
Done: BuildingBlocks.Data.MigrateWithRetryAsync (exponential backoff, 10 attempts) in all 12 services; restart: unless-stopped on all containers.
Tested: SQL Server restarted together with Employees + Identity -> "not ready" twice, ready on attempt 3 (was a crash).
Build: services wait for their database (retry with backoff) instead of crashing when it starts slowly.
Learn: transient faults at startup, EF Core execution strategies, container restart policies.

### Phase 18 — Business-rule fixes ✅ DONE
Done: BuildingBlocks.Http (shared ForwardTokenHandler + IEmployeeDirectory/TeamAccess): managers decide and list only their direct reports' leaves and expense claims (admins: all; nobody: themselves).
Leave outbox on Marten: OutboxMessage documents saved with the leave, OutboxPublisher (BackgroundService) sends them every 2 s.
Tested live: RabbitMQ down -> leave request 201, message stored; RabbitMQ back -> sent once, audit entry. Bug found + fixed: UTC DateTime in a Marten query failed the save -> re-sent every 2 s (idempotent consumers absorbed it).
Build: managers approve only their own team's expense claims; Leave gets an outbox (events saved with the leave in one Marten transaction).
Learn: authorization on data (resource-based), the outbox pattern without MassTransit.

### Phase 19 — Admin Settings page ✅ DONE
Done: features/admin/settings (admin only, nav "Settings"): 3 tabs. Leave (types: days, paid, offered; add type; work week), Lists (6 lookup kinds from 6 services: add, switch off/on), Rules (settings of 4 services, Min/Max checked by the API). First component with its own CSS file.
Tested in a browser: switch off/on, out-of-range value -> error shown, save + restore.
Build: Angular page to edit leave types, work week, lists and rules (uses the reference-data endpoints).
Learn: building admin UIs on generic APIs.

### Phase 20 — Password reset ✅ DONE
Done: POST /api/auth/forgot-password (always 202, same body + same speed: a Channel queue + PasswordResetMailer BackgroundService) and /reset-password
(Identity token, Base64Url in the link, 1 hour, one-time via the security stamp; unknown email = bad token = same 400; on success: unlock + revoke all refresh tokens).
New BuildingBlocks.Email (MailKit sender moved from Notifications) so the token never goes through RabbitMQ / the audit log. UI: "Forgot password?" + 2 public pages; the token is removed from the address bar.
Tested: API + browser + Mailpit (enumeration, weak password, reuse, old refresh token -> 401). Known limit: data-protection keys live in the container, so a rebuilt Identity invalidates open links.
Build: forgot password -> email with a one-time link -> set a new password (ASP.NET Core Identity tokens), no user enumeration.
Learn: token-based flows, secure password reset.

### Phase 21 — Production configuration ✅ DONE
Done: docker-compose.prod.yml (override: Production env for 15 services, ports !reset except nginx 80/443, SMTP from .env), scripts/make-dev-cert.sh (self-signed, certs/ gitignored).
nginx: prod.conf (TLS 1.2/1.3, HTTP->HTTPS 301, HSTS, cache for hashed bundles) + security-headers.conf (CSP, X-Frame-Options, nosniff, Referrer-Policy, Permissions-Policy; also in dev).
Fixes: gateway UseForwardedHeaders (real client IP for the rate limit; trusted only from private networks), Identity data-protection keys on a volume, Angular inlineCritical off (its inline script broke the CSP).
Tested: redirect, headers, closed ports, all pages over HTTPS with no CSP error, reset link still valid after recreating Identity.
Build: docker-compose.prod.yml (Production environment, HTTPS on the UI/gateway, HSTS, security headers, no dev ports).
Learn: environments, TLS termination, security headers.

### Phase 22 — Backups and restore ✅ DONE
Done: scripts/backup.sh (SQL Server BACKUP COPY_ONLY+CHECKSUM, pg_dump -Fc per database, SQLite volume copied while the container is paused, file volumes as .tgz, SHA256SUMS, keep 14),
scripts/restore.sh (checksums first, type RESTORE, stop services, restore, empty Redis, start), scripts/restore-test.sh (drill into throwaway containers, compares 82 tables + files + SQLite integrity). docs/BACKUP.md (RPO/RTO, cron, 3-2-1).
Drill passed: everything matches, restore 27 s.
Build: backup + restore scripts for SQL Server, PostgreSQL, SQLite and uploaded files; documented restore test.
Learn: RPO/RTO, logical vs physical backups, "a backup you never restored is not a backup".

### Phase 23 — Test coverage for the newer services ✅ DONE
Done: tests/Common (TestJwt, FakeEmployeeDirectory, PostgresApiFactory, Eventually) linked into 3 new projects: Expenses (16: policy from reference data, team-only decisions, outbox, Payroll consumer idempotent; ReferenceData endpoints: seed, switch off, Min/Max, admin only),
Assets (6: tags, assign/return history, auto-return on EmployeeDeactivated) and Onboarding (6: checklist from templates, duplicate event, task permissions, completion event). 115 tests in total.
Bug found by a test + fixed: an admin-added short asset type ("TV") crashed tag creation (500). Flaky-test lesson: poll for the RESULT instead of the harness's inactivity-based waiting.
tests/e2e: Playwright smoke test (3 public + 20 app pages, fails on JS/console errors and failed API calls) + CI job (compose up, wait for health, smoke, logs + screenshots on failure). Rehearsed locally on a fresh stack with .env.example: passed.
Build: unit + integration tests for Expenses, Assets, Onboarding, reference data; browser smoke test in CI.
Learn: what to test where (unit vs integration vs end-to-end).

## Future ideas (README only)
Level 3 (real customers): country tax rules, SSO + MFA, encryption at rest, high availability, alerting, multi-tenancy (SaaS), Kubernetes.
