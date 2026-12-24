#!/usr/bin/env bash
set -euo pipefail
root="$(cd "$(dirname "$0")/../.." && pwd)"
cd "$root"
destination="${1:?Usage: ca.sh DESTINATION}"
mkdir -p "$(dirname "$destination")"
for attempt in {1..30}; do
    if deploy/scripts/demo.sh cp web:/ca-public/root.crt "$destination.tmp" >/dev/null 2>&1 &&
        openssl x509 -in "$destination.tmp" -noout >/dev/null 2>&1; then
        mv "$destination.tmp" "$destination"
        printf 'Public CA certificate: %s\n' "$destination"
        exit 0
    fi
    sleep 1
done
echo "Timed out waiting for the demo CA certificate." >&2
exit 1
