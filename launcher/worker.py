import asyncio, json, os, socket
from pathlib import Path
import secrets
os.environ['ROMM_AUTH_SECRET_KEY']=secrets.token_hex(32)
import nds_sync

games={g['id']:g for g in json.loads(Path('/app/games.json').read_text())}
path=Path('/ipc/save.sock')
path.unlink(missing_ok=True)
with socket.socket(socket.AF_UNIX,socket.SOCK_STREAM) as server, asyncio.Runner() as runner:
    server.bind(str(path))
    # /ipc is a private 0700 directory owned by the launcher user on the host.
    path.chmod(0o666)
    server.listen(4)
    # The existing CLI uses asyncio.run once per process. Reuse one loop here.
    class Loop:
        run=runner.run
    nds_sync.asyncio=Loop
    while True:
        conn,_=server.accept()
        with conn:
            try:
                conn.settimeout(15)
                with conn.makefile('rb') as f:req=json.loads(f.read(750000))
                if req['op']=='romm3ds':
                    conn.sendall(json.dumps(dict(status='library',rows=nds_sync.library_rows())).encode())
                    continue
                game=games[req['id']]
                if req['op'] not in ('read','push') or game['filename']!=req['rom']:raise ValueError()
                req['titleId']=game.get('titleId')
                conn.sendall(json.dumps(nds_sync.main(req)).encode())
            except Exception as e:
                print(type(e).__name__,flush=True)
