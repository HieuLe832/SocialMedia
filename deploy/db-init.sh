#!/bin/sh
set -eu
export MACH_API_PASSWORD="$(cat /run/secrets/api_db_password)"
psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" <<'SQL'
\getenv api_password MACH_API_PASSWORD
CREATE ROLE mach_api LOGIN PASSWORD :'api_password';
GRANT CONNECT ON DATABASE mach TO mach_api;
GRANT USAGE ON SCHEMA public TO mach_api;
ALTER DEFAULT PRIVILEGES FOR ROLE mach_migrate IN SCHEMA public GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO mach_api;
ALTER DEFAULT PRIVILEGES FOR ROLE mach_migrate IN SCHEMA public GRANT USAGE, SELECT ON SEQUENCES TO mach_api;
SQL
unset MACH_API_PASSWORD
