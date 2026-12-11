#!/usr/bin/env bash
# RESTORE a backup made by backup.sh. This REPLACES the current data.
#
# Usage:  ./scripts/restore.sh backups/<timestamp>          (asks you to type RESTORE)
#         ./scripts/restore.sh backups/<timestamp> --yes    (no question: scripts / the restore drill)
#
# The targets can be changed with environment variables (restore-test.sh uses this to restore into THROWAWAY containers):
#   SQL_CONTAINER, PG_CONTAINER, SQL_PASSWORD, RESTORE_VOLUME_PREFIX (restore files into "<prefix><name>" volumes),
#   STOP_SERVICES=0 (don't stop/start the HrSystem services).
set -euo pipefail
export MSYS_NO_PATHCONV=1
cd "$(dirname "$0")/.."

DIR=${1:?Usage: restore.sh backups/<timestamp> [--yes]}
DIR=${DIR%/}
SQL_CONTAINER=${SQL_CONTAINER:-employees-db}
PG_CONTAINER=${PG_CONTAINER:-leave-db}
SQL_PASSWORD=${SQL_PASSWORD:-$(grep '^EMPLOYEES_DB_PASSWORD=' .env | cut -d= -f2-)}
STOP_SERVICES=${STOP_SERVICES:-1}
APP_SERVICES="yarp-gateway hr-ui employees-api identity-api leave-api leavepolicy-grpc attendance-api payroll-api recruitment-api expenses-api assets-api audit-api onboarding-api development-api engagement-api notifications-worker"
log() { echo "[$(date +%H:%M:%S)] $*"; }
sql() { docker exec -e SQLCMDPASSWORD="$SQL_PASSWORD" "$SQL_CONTAINER" /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -h -1 -W -Q "SET NOCOUNT ON; $1"; }

# 1. Is the backup complete and undamaged? (Checked BEFORE touching anything.)
[ -f "$DIR/SHA256SUMS" ] || { echo "No SHA256SUMS in $DIR: not a backup folder." >&2; exit 1; }
(cd "$DIR" && sha256sum --quiet -c SHA256SUMS) || { echo "Checksum mismatch: the backup is damaged. Nothing was changed." >&2; exit 1; }
log "Backup $DIR verified"

# 2. Last chance to stop.
if [ "${2:-}" != "--yes" ]; then
  echo "This REPLACES all HrSystem data in '$SQL_CONTAINER', '$PG_CONTAINER' and the file volumes with the backup $DIR."
  read -r -p "Type RESTORE to continue: " answer
  [ "$answer" = "RESTORE" ] || { echo "Cancelled."; exit 1; }
fi
started=$(date +%s)
ABS_DIR=$(cd "$DIR" && (pwd -W 2>/dev/null || pwd))

volume_for() {  # backup file name -> target volume
  local name=$1 container path
  if [ -n "${RESTORE_VOLUME_PREFIX:-}" ]; then echo "${RESTORE_VOLUME_PREFIX}${name}"; return; fi
  case $name in
    employees-files) container=employees-api; path=/app/files ;;
    leavepolicy-data) container=leavepolicy-grpc; path=/app/data ;;
    identity-keys) container=identity-api; path=/app/keys ;;
  esac
  docker inspect -f "{{range .Mounts}}{{if eq .Destination \"$path\"}}{{.Name}}{{end}}{{end}}" "$container"
}

# 3. Stop the services: nobody may write while the data is being replaced. The databases keep running.
if [ "$STOP_SERVICES" = "1" ]; then
  log "Stopping the HrSystem services"
  docker compose stop $APP_SERVICES >/dev/null 2>&1
fi

# 4. SQL Server: RESTORE ... WITH REPLACE (single-user first, to kick out any leftover connection).
for bak in "$DIR"/*.bak; do
  [ -e "$bak" ] || continue
  db=$(basename "$bak" .bak)
  log "SQL Server: $db"
  docker exec "$SQL_CONTAINER" mkdir -p /var/opt/mssql/backup
  docker cp "$bak" "$SQL_CONTAINER:/var/opt/mssql/backup/$db.bak" >/dev/null
  sql "IF DB_ID(N'$db') IS NOT NULL ALTER DATABASE [$db] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
       RESTORE DATABASE [$db] FROM DISK = N'/var/opt/mssql/backup/$db.bak' WITH REPLACE, CHECKSUM;
       ALTER DATABASE [$db] SET MULTI_USER;" >/dev/null
  docker exec "$SQL_CONTAINER" rm -f "/var/opt/mssql/backup/$db.bak"
done

# 5. PostgreSQL: drop + recreate each database, then replay the dump.
for dump in "$DIR"/*.dump; do
  [ -e "$dump" ] || continue
  db=$(basename "$dump" .dump)
  log "PostgreSQL: $db"
  docker exec "$PG_CONTAINER" dropdb -U postgres --if-exists --force "$db" 2>/dev/null
  docker exec "$PG_CONTAINER" createdb -U postgres "$db"
  docker exec -i "$PG_CONTAINER" pg_restore -U postgres -d "$db" --no-owner --exit-on-error < "$dump"
done

# 6. Volumes (SQLite file + uploaded documents + keys): empty the volume, unpack the archive.
for archive in "$DIR"/*.tgz; do
  [ -e "$archive" ] || continue
  name=$(basename "$archive" .tgz)
  volume=$(volume_for "$name")
  log "Files: $name -> volume $volume"
  docker run --rm -v "$volume":/data -v "$ABS_DIR":/backup:ro alpine \
    sh -c "find /data -mindepth 1 -delete && tar xzf /backup/$name.tgz -C /data"
done

# 7. Start again. The Redis cache still holds data from BEFORE the restore: empty it, or users see stale values.
if [ "$STOP_SERVICES" = "1" ]; then
  log "Emptying the Redis cache and starting the services"
  docker exec redis redis-cli FLUSHALL >/dev/null
  docker compose start $APP_SERVICES >/dev/null 2>&1
fi
log "Restore finished in $(( $(date +%s) - started )) s"
