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
folder=Path('/romm/library/roms/nds')
folder.mkdir(parents=True,exist_ok=True)
(folder/'Test.nds').write_bytes(bytes(512)+secrets.token_bytes(65024))
print(asyncio.run(scan_platforms(platform_ids=[],metadata_sources=[],platform_fs_slugs=['nds'])).to_dict())
PY
dc exec -T -w /backend testapp python -c "$(cat /home/ubuntu/pokemon-cloud/nds_sync.py | sed '/^if __name__/,$d')
$(cat <<'PY'
import secrets
runner=asyncio.Runner()
asyncio.run=runner.run
args={'id':1,'rom':'Test.nds'}
def load():
    return main(dict(args,op='read'))
def push(data,base):
    return main(dict(args,op='push',base={k:base[k] for k in ('rev','sha')},sha=hashlib.sha256(data).hexdigest(),data=base64.b64encode(data).decode()))
a,b,c=[secrets.token_bytes(524288) for _ in range(3)]
before=load()
assert before['rev'] is None
one=push(a,before)
assert one['status']=='saved' and base64.b64decode(load()['data'])==a
assert push(a,before)['status']=='unchanged'
two=push(b,one)
assert two['rev']!=one['rev'] and base64.b64decode(load()['data'])==b
assert push(c,one)['status']=='conflict' and load()['rev']==two['rev']
runner.close()
print('PASS - empty, first upload, read, duplicate, second upload, stale write blocked')
PY
)"
