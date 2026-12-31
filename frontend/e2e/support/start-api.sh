#!/usr/bin/env bash
# Starts the real API with an empty database of its own, and removes both at the end.
set -euo pipefail
cd "$(dirname "$0")"
here=$PWD
database=spendbear-browser-tests

cleanup() {
  [ -n "${api:-}" ] && kill "$api" 2>/dev/null || true
  docker rm -f "$database" >/dev/null 2>&1 || true
}
trap cleanup EXIT
trap 'exit 0' TERM INT

docker rm -f "$database" >/dev/null 2>&1 || true
docker run -d --name "$database" -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=spendbear \
  -p 127.0.0.1:55433:5432 postgres:16-alpine >/dev/null
dotnet publish ../../../backend/src/Api/SpendBear.Api -c Release -o .api --nologo -v q
# Over TCP: the image answers on its socket before it is really ready
until docker exec "$database" pg_isready -h 127.0.0.1 -U postgres >/dev/null 2>&1; do sleep 0.3; done

# Trust the stand-in's certificate, and the usual ones
cat /etc/ssl/certs/ca-certificates.crt .certs/cert.pem > .certs/all.pem

cd .api
SSL_CERT_FILE="$here/.certs/all.pem" \
ASPNETCORE_ENVIRONMENT=Development \
ASPNETCORE_URLS=http://127.0.0.1:5109 \
Auth0__Domain=localhost:9443 \
Auth0__Audience=api \
Auth0__ManagementClientId=test \
Auth0__ManagementClientSecret=test \
OpenAI__ApiKey=test \
OpenAI__Endpoint=https://localhost:9443/v1 \
ConnectionStrings__DefaultConnection="Host=127.0.0.1;Port=55433;Database=spendbear;Username=postgres;Password=postgres" \
  dotnet SpendBear.Api.dll > "$here/.api.log" 2>&1 &
api=$!
wait "$api"
