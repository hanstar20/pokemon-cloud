#!/usr/bin/env bash
set -euo pipefail
cd /home/ubuntu/pokemon-cloud
umask 077
dir=$(mktemp -d /tmp/pcds-check.XXXXXXXX)
cd "$dir"
name=pcds-$(openssl rand -hex 6)
export TESTPW=$(openssl rand -hex 32)
cat > compose.yaml <<'EOF'
services:
  tempdb:
    image: mariadb:11.4
    environment:
      MARIADB_DATABASE: ds_test
      MARIADB_USER: testuser
      MARIADB_PASSWORD: ${TESTPW}
      MARIADB_RANDOM_ROOT_PASSWORD: "yes"
    tmpfs:
      - /var/lib/mysql:size=512m
    healthcheck:
      test: ["CMD","healthcheck.sh","--connect","--innodb_initialized"]
      interval: 4s
      timeout: 4s
      retries: 12
  testapp:
    image: rommapp/romm:5.5.2
    volumes:
      - /home/ubuntu/pokemon-cloud/launcher/worker.py:/app/worker.py:ro
      - /home/ubuntu/pokemon-cloud/launcher/rom_sync.py:/app/nds_sync.py:ro
    tmpfs:
      - /ipc
    environment:
      DB_HOST: tempdb
      DB_NAME: ds_test
      DB_USER: testuser
      DB_PASSWD: ${TESTPW}
      ROMM_AUTH_SECRET_KEY: ${TESTPW}
      WEB_SERVER_CONCURRENCY: "1"
    depends_on:
      tempdb:
        condition: service_healthy
networks:
  default:
    internal: true
EOF
dc() { docker compose --project-name "$name" -f "$dir/compose.yaml" "$@"; }
cleanup() {
  dc down --volumes --timeout 6
  unlink "$dir/compose.yaml"
  rmdir "$dir"
}
trap cleanup EXIT
dc up -d --pull never
for i in {1..60}; do
  if dc exec -T testapp wget -q -O /dev/null http://127.0.0.1:8080/api/heartbeat; then break; fi
  sleep 3
done
dc exec -T testapp wget -q -O /dev/null http://127.0.0.1:8080/api/heartbeat
dc exec -T -w /backend testapp python - <<'PY'
from pathlib import Path
import asyncio,secrets
from endpoints.sockets.scan import scan_platforms
from models.user import User,Role
from handler.database import db_user_handler
db_user_handler.add_user(User(username='temp-ds-check',role=Role.ADMIN,enabled=True))
folder=Path('/romm/library/roms/gba')
folder.mkdir(parents=True,exist_ok=True)
for name in ['Gaia','Glazed','Unbound']:
    (folder/f'Pokemon {name} (Korea) [Fan].gba').write_bytes(bytes(512)+secrets.token_bytes(65024))
print(asyncio.run(scan_platforms(platform_ids=[],metadata_sources=[],platform_fs_slugs=['gba'])).to_dict())
from handler.database import db_rom_handler,db_platform_handler
import json
rows=db_rom_handler.get_roms_by_fs_name(db_platform_handler.get_platform_by_fs_slug('gba').id,[p.name for p in folder.glob('*.gba')])
assert len(rows)==3
Path('/app/games.json').write_text(json.dumps([dict(id=r.id,filename=r.fs_name) for r in rows.values()]))
PY
dc exec -d -e PYTHONPATH=/backend -w /backend testapp python -Bu /app/worker.py
dc exec -T -w /backend testapp python - <<'PY'
import socket, os, time, hashlib, json, secrets, base64
for _ in range(50):
    if os.path.exists('/ipc/save.sock'):break
    time.sleep(.3)
def call(**kw):
    with socket.socket(socket.AF_UNIX,socket.SOCK_STREAM) as s:
        s.settimeout(30)
        s.connect('/ipc/save.sock')
        s.sendall(json.dumps(dict(id=g['id'],rom=g['filename'],**kw)).encode())
        s.shutdown(socket.SHUT_WR)
        with s.makefile('rb') as f:return json.loads(f.read(800000))
def push(data,base):
    return call(op='push',base={k:base[k] for k in ('rev','sha')},sha=hashlib.sha256(data).hexdigest(),data=base64.b64encode(data).decode())
history={}
games=json.load(open('/app/games.json'))
for g in games:
    before=call(op='read')
    assert before['rev'] is None
    a,b,c=[secrets.token_bytes(131072) for _ in range(3)]
    one=push(a,before)
    assert one['status']=='saved' and base64.b64decode(call(op='read')['data'])==a
    assert push(a,before)['status']=='unchanged'
    two=push(b,one)
    assert two['rev']!=one['rev'] and base64.b64decode(call(op='read')['data'])==b
    assert push(c,one)['status']=='conflict' and call(op='read')['rev']==two['rev']
    history[g['id']]=b
for g in games:
    assert base64.b64decode(call(op='read')['data'])==history[g['id']]
    print(g['filename'],'independent read/write, dedup and conflict PASS')
PY
