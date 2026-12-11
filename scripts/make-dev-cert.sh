#!/usr/bin/env bash
# Makes a SELF-SIGNED certificate for https://localhost (for the production-style compose run on your machine).
# The browser will warn "not secure" (nobody it trusts signed it): click through, or trust certs/tls.crt locally.
# On a real server use a real certificate instead (e.g. Let's Encrypt / certbot) with the same file names.
set -euo pipefail
cd "$(dirname "$0")/.."
mkdir -p certs
MSYS_NO_PATHCONV=1 openssl req -x509 -newkey rsa:2048 -nodes -days 365 \
  -keyout certs/tls.key -out certs/tls.crt \
  -subj "/CN=localhost" -addext "subjectAltName=DNS:localhost,IP:127.0.0.1"
chmod 644 certs/tls.key   # nginx runs as a non-root user inside the container and must read it
echo "Created certs/tls.crt + certs/tls.key (valid 365 days). Never commit them: certs/ is in .gitignore."
