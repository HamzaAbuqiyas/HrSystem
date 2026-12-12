# Load test: a 5,000-person company

Can HrSystem carry a company of 5,000 employees? This folder answers that with **k6** (a load-testing tool):
it creates the company, then plays two days of real use against the full Docker stack.

## The scenarios

| File | What it plays | Shape |
|---|---|---|
| `seed-company.mjs` | Hires the company through the API: 50 departments, 250 managers, 4,750 employees, 5,000 logins | one-off, ~4 min |
| `morning-rush.js` | **9:00**: everyone arrives within 5 minutes. Log in, open the dashboard, check in | up to 20 new people per second (`ramping-arrival-rate`) |
| `busy-day.js` | **Stress**: people stay logged in and keep clicking (dashboard, leaves, payslips, org chart, search, approvals) | 100, then 300, then 600 people at the same second (`ramping-vus`) |

Goals (k6 *thresholds*): fewer than 1% failed requests, and 95% of requests answered in under 1 second (**p95 < 1 s**).

## How to run it

```powershell
# 1. A separate stack ("hrload") so your own data is never touched
docker compose -p hrload --env-file .env.example -f docker-compose.yml -f tests/load/docker-compose.load.yml up -d
# 2. Create the company (writes users.json, gitignored)
$env:ADMIN_PASSWORD = '<from .env.example>'; node tests/load/seed-company.mjs
# 3. Run a scenario: a live dashboard opens on http://localhost:5665
tests/load/run-k6.ps1 -Script morning-rush.js -Name rush -Env @{ PEAK = '20' }
tests/load/run-k6.ps1 -Script busy-day.js -Name stress
# Results: tests/load/results/<Name>.html (graphs), .txt (console), .json (all numbers)
# 4. Remove the test stack and its data
docker compose -p hrload --env-file .env.example -f docker-compose.yml -f tests/load/docker-compose.load.yml down -v
```

## What we found, and what we changed (2026-12-12)

Machine: one laptop (12 CPUs, 8 GB for Docker), running all 22 containers **and** k6. Real servers would do better,
so these numbers are a floor, not a ceiling.

### Before

| Problem | Why it broke |
|---|---|
| 55% of requests failed at 9:00, 83% of logins got **429** | The rate limit was **per IP address**. A whole office behind one internet connection shared 100 requests / 10 s |
| The dashboard downloaded **all 5,000 employees** (2 MB) for every visitor | Only to find this month's birthdays |
| Approvals: **one call per employee** (5,000 calls for an admin) | The UI loaded everyone, then asked Leave about each person (the *N+1* problem) |
| Team checks in Leave / Expenses downloaded everyone | To find one manager's ~20 reports |
| Employees page and org chart: everything at once | No paging |
| Managers' dashboard: the full list of today's check-ins (1.1 MB) | Only to show *how many* |
| Leave pages took **6.5 s** at 600 users, 1% errors | `53300: too many clients`: 10 services share ONE PostgreSQL with 100 connections, each service may open 100 |

### The fixes

- **Rate limit per user** (the token's `sub`) for logged-in calls, per IP only for anonymous ones (bigger limit). Password guessing is still stopped by Identity's lockout.
- **Ask for what you show**: `GET /api/employees/celebrations` (cached 10 min), `/page` (search + paging in SQL, max 100 rows), `?managerId=` (a team), `POST /lookup` (names for given ids), `/org-chart?managerId=` (one level), `GET /api/leaves/pending` (approvals inbox in one query), `GET /api/attendance/today/count`.
- **Connection budget**: PostgreSQL `max_connections=200`; each service gets a share with `Maximum Pool Size` (170 in total). When a pool is full, a request **waits** a moment for a connection instead of failing.

### After

| | Before | After |
|---|---|---|
| **9:00 rush** (5,729 arrivals, 58,290 requests) | 55% failed | **0.00% failed**, p95 **161 ms** |
| Login p95 | blocked | 312 ms |
| Dashboard birthdays p95 | 1.01 s | 18 ms |
| Data downloaded in the rush | 157 MB in 80 s | 23 MB in 5.5 min |
| **600 users at once** (147,864 requests) | p95 3.06 s, 1.01% failed | **0.00% failed**, p95 **160 ms**, every page < 1 s |
| My leaves / leave balance p95 (at 600) | 6.2 s / 6.5 s | 115 ms / 162 ms |
| Approvals inbox p95 (at 600) | 2.41 s | 121 ms |

Screenshots of the saved k6 reports (the raw `results/` files are gitignored):

![k6 console output before and after](../../docs/screenshots/load-test/01-console-before-after.png)
![k6 report: 600 concurrent users](../../docs/screenshots/load-test/02-600-users-graphs.png)
![k6 summary: 600 concurrent users](../../docs/screenshots/load-test/03-600-users-summary.png)
![k6 report: morning rush](../../docs/screenshots/load-test/04-morning-rush-graphs.png)

### Lessons

1. **Test what the browser really does.** The biggest problem was not slow code but *how much* the UI asked for.
2. **A count is not a list.** Show a number, fetch a number.
3. **Shared limits are budgets.** One database server, ten connection pools: the sum must fit.
4. **Read the logs during a test.** Leave's CPU was low; it was *waiting* (for a connection), not working.
5. **Expected answers are not errors.** 404 "not checked in yet" and 409 "already checked in" are told to k6 (`responseCallback`), otherwise the error rate lies.

### Known limits (honest)

- The admin's "Hire" form still loads every employee for the manager picker (5,000 options). A search box would be better.
- Employee search uses `LIKE '%text%'` (no index can help). Fine at 5,000 (p95 0.8 s at 600 users); full-text search would be the next step.
- The Aspire dashboard used ~1 CPU during the tests: in production, sample traces instead of keeping all of them.
- One machine only: no test yet of two copies of a service behind a load balancer (high availability).
