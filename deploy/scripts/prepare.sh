#!/usr/bin/env bash
set -euo pipefail
root="$(cd "$(dirname "$0")/../.." && pwd)"
secret_dir="${MACH_SECRET_DIR:-$root/.demo/secrets}"
umask 077
mkdir -p "$secret_dir"
chmod 700 "$secret_dir"
for name in migration_db_password api_db_password jwt_signing_key grafana_password; do
    if [[ ! -s "$secret_dir/$name" ]]; then
        openssl rand -hex 32 > "$secret_dir/$name"
    fi
    # Compose mounts individual host files; the enclosing host directory is private.
    chmod 444 "$secret_dir/$name"
done
printf 'Secrets prepared in %s\n' "$secret_dir"
