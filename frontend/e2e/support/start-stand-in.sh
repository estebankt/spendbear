#!/usr/bin/env bash
# Starts the stand-in for Auth0 and OpenAI, with its own certificate because both are only used over HTTPS.
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p .certs
if ! openssl x509 -checkend 86400 -noout -in .certs/cert.pem >/dev/null 2>&1; then
  openssl req -x509 -newkey rsa:2048 -nodes -days 30 -subj /CN=localhost \
    -addext subjectAltName=DNS:localhost -keyout .certs/key.pem -out .certs/cert.pem 2>/dev/null
fi
exec node stand-in.mjs
