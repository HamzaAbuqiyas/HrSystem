#!/usr/bin/env bash
# BACKUP of everything HrSystem can't rebuild by itself, into backups/<timestamp>/ :
#   SQL Server  -> <db>.bak        (native BACKUP: a physical copy of the database pages, consistent, restorable as-is)
#   PostgreSQL  -> <db>.dump       (pg_dump custom format: a LOGICAL copy = the SQL to recreate tables + data)
#   SQLite      -> leavepolicy-data.tgz (the container is PAUSED ~1 s so no write lands in the middle of the copy)
#   files       -> employees-files.tgz (uploaded documents), identity-keys.tgz (reset-token keys)
#   SHA256SUMS  -> checksums: restore refuses a damaged backup.
# NOT backed up (on purpose): Redis (a cache + duplicate-message keys: rebuilt on its own) and RabbitMQ
# (messages are in flight; the outboxes keep anything not yet sent).
#
# Usage:  ./scripts/backup.sh            (keeps the newest $BACKUP_KEEP backups, default 14)
set -euo pipefail
export MSYS_NO_PATHCONV=1                       # Git Bash on Windows: don't rewrite /var/opt/... container paths
cd "$(dirname "$0")/.."

SQL_CONTAINER=${SQL_CONTAINER:-employees-db}
PG_CONTAINER=${PG_CONTAINER:-leave-db}
KEEP=${BACKUP_KEEP:-14}
SQL_PASSWORD=${SQL_PASSWORD:-$(grep '^EMPLOYEES_DB_PASSWORD=' .env | cut -d= -f2-)}

STAMP=$(date -u +%Y%m%dT%H%M%SZ)
OUT="backups/$STAMP"
mkdir -p "$OUT"
ABS_OUT=$(cd "$OUT" && (pwd -W 2>/dev/null || pwd))   # docker -v needs an absolute host path
started=$(date +%s)
log() { echo "[$(date +%H:%M:%S)] $*"; }

# The password goes in as an environment variable of the exec, never on the command line (ps / shell history).
sql() { docker exec -e SQLCMDPASSWORD="$SQL_PASSWORD" "$SQL_CONTAINER" /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -h -1 -W -Q "SET NOCOUNT ON; $1"; }
volume_of() { docker inspect -f "{{range .Mounts}}{{if eq .Destination \"$2\"}}{{.Name}}{{end}}{{end}}" "$1"; }
tar_volume() {  # $1 volume, $2 file name: a throwaway alpine container reads the volume and writes a .tgz
  docker run --rm -v "$1":/data:ro -v "$ABS_OUT":/backup alpine tar czf "/backup/$2" -C /data .
}

# ---------- SQL Server ----------
for db in $(sql "SELECT name FROM sys.databases WHERE database_id > 4 ORDER BY name" | tr -d '\r'); do
  log "SQL Server: $db"
  docker exec "$SQL_CONTAINER" mkdir -p /var/opt/mssql/backup
  # COPY_ONLY: doesn't disturb a backup chain a DBA might run separately. CHECKSUM: verify every page while reading.
  sql "BACKUP DATABASE [$db] TO DISK = N'/var/opt/mssql/backup/$db.bak' WITH COPY_ONLY, INIT, CHECKSUM" >/dev/null
  docker cp "$SQL_CONTAINER:/var/opt/mssql/backup/$db.bak" "$OUT/$db.bak" >/dev/null
  docker exec "$SQL_CONTAINER" rm -f "/var/opt/mssql/backup/$db.bak"
done

# ---------- PostgreSQL (one database per service) ----------
for db in $(docker exec "$PG_CONTAINER" psql -U postgres -At -c "SELECT datname FROM pg_database WHERE NOT datistemplate AND datname <> 'postgres' ORDER BY 1" | tr -d '\r'); do
  log "PostgreSQL: $db"
  # pg_dump reads inside ONE transaction snapshot: consistent even while the service keeps writing.
  docker exec "$PG_CONTAINER" pg_dump -U postgres -Fc "$db" > "$OUT/$db.dump"
done

# ---------- SQLite (LeavePolicy) ----------
log "SQLite: leavepolicy (paused during the copy)"
SQLITE_VOLUME=$(volume_of leavepolicy-grpc /app/data)
docker pause leavepolicy-grpc >/dev/null
trap 'docker unpause leavepolicy-grpc >/dev/null 2>&1 || true' EXIT   # unpause even if the copy fails
tar_volume "$SQLITE_VOLUME" leavepolicy-data.tgz
docker unpause leavepolicy-grpc >/dev/null
trap - EXIT

# ---------- files ----------
log "Files: uploaded documents + identity keys"
tar_volume "$(volume_of employees-api /app/files)" employees-files.tgz
tar_volume "$(volume_of identity-api /app/keys)" identity-keys.tgz

# ---------- checksums + summary ----------
(cd "$OUT" && sha256sum -- * > SHA256SUMS)
log "Done in $(( $(date +%s) - started )) s -> $OUT ($(du -sh "$OUT" | cut -f1))"

# ---------- retention: keep the newest $KEEP ----------
ls -1d backups/*/ 2>/dev/null | sort | head -n -"$KEEP" | while read -r old; do log "Deleting old backup $old"; rm -rf "$old"; done

echo "Reminder: a backup on the same disk as the data is not enough. Copy $OUT somewhere else (another machine / cloud)."
