#!/usr/bin/env bash
set -euo pipefail

: "${SOCIALMEDIA_TEST_POSTGRES:?Set SOCIALMEDIA_TEST_POSTGRES to a disposable PostgreSQL connection string with CREATE DATABASE permission.}"
frontend_dir="$(cd "$(dirname "$0")/.." && pwd)"
repo_dir="$(cd "$frontend_dir/.." && pwd)"
project="$repo_dir/backend/SocialMedia.Api/SocialMedia.Api.csproj"
migration_project="$repo_dir/backend/SocialMedia.Infrastructure/SocialMedia.Infrastructure.csproj"
scratch="$(mktemp -d)"
test_database="socialmedia_test_e2e_$(node -p "require('node:crypto').randomBytes(12).toString('hex')")"
# Npgsql uses the final value when an option appears multiple times.
export ConnectionStrings__DefaultConnection="${SOCIALMEDIA_TEST_POSTGRES%;};Database=$test_database;Pooling=false"
export Auth__SigningKey="$(node -p "require('node:crypto').randomBytes(32).toString('hex')")"
export ASPNETCORE_ENVIRONMENT=Development
export RabbitMQ__Uri="${SOCIALMEDIA_TEST_RABBITMQ:-}"
api_pid=""
migration_attempted=false

cleanup() {
  local result=$?
  trap - EXIT
  if [[ -n "$api_pid" ]]; then
    kill "$api_pid" 2>/dev/null || true
    wait "$api_pid" 2>/dev/null || true
  fi
  if [[ "$migration_attempted" == true ]]; then
    if ! (cd "$repo_dir" && dotnet ef database drop --force --no-build --project "$migration_project" --startup-project "$project"); then
      result=1
    fi
  fi
  if [[ "$result" != 0 && -f "$scratch/api.log" ]]; then
    tail -60 "$scratch/api.log"
  fi
  rm -rf "$scratch"
  exit "$result"
}
trap cleanup EXIT

cd "$repo_dir"
dotnet tool restore
dotnet build "$project" --no-restore
migration_attempted=true
dotnet ef database update --no-build --project "$migration_project" --startup-project "$project"
cp "$repo_dir/backend/SocialMedia.Api/appsettings.json" "$scratch/"
# All browser accounts and the moderator share one IP. Fast runners can register
# the whole suite in one minute, so give only this disposable API more headroom.
TrafficLimits__Register=30 \
dotnet "$repo_dir/backend/SocialMedia.Api/bin/Debug/net10.0/SocialMedia.Api.dll" --urls http://127.0.0.1:5087 --contentRoot "$scratch" >"$scratch/api.log" 2>&1 &
api_pid=$!
for attempt in {1..60}; do
  if curl --fail --silent http://127.0.0.1:5087/openapi/v1.json >/dev/null; then break; fi
  if ! kill -0 "$api_pid" 2>/dev/null || [[ "$attempt" == 60 ]]; then exit 1; fi
  sleep 1
done

# Provision a moderator in this fixture database using the existing operator command.
node --input-type=module <<'JS'
const response = await fetch('http://127.0.0.1:5087/api/v1/auth/register', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify({
    username: 'e2e_moderator', displayName: 'Moderator',
    email: 'e2e_moderator@example.test', password: 'ValidPassword123'
  })
});
if (response.status !== 201) throw new Error('Could not create the test moderator: ' + response.status);
JS
dotnet "$repo_dir/backend/SocialMedia.Api/bin/Debug/net10.0/SocialMedia.Api.dll" grant-moderator e2e_moderator

cd "$frontend_dir"
npx playwright test "$@"
