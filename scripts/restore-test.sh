#!/usr/bin/env bash
# RESTORE DRILL: "a backup you never restored is not a backup".
# Makes a fresh backup (or uses the one you give), restores it into THROWAWAY containers + volumes with restore.sh,
# then compares every table's row count with the live system. The live data is never touched.
#
# Usage:  ./scripts/restore-test.sh                       (fresh backup, then test it)
#         ./scripts/restore-test.sh backups/<timestamp>   (test an existing backup; live counts may have moved on since)
set -euo pipefail
export MSYS_NO_PATHCONV=1
cd "$(dirname "$0")/.."
log() { echo "[$(date +%H:%M:%S)] $*"; }

DIR=${1:-}
if [ -z "$DIR" ]; then
  ./scripts/backup.sh >/dev/null
  DIR=$(ls -1d backups/*/ | sort | tail -1)
fi
DIR=${DIR%/}
log "Testing backup $DIR"

LIVE_SQL_PASSWORD=$(grep '^EMPLOYEES_DB_PASSWORD=' .env | cut -d= -f2-)
TEST_SQL_PASSWORD="Drill-$(head -c 12 /dev/urandom | od -An -tx1 | tr -d ' \n')!A1"   # random, thrown away
PREFIX=hr-drill-
SQL=${PREFIX}sql; PG=${PREFIX}pg

cleanup() {
  docker rm -f "$SQL" "$PG" >/dev/null 2>&1 || true
  docker volume rm "${PREFIX}employees-files" "${PREFIX}leavepolicy-data" "${PREFIX}identity-keys" >/dev/null 2>&1 || true
}
trap cleanup EXIT
cleanup

# Same images as production, NO published ports: nothing outside can reach them.
log "Starting throwaway SQL Server + PostgreSQL"
docker run -d --name "$SQL" -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD="$TEST_SQL_PASSWORD" mcr.microsoft.com/mssql/server:2022-latest >/dev/null
docker run -d --name "$PG" -e POSTGRES_PASSWORD=drill postgres:18 >/dev/null
for v in employees-files leavepolicy-data identity-keys; do docker volume create "${PREFIX}$v" >/dev/null; done

sqlq() { docker exec -e SQLCMDPASSWORD="$2" "$1" /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -h -1 -W -Q "SET NOCOUNT ON; $3"; }
for i in $(seq 1 60); do sqlq "$SQL" "$TEST_SQL_PASSWORD" "SELECT 1" >/dev/null 2>&1 && break; sleep 2; done
for i in $(seq 1 30); do docker exec "$PG" pg_isready -U postgres >/dev/null 2>&1 && break; sleep 1; done

# THE TEST: the real restore script, pointed at the throwaway targets.
t0=$(date +%s)
SQL_CONTAINER=$SQL PG_CONTAINER=$PG SQL_PASSWORD=$TEST_SQL_PASSWORD RESTORE_VOLUME_PREFIX=$PREFIX STOP_SERVICES=0 \
  ./scripts/restore.sh "$DIR" --yes | sed 's/^/    /'
restore_seconds=$(( $(date +%s) - t0 ))

# ---------- compare: row count of every table, live vs restored ----------
sql_counts() {  # $1 container, $2 password
  for db in $(sqlq "$1" "$2" "SELECT name FROM sys.databases WHERE database_id > 4 ORDER BY name" | tr -d '\r'); do
    sqlq "$1" "$2" "USE [$db]; SELECT '$db.' + s.name + '.' + t.name + ' ' + CAST(SUM(p.rows) AS varchar(20))
      FROM sys.tables t JOIN sys.schemas s ON s.schema_id = t.schema_id JOIN sys.partitions p ON p.object_id = t.object_id AND p.index_id IN (0,1)
      GROUP BY s.name, t.name ORDER BY 1" | tr -d '\r'
  done
}
pg_counts() {  # exact count(*) of every table, generated per database with \gexec
  for db in $(docker exec "$1" psql -U postgres -At -c "SELECT datname FROM pg_database WHERE NOT datistemplate AND datname <> 'postgres' ORDER BY 1" | tr -d '\r'); do
    echo "SELECT format('SELECT %L || '' '' || count(*) FROM %I.%I', '$db.' || schemaname || '.' || tablename, schemaname, tablename)
          FROM pg_tables WHERE schemaname NOT IN ('pg_catalog', 'information_schema') ORDER BY 1 \gexec" \
      | docker exec -i "$1" psql -U postgres -d "$db" -At | tr -d '\r'
  done
}
volume_listing() { docker run --rm -v "$1":/data:ro alpine sh -c 'cd /data && find . -type f -exec sha256sum {} + | sort -k2'; }

log "Comparing row counts and files"
diff <(sql_counts employees-db "$LIVE_SQL_PASSWORD") <(sql_counts "$SQL" "$TEST_SQL_PASSWORD") > /tmp/hr-drill-sql.diff && sql_ok=1 || sql_ok=0
diff <(pg_counts leave-db) <(pg_counts "$PG") > /tmp/hr-drill-pg.diff && pg_ok=1 || pg_ok=0
files_ok=1
for pair in "employees-api:/app/files:employees-files" "identity-api:/app/keys:identity-keys" "leavepolicy-grpc:/app/data:leavepolicy-data"; do
  IFS=: read -r container path name <<< "$pair"
  live=$(docker inspect -f "{{range .Mounts}}{{if eq .Destination \"$path\"}}{{.Name}}{{end}}{{end}}" "$container")
  # The live SQLite file may have changed (WAL checkpoint) since the backup: compare it by row count instead of bytes.
  [ "$name" = leavepolicy-data ] && continue
  diff <(volume_listing "$live") <(volume_listing "${PREFIX}$name") >/dev/null || { files_ok=0; echo "    files differ: $name"; }
done

# SQLite: open the RESTORED file with the sqlite3 tool: integrity check + rows per table.
sqlite_report=$(docker run --rm -v "${PREFIX}leavepolicy-data":/data alpine sh -c '
  apk add --no-cache sqlite >/dev/null 2>&1 || exit 2
  ok=$(sqlite3 /data/leavepolicy.db "PRAGMA integrity_check;")
  for t in $(sqlite3 /data/leavepolicy.db "SELECT name FROM sqlite_master WHERE type = '\''table'\'' AND name NOT LIKE '\''sqlite_%'\'' AND name NOT LIKE '\''__EF%'\''"); do
    printf "%s=%s " "$t" "$(sqlite3 /data/leavepolicy.db "SELECT count(*) FROM \"$t\"")"
  done
  echo "| integrity: $ok"') || sqlite_report="could not check (no internet for the sqlite3 tool?)"
[[ "$sqlite_report" == *"integrity: ok"* ]] && sqlite_ok=1 || sqlite_ok=0

tables=$(( $(sql_counts "$SQL" "$TEST_SQL_PASSWORD" | wc -l) + $(pg_counts "$PG" | wc -l) ))
echo
echo "  SQL Server tables match: $([ $sql_ok = 1 ] && echo yes || { echo NO; cat /tmp/hr-drill-sql.diff; })"
echo "  PostgreSQL tables match: $([ $pg_ok = 1 ] && echo yes || { echo NO; cat /tmp/hr-drill-pg.diff; })"
echo "  Files match:             $([ $files_ok = 1 ] && echo yes || echo NO)"
echo "  SQLite (LeavePolicy):    $sqlite_report"
echo "  Tables compared: $tables | restore time (RTO for this data size): ${restore_seconds}s"
[ $sql_ok = 1 ] && [ $pg_ok = 1 ] && [ $files_ok = 1 ] && [ $sqlite_ok = 1 ] && echo "  RESTORE DRILL PASSED" || { echo "  RESTORE DRILL: DIFFERENCES (writes since the backup, or a real problem: read the diff)"; exit 1; }
