#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p newman
if ! command -v newman >/dev/null 2>&1; then
  echo "Newman is not installed. Install it with 'npm install -g newman' or run 'npm install' from the repository root."
  exit 1
fi
newman run RideSharing.postman_collection.json \
  -e RideSharing.postman_environment.json \
  --reporters cli,json \
  --reporter-json-export newman/newman-report.json
