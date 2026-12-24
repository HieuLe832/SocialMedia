#!/bin/sh
set -eu
# Publish only the CA certificate, never keys, to the probe and host clients.
(
    until [ -s /data/caddy/pki/authorities/local/root.crt ]; do sleep 1; done
    cp /data/caddy/pki/authorities/local/root.crt /ca-public/root.crt.tmp
    chmod 644 /ca-public/root.crt.tmp
    mv /ca-public/root.crt.tmp /ca-public/root.crt
) &
exec caddy run --config /etc/caddy/Caddyfile --adapter caddyfile
