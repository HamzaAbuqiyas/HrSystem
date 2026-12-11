# Backups and restore

> "A backup you never restored is not a backup." That's why there is a restore **drill** script, not only a backup script.

## What is saved

| Data | Where it lives | How it is backed up | Type |
|---|---|---|---|
| Employees, Identity | SQL Server (`employees-db`) | `BACKUP DATABASE … WITH COPY_ONLY, CHECKSUM` → `.bak` | physical (the database pages) |
| Leave, Attendance, Payroll, Recruitment, Expenses, Assets, Audit, Onboarding, Development, Engagement | PostgreSQL (`leave-db`, one database each) | `pg_dump -Fc` → `.dump` | logical (SQL to rebuild tables + rows) |
| Leave types, holidays, work week | SQLite file (`leavepolicy-data` volume) | container **paused** ~1 s, volume archived (db + WAL) | physical (file copy) |
| Uploaded documents | `employees-files` volume | archived → `.tgz` | files |
| Password-reset signing keys | `identity-keys` volume | archived → `.tgz` | files |

**Not saved, on purpose:** Redis (cache + "already handled this message" keys: it refills by itself; restore empties it)
and RabbitMQ (messages in flight; anything not yet sent is still in the services' outbox tables, which *are* backed up).

Every backup folder has a `SHA256SUMS` file. `restore.sh` checks it first and refuses a damaged backup.

**Physical vs logical:** a physical backup copies the storage as it is (fast, restores to the same engine/version).
A logical backup is the data as SQL (portable, readable, slower for big databases). Both are consistent: SQL Server's
BACKUP and `pg_dump` read one point in time while the services keep writing.

## Commands

```bash
./scripts/backup.sh                          # -> backups/<UTC timestamp>/  (keeps the newest 14: BACKUP_KEEP=30 to change)
./scripts/restore-test.sh                    # drill: fresh backup -> throwaway containers -> compare every table with live
./scripts/restore.sh backups/<timestamp>     # REAL restore: replaces the data (asks you to type RESTORE)
```

`restore.sh` stops the HrSystem services (the databases stay up), restores everything, empties Redis and starts the services again.

## RPO and RTO

- **RPO** (Recovery Point Objective) = how much data you can lose = the time between two backups.
  Daily backup → up to 24 h of changes lost. Want less? Back up more often, or add continuous log shipping
  (SQL Server transaction-log backups, PostgreSQL WAL archiving) — level 3.
- **RTO** (Recovery Time Objective) = how long you are down while restoring.
  Measured by the drill on the demo data: **~30 s** for 12 databases + files (it grows with the data size: run the drill again later).

## Schedule it (example: every night at 02:00, plus a weekly drill)

Linux server (`crontab -e`):

```cron
0 2 * * *  cd /opt/hrsystem && ./scripts/backup.sh >> backups/backup.log 2>&1
0 4 * * 0  cd /opt/hrsystem && ./scripts/restore-test.sh >> backups/drill.log 2>&1
```

Windows: Task Scheduler → run `"C:\Program Files\Git\bin\bash.exe" -lc "cd /c/Projects/HrSystem && ./scripts/backup.sh"`.

## The 3-2-1 rule

3 copies of the data, on 2 different kinds of storage, 1 of them **off-site**. `backups/` is on the same disk as the
databases: if that disk dies, both are gone. Copy every new backup folder somewhere else (another server, S3 / Azure Blob
with versioning), and encrypt it there: it contains personal data and salary information.

## Drill result (2026-12-11)

```
SQL Server tables match: yes
PostgreSQL tables match: yes
Files match:             yes
SQLite (LeavePolicy):    Entitlements=3 PublicHolidays=6 WeekendDays=2 | integrity: ok
Tables compared: 82 | restore time (RTO for this data size): 27s
RESTORE DRILL PASSED
```
