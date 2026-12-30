"""Read-only projection of RomM's single-file 3DS library."""
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
import hashlib, os, stat, threading

ROOT=Path(__file__).resolve().parent.parent/'data/library/roms/3ds'
LIMIT=4*1024**3
POOL=ThreadPoolExecutor(max_workers=1,thread_name_prefix='romm-hash')
LOCK=threading.Lock()
CACHE={}

def identity(stream):
    st=os.fstat(stream.fileno())
    if not stat.S_ISREG(st.st_mode) or not 0x4200<st.st_size<=LIMIT:raise ValueError('size')
    return st.st_dev,st.st_ino,st.st_size,st.st_mtime_ns,st.st_ctime_ns

def valid(stream,game):
    stream.seek(0)
    h=stream.read(0x4200)
    return (len(h)==0x4200 and h[0x100:0x104]==b'NCSD' and h[0x4100:0x4104]==b'NCCH'
            and h[0x4118:0x4120][::-1].hex()==game['titleId']
            and h[0x4150:0x4160].rstrip(b'\0')==game['code'].encode('ascii'))

def checked(name,game,key=None):
    if not name or Path(name).name!=name or Path(name).suffix.lower() not in ('.3ds','.cci'):
        raise ValueError('name')
    if ROOT.is_symlink():raise ValueError('root')
    f=os.fdopen(os.open(ROOT/name,os.O_RDONLY|os.O_NOFOLLOW|os.O_NONBLOCK),'rb')
    try:
        stamp=identity(f)
        if (key and key!=stamp) or not valid(f,game) or identity(f)!=stamp:raise ValueError('incompatible')
        f.seek(0)
        return f,stamp
    except Exception:
        f.close()
        raise

def digest(name,game,key):
    f,_=checked(name,game,key)
    with f:
        sha=hashlib.file_digest(f,'sha256').hexdigest()
        if identity(f)!=key:raise ValueError('changed')
    return sha

def candidates(game,rows):
    results=[]
    for row in rows:
        try:
            f,key=checked(row['name'],game)
            f.close()
        except (ValueError,OSError):continue
        results.append((key,row))
    return sorted(results,key=lambda x:(x[0][3],x[1]['id']),reverse=True)

def entry(game,rows):
    items=candidates(game,rows)
    if not items:return None
    key,row=items[0]
    with LOCK:
        cached=CACHE.get(game['id'])
        if not cached or cached[0]!=key or (cached[1].done() and cached[1].exception()):
            cached=(key,POOL.submit(digest,row['name'],game,key))
            CACHE[game['id']]=cached
    result=dict(id=game['id'],size=key[2],rommId=row['id'],extension=Path(row['name']).suffix.lower())
    job=cached[1]
    if not job.done():
        return dict(result,pending=True),row['name'],key
    return dict(result,sha=job.result(),pending=False),row['name'],key

def catalog(games,rows):
    return [record[0] for game in games if game['platform']=='3ds' if (record:=entry(game,rows))]

def download(game,rows,expected):
    selected=entry(game,rows)
    if not selected or selected[0].get('pending') or expected!=selected[0]['sha']:return None
    meta,name,key=selected
    try:f,_=checked(name,game,key)
    except (ValueError,OSError):return None
    return f,meta['size']
