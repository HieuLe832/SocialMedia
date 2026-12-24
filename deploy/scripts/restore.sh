#!/usr/bin/env bash
set -euo pipefail
root="$(cd "$(dirname "$0")/../.." && pwd)"
cd "$root"
backup_dir="$(realpath "${1:?Usage: restore.sh BACKUP_DIRECTORY NEW_COMPOSE_PROJECT}")"
target="${2:?Choose a new Compose project name}"
if [[ "$target" == mach-demo || ! "$target" =~ ^[a-z0-9][a-z0-9_-]+$ ]]; then
  echo "Choose a new isolated project name (other than mach-demo)." >&2
  exit 1
fi
if [[ -n "$(docker ps -aq --filter "label=com.docker.compose.project=$target")" ||
      -n "$(docker volume ls -q --filter "label=com.docker.compose.project=$target")" ]]; then
  echo "Target already has containers or volumes; restore requires an empty project." >&2
  exit 1
fi
(cd "$backup_dir" && sha256sum -c SHA256SUMS)
: "${MACH_SECRET_DIR:?Use a separate secret directory for the restore project}"
: "${MACH_PROXY_SUBNET:?Use a separate proxy subnet for the restore project}"
: "${MACH_PROXY_IP:?Use a separate proxy IP for the restore project}"
: "${MACH_HTTPS_PORT:?Use a separate HTTPS port for the restore project}"
export COMPOSE_PROJECT_NAME="$target"
deploy/scripts/prepare.sh
demo=(deploy/scripts/demo.sh)
"${demo[@]}" up -d --no-build --pull never --wait db
"${demo[@]}" exec -T db pg_restore -U mach_migrate -d mach --exit-on-error < "$backup_dir/postgres.dump"
"${demo[@]}" run --rm -T --no-deps --entrypoint tar api -C /app/uploads/avatars -xf - < "$backup_dir/avatars.tar"
"${demo[@]}" up -d --no-build --pull never
printf 'Restored into %s\n' "$target"
