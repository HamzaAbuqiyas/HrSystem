# Seed data

Starting data for the databases. **No data is written in C#**: each service reads these JSON files at startup and fills a table
**only when that table is empty**, so real data is never overwritten.

| Folder | Loaded | Contains |
|---|---|---|
| `reference/` | always (empty tables only) | lists and settings every install needs: leave types, weekend days, holidays, categories, tax rates, templates, courses... |
| `demo/` | only when `Seed:Demo=true` (set in docker-compose) | a demo company: departments, employees, logins, leaves, jobs, goals... |

After the first start, everything is edited **in the app** (admin → Settings), not in these files.
In Docker the folder is mounted read-only at `/app/seed`. Locally, services find it by walking up from their project folder.
