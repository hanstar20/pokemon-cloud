"""Private Pokemon Cloud service. Never proxy this socket."""
import base64, hashlib, json, os, re, shutil, socket, subprocess, threading
import romm_library as library
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent
HOST, PORT = (ROOT/".local/server-ip.txt").read_text().strip(), 18983
OWNER = int((ROOT/".local/owner-id.txt").read_text().strip())
if OWNER <= 0:
    raise ValueError("Set the Tailscale owner ID")
GAMES = {str(g['id']):g for g in json.loads((HERE/'games.json').read_text())}
for g in GAMES.values():
    assert g['platform'] in ('gba','nds','3ds') and Path(g['filename']).name==g['filename']
    assert g['filename'].endswith('.'+g['platform'])
SETTINGS = HERE/'profile.json'
PLOCK, SLOCK = threading.Lock(), threading.Lock()
RUNTIME = (HERE/'runtime.sha256').read_text().strip()
PLUS = "ab50c42526ec73f126d5ff434d3b257aa73f0457ee1a8e79231abb5cb95017fe"

def authorized(ip):
    if ip==HOST:return False
    r = subprocess.run(['/usr/bin/tailscale','whois','--json',ip],capture_output=True,timeout=4,check=True)
    w=json.loads(r.stdout)
    n=w['Node']
    return (n.get('User')==w.get('UserProfile',{}).get('ID')==OWNER and not n.get('Tags')
        and n['Hostinfo']['OS']=='windows' and ip+'/32' in n['Addresses'])

def valid(p):
    if not isinstance(p,dict) or set(p)!=set(['keys','speed','mute']):return False
    keys=p['keys']
    return (isinstance(keys,list) and len(keys)==15 and
        all(isinstance(k,str) and re.fullmatch(r'[a-z]|num[0-9]|enter|space|lshift|rshift|lctrl|rctrl|up|down|left|right|tab|backspace|f(?:[1-9]|1[0-2])',k) for k in keys)
        and len(set(keys))==len(keys) and p['speed'] in ('1.5','2','3','4','5','0') and type(p['mute']) is bool)

def snapshot(g, op, req):
    job=dict(op=op,id=g['id'],rom=g['filename'])
    if op=='push':
        data=base64.b64decode(req['data'],validate=True)
        size={'gba':131072,'nds':524288,'3ds':0x65600 if g['id'] in (9,10) else 0x76000}[g['platform']]
        if len(data)!=size or len(set(data))<3 or hashlib.sha256(data).hexdigest()!=req['sha']:
            raise ValueError()
        job.update(data=req['data'],sha=req['sha'],base=req['base'])
        if g['platform']=='3ds' and req.get('engine')=='azaharplus':
            job['engine']='azaharplus'
    if g['platform']=='3ds':
        job['links']=[row for key,row in library.candidates(g,records())]
        if not job['links'] and op=='push':return dict(status='conflict')
    return ask_worker(job)

def records():
    return ask_worker(dict(op='romm3ds'))['rows']

def ask_worker(job):
    with SLOCK, socket.socket(socket.AF_UNIX,socket.SOCK_STREAM) as conn:
        conn.settimeout(40)
        conn.connect(str(HERE/'ipc'/'save.sock'))
        conn.sendall(json.dumps(job).encode())
        conn.shutdown(socket.SHUT_WR)
        with conn.makefile('rb') as f:reply=json.loads(f.read(800000))
        if 'status' not in reply:raise RuntimeError()
    return reply

class Handler(BaseHTTPRequestHandler):
    def setup(self):
        super().setup()
        self.connection.settimeout(60)
    def log_message(self,*args):pass
    def reply(self,code=200,body=None,path=None):
        if path and (not path.is_file() or path.is_symlink()):return self.reply(404)
        raw=json.dumps(body,separators=(',',':')).encode()
        self.send_response(code)
        self.send_header('Cache-Control','private, no-store')
        self.send_header('X-Content-Type-Options','nosniff')
        self.send_header('Content-Type','application/octet-stream' if path else 'application/json')
        if path:self.send_header('Content-Disposition','attachment; filename="PokemonCloud.exe"' if path.name=='PokemonCloud.exe' else 'attachment; filename="PokemonCloud-Portable.zip"' if path.name=='PokemonCloud-Portable.zip' else 'attachment')
        self.send_header('Content-Length',str(path.stat().st_size if path else len(raw)))
        self.end_headers()
        if path:
            with path.open('rb') as f:shutil.copyfileobj(f,self.wfile,256*1024)
        else:self.wfile.write(raw)

    def handle_request(self):
        try:
            if (self.headers.get('Host')!=f'{HOST}:{PORT}' or self.headers.get('Origin') or
                not authorized(self.client_address[0])):return self.reply(403)
            post=self.command=='POST'
            if not post and self.path in ('/','/PokemonCloud.exe'):
                return self.reply(path=HERE/'PokemonCloud.exe')
            if not post and self.path=='/PokemonCloud-Portable.zip':
                return self.reply(path=HERE/'PokemonCloud-Portable.zip')
            if self.headers.get('X-Pokemon-Cloud')!='1':return self.reply(403)
            if self.path=='/v1/romm/3ds' and not post:
                return self.reply(body=library.catalog(GAMES.values(),records()))
            match=re.fullmatch('/v1/romm/3ds/([0-9]+)/([0-9a-f]{64})',self.path)
            if match and not post:
                game=GAMES.get(match[1])
                if not game or game['platform']!='3ds':return self.reply(404)
                source=library.download(game,records(),match[2])
                if not source:return self.reply(404)
                stream,size=source
                with stream:
                    self.send_response(200)
                    self.send_header('Cache-Control','private, no-store')
                    self.send_header('X-Content-Type-Options','nosniff')
                    self.send_header('Content-Type','application/octet-stream')
                    self.send_header('Content-Length',str(size))
                    self.end_headers()
                    shutil.copyfileobj(stream,self.wfile,256*1024)
                return
            if self.path=='/v1/cartridges' and not post:return self.reply(body=[])
            if self.path.startswith('/v1/cartridges/'):return self.reply(410)
            if post:
                size=int(self.headers.get('Content-Length','0'))
                if not 0<size<=720000:return self.reply(413)
                req=json.loads(self.rfile.read(size))
            if self.path=='/v1/profile':
                with PLOCK:
                    profile=json.loads(SETTINGS.read_text()) if SETTINGS.exists() else dict(rev=0,prefs=None)
                    if post:
                        if req['rev']!=profile['rev']:return self.reply(409)
                        if not valid(req['prefs']):return self.reply(400)
                        profile=dict(rev=profile['rev']+1,prefs=req['prefs'])
                        tmp=HERE/'profile.tmp'
                        tmp.write_text(json.dumps(profile))
                        os.replace(tmp,SETTINGS)
                return self.reply(body=profile)
            if not post and self.path=='/v1/runtime/'+RUNTIME:
                return self.reply(path=HERE/'runtime.zip')
            if not post and self.path=='/v1/runtime/'+PLUS:
                return self.reply(path=HERE/'plus-2127.1-A.zip')
            route=re.fullmatch('/v1/(rom|save)/([0-9]+)',self.path)
            if route and route[2] in GAMES:
                g=GAMES[route[2]]
                if route[1]=='rom' and not post:
                    if g['platform']=='3ds':return self.reply(404)
                    return self.reply(path=ROOT/'data/library/roms'/g['platform']/g['filename'])
                if route[1]=='save':
                    return self.reply(body=snapshot(g,'push' if post else 'read',req if post else None))
            return self.reply(404)
        except (BrokenPipeError,ConnectionResetError):pass
        except Exception as e:
            print('Request failed:',type(e).__name__,flush=True)
            self.reply(503)
    do_GET=do_POST=handle_request

if __name__=='__main__':
    server=ThreadingHTTPServer((HOST,PORT),Handler,bind_and_activate=False)
    server.socket.setsockopt(socket.SOL_SOCKET,socket.SO_BINDTODEVICE,b'tailscale0\0')
    server.server_bind()
    server.server_activate()
    server.serve_forever()
