"""Add-only storage for owner-supplied, AzaharPlus 3DS cartridge files."""
import hashlib, os, re, shutil, tempfile, threading
from pathlib import Path

FOLDER=Path(__file__).resolve().parent/'cartridges'
LOCK=threading.Lock()
LIMIT=4*1024**3
HEADER=0x4200

def details(g):
    folder=FOLDER/str(g['id'])
    if not folder.is_dir():return None
    files=[p for p in folder.iterdir() if p.suffix in ('.3ds','.cci')]
    if not files:return None
    p,=files
    if p.is_symlink() or not re.fullmatch('[0-9a-f]{64}',p.stem):raise ValueError('file')
    return dict(id=g['id'],size=p.stat().st_size,sha=p.stem)

def path_of(g,info):
    folder=FOLDER/str(g['id'])
    for ext in ('.3ds','.cci'):
        p=folder/(info['sha']+ext)
        if p.exists():return p
    return folder/(info['sha']+'.3ds')

def matches(g,h):
    return (len(h)==HEADER and h[0x100:0x104]==b'NCSD' and h[0x4100:0x4104]==b'NCCH'
        and h[0x4118:0x4120][::-1].hex()==g['titleId']
        and h[0x4150:0x4160].rstrip(b'\0')==g['code'].encode())

def store(g,stream,size,expected):
    if not HEADER<size<=LIMIT or not re.fullmatch(r'[a-f0-9]{64}',expected):
        return 400,None
    h=stream.read(HEADER)
    if not matches(g,h):return 422,None
    with LOCK:
        old=details(g)
        if old:return 409,None
        folder=FOLDER/str(g['id'])
        folder.mkdir(parents=True,exist_ok=True,mode=0o700)
        if shutil.disk_usage(folder).free<size+1024**3:return 507,None
        tmp=None
        try:
            with tempfile.NamedTemporaryFile(dir=folder,suffix='.part',delete=False) as out:
                tmp=Path(out.name)
                digest=hashlib.sha256(h)
                out.write(h)
                left=size-HEADER
                while left:
                    buf=stream.read(min(1048576,left))
                    if not buf:return 400,None
                    out.write(buf)
                    digest.update(buf)
                    left-=len(buf)
                out.flush()
                os.fsync(out.fileno())
            if digest.hexdigest()!=expected:return 422,None
            os.link(tmp,folder/(expected+'.3ds'))
            return 200,details(g)
        finally:
            if tmp:tmp.unlink(missing_ok=True)
