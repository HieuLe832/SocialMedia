#!/usr/bin/env bash
set -euo pipefail
root="$(cd "$(dirname "$0")/../.." && pwd)"
cd "$root"
backup_dir="${1:?Usage: backup.sh NEW_BACKUP_DIRECTORY}"
if [[ -e "$backup_dir" ]]; then
  echo "Backup destination already exists." >&2
  exit 1
fi
umask 077
mkdir -p "$backup_dir"
backup_dir="$(realpath "$backup_dir")"
demo=(deploy/scripts/demo.sh)
if [[ "${MACH_MONITORING:-false}" == true ]]; then demo+=(--monitoring); fi
# Stop writers and resume them even if either copy fails.
"${demo[@]}" stop web api
resume() {
    "${demo[@]}" up -d --no-deps --no-build --pull never --wait api
    "${demo[@]}" up -d --no-deps --no-build --pull never web
}
trap resume EXIT
"${demo[@]}" exec -T db pg_dump -U mach_migrate -d mach -Fc > "$backup_dir/postgres.dump"
"${demo[@]}" run --rm -T --no-deps --entrypoint tar api -C /app/uploads/avatars -cf - . > "$backup_dir/avatars.tar"
(
  cd "$backup_dir"
  sha256sum postgres.dump avatars.tar > SHA256SUMS
  date -u +%FT%TZ > created-utc.txt
)
printf 'Backup saved to %s\n' "$backup_dir"
