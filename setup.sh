#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
umask 077
[[ -s .local/server-name.txt && -s .local/server-ip.txt ]] || { echo "Missing server identity" >&2; exit 1; }
[[ $(hostname) == "$(cat .local/server-name.txt)" && $(tailscale ip -4) == "$(cat .local/server-ip.txt)" ]] || exit 1
if [[ ! -s private/allow.conf && -z ${FIRST_DEVICE_IP:-} ]]; then
  echo 'Set FIRST_DEVICE_IP to the initial owner device address.' >&2
  exit 1
fi
if [[ ! -e .env ]]; then
  if docker volume inspect pokemon-cloud_database >/dev/null 2>&1; then
    echo 'Database exists. Restore the original .env first.' >&2
    exit 1
  fi
  for name in AUTH_KEY DB_PASSWORD DB_ROOT_PASSWORD; do
    key=$(openssl rand -hex 32)
    printf '%s=%s\n' "$name" "$key"
  done > .env.new
  mv .env.new .env
fi
if [[ ! -s private/allow.conf ]]; then
  python3 devices.py set "$FIRST_DEVICE_IP"
fi
mkdir -p data/{assets,config,library/{roms,bios}/{gb,gbc,gba,nds,3ds}}
docker compose config --quiet
docker compose up -d --wait --wait-timeout 240
for attempt in {1..90}; do
  if curl -fs --max-time 4 http://127.0.0.1:18982/api/heartbeat | python3 -c 'import json,sys; print("RomM",json.load(sys.stdin)["SYSTEM"]["VERSION"])' 2>/dev/null; then
    docker compose exec -T gate nginx -t
    exit 0
  fi
  sleep 2
done
echo 'RomM did not start. Check docker compose logs romm' >&2
exit 1
