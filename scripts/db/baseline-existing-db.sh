#!/usr/bin/env bash
# Mark an existing database (created by EnsureCreated or the pre-baseline migration chain)
# as being at the EF Core "Baseline" migration, so startup MigrateAsync stops failing on it.
#
# It ONLY rewrites __EFMigrationsHistory; it never changes app tables. Before running it:
#   1. back up the database (pg_dump), and
#   2. confirm its schema matches a fresh Baseline database (pg_dump --schema-only + diff),
#      fixing any missing tables/columns/indexes first.
#
# Usage:
#   scripts/db/baseline-existing-db.sh --container samaipata-db-dev [--user postgres] [--db SamaipataDB] --yes
#   scripts/db/baseline-existing-db.sh --url "postgresql://user:pass@host:5432/db" --yes
#
# Env equivalents: DB_CONTAINER, DB_USER, DB_NAME, DATABASE_URL.
set -euo pipefail

BASELINE_ID="20261012041639_Baseline"
PRODUCT_VERSION="8.0.24"
SENTINEL_TABLE="Atractivos"

container="${DB_CONTAINER:-}"
db_user="${DB_USER:-postgres}"
db_name="${DB_NAME:-SamaipataDB}"
url="${DATABASE_URL:-}"
confirmed=false

usage() { sed -n '2,15p' "$0" | sed 's/^# \{0,1\}//'; }

while [[ $# -gt 0 ]]; do
  case "$1" in
    --container) container="$2"; shift 2 ;;
    --user) db_user="$2"; shift 2 ;;
    --db) db_name="$2"; shift 2 ;;
    --url) url="$2"; shift 2 ;;
    --yes) confirmed=true; shift ;;
    -h|--help) usage; exit 0 ;;
    *) echo "Unknown argument: $1" >&2; usage >&2; exit 2 ;;
  esac
done

if [[ -n "$container" && -n "$url" ]]; then
  echo "Use either --container or --url, not both." >&2; exit 2
fi
if [[ -z "$container" && -z "$url" ]]; then
  echo "Missing target: pass --container <name> or --url <postgresql://...>." >&2; usage >&2; exit 2
fi

if [[ -n "$container" ]]; then
  target="container '$container' (db '$db_name', user '$db_user')"
  run_psql() { docker exec -i "$container" psql -U "$db_user" -d "$db_name" "$@"; }
else
  target="URL database (credentials hidden)"
  run_psql() { psql "$url" "$@"; }
fi

echo "Target: $target"
echo "Baseline migration: $BASELINE_ID (EF Core $PRODUCT_VERSION)"

if [[ "$confirmed" != true ]]; then
  echo
  echo "Refusing to run without --yes."
  echo "Back up the database first (pg_dump) and diff its schema against a fresh Baseline database."
  exit 1
fi

echo "Reminder: this assumes you already have a backup and a matching schema."
echo

# A database without app tables must be built by MigrateAsync, not baselined.
has_tables=$(run_psql -v ON_ERROR_STOP=1 -Atc \
  "SELECT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = current_schema() AND table_name = '$SENTINEL_TABLE')")
if [[ "$has_tables" != "t" ]]; then
  echo "Table \"$SENTINEL_TABLE\" not found: this is not an existing app database. Let the API migrate it instead." >&2
  exit 1
fi

run_psql -v ON_ERROR_STOP=1 --single-transaction -At <<SQL
CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

WITH removed AS (
    DELETE FROM "__EFMigrationsHistory" WHERE "MigrationId" <> '$BASELINE_ID' RETURNING "MigrationId"
)
SELECT 'removed: ' || "MigrationId" FROM removed ORDER BY 1;

WITH added AS (
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('$BASELINE_ID', '$PRODUCT_VERSION')
    ON CONFLICT ("MigrationId") DO NOTHING
    RETURNING "MigrationId"
)
SELECT 'inserted: ' || "MigrationId" FROM added;

SELECT 'history now: ' || string_agg("MigrationId", ', ') FROM "__EFMigrationsHistory";
SQL

echo
echo "Done. Restart the API; it should report the schema as up to date."
