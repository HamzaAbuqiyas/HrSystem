# Seed data

Starting data for the databases. **No data is written in C#**: each service reads these JSON files at startup and fills a table
**only when that table is empty**, so real data is never overwritten.

| Folder | Loaded | Contains |
|---|---|---|
| `reference/` | always (empty tables only) | lists and settings every install needs: leave types, weekend days, holidays, categories, tax rates, templates, courses... |
| `demo/` | only when `Seed:Demo=true` (docker-compose: on; `docker-compose.prod.yml`: off) and only into an empty system | a demo company: 2 departments, 5 employees (Employees), a manager + an employee login with the public password `Demo#2026` (Identity), 3 leaves (Leave). Fixed Ids link the files |

After the first start, everything is edited **in the app** (admin → Settings), not in these files.
In Docker the folder is mounted read-only at `/app/seed`. Locally, services find it by walking up from their project folder.
