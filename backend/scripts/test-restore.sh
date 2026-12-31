#!/usr/bin/env bash
# Proves that a backup of a database can be restored: dumps it, restores the dump into a temporary
# PostgreSQL container, and compares the rows of every table. Only reads from the source database.
#
#   PGHOST=... PGDATABASE=... PGUSER=... PGPASSWORD=... ./scripts/test-restore.sh
#
# PGPORT and PGSSLMODE are optional. With Neon, use the direct host, without "-pooler".
# KEEP=1 keeps the restored container, to start the API with it. It then holds customers' data: remove it afterwards.
set -euo pipefail
: "${PGHOST:?}" "${PGDATABASE:?}" "${PGUSER:?}" "${PGPASSWORD:?}"
export PGHOST PGDATABASE PGUSER PGPASSWORD PGPORT="${PGPORT:-5432}" PGSSLMODE="${PGSSLMODE:-require}"

target=spendbear-restore-test
work=$(mktemp -d) # Only readable by you
cleanup() {
  rm -rf "$work"
  [ "${KEEP:-}" = 1 ] && [ "${restored:-}" = 1 ] || docker rm -f "$target" >/dev/null 2>&1 || true
}
trap cleanup EXIT

if docker container inspect "$target" >/dev/null 2>&1; then
  echo "A container named $target is still there. Remove it first: docker rm -f $target" >&2
  trap 'rm -rf "$work"' EXIT
  exit 1
fi

source_client() {
  docker run --rm -i --network host -e PGHOST -e PGPORT -e PGDATABASE -e PGUSER -e PGPASSWORD -e PGSSLMODE "$@"
}
count_rows="SELECT table_schema || '.' || table_name, (xpath('/row/n/text()', query_to_xml(
    format('SELECT count(*) AS n FROM %I.%I', table_schema, table_name), false, true, '')))[1]
  FROM information_schema.tables
  WHERE table_type = 'BASE TABLE' AND table_schema NOT IN ('pg_catalog', 'information_schema') ORDER BY 1"

# The same version as the source, so that the dump fits
version=$(source_client postgres:18-alpine psql -XAtc 'SHOW server_version_num')
image="postgres:$((version / 10000))-alpine"

source_client "$image" psql -XAt -F ' ' -c "$count_rows" > "$work/before"
echo "Dumping $(wc -l < "$work/before") tables from $PGDATABASE (PostgreSQL $((version / 10000)))"
SECONDS=0
source_client "$image" pg_dump --format=custom --no-owner --no-privileges > "$work/dump"
source_client "$image" psql -XAt -F ' ' -c "$count_rows" > "$work/after"

docker run -d --name "$target" -e POSTGRES_PASSWORD=postgres -p 127.0.0.1:55435:5432 "$image" >/dev/null
until docker exec "$target" pg_isready -h 127.0.0.1 -U postgres >/dev/null 2>&1; do sleep 0.3; done
docker exec "$target" createdb -U postgres spendbear
docker exec -i "$target" pg_restore -U postgres -d spendbear --no-owner --no-privileges --exit-on-error < "$work/dump"
docker exec "$target" psql -U postgres -d spendbear -XAt -F ' ' -c "$count_rows" > "$work/restored"

# The app keeps working meanwhile, so a table may hold anything between the two counts
if ! awk '
    FILENAME ~ /before$/ { before[$1] = $2; next }
    FILENAME ~ /after$/  { after[$1] = $2; next }
    { restored[$1] = $2 }
    END {
      for (table in before) {
        low = before[table] < after[table] ? before[table] : after[table]
        high = before[table] < after[table] ? after[table] : before[table]
        bad = !(table in restored) || restored[table] < low || restored[table] > high
        printf "%-50s %8d %s\n", table, restored[table], bad ? "WRONG, expected " low " to " high : "ok"
        failed = failed || bad
      }
      exit failed
    }' "$work/before" "$work/after" "$work/restored" > "$work/result"; then
  sort "$work/result"
  echo "The restored copy differs from the source" >&2
  exit 1
fi
sort "$work/result"
restored=1
echo "Restored completely in $SECONDS seconds"
[ "${KEEP:-}" = 1 ] && echo "The copy runs on 127.0.0.1:55435, database spendbear, user and password postgres. Remove it with: docker rm -f $target"
exit 0
