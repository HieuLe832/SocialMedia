#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
args=(--env-file /dev/null -f compose.demo.yaml)
if [[ "${1:-}" == "--monitoring" ]]; then
  shift
  export MACH_MONITORING=true
  args+=(--profile monitoring)
fi
export MACH_RELEASE="${MACH_RELEASE:-$(git rev-parse --short HEAD)}"
exec docker compose "${args[@]}" "$@"
