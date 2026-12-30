from pathlib import Path
import hashlib,json,sys,base64,zipfile,shutil
base=Path(__file__).resolve().parent
w=base.parent
pc=Path(sys.argv[1])
def read(p):return json.loads(p.read_text('utf-8-sig'))
art=pc/'data/native/art'
games=[dict(g,platform="nds") for g in read(base/'games.json') if g['gen']!=3]
records={x['code']:x for x in read(w/'gba-checked.json')}
for g in read(w/'gba.json'):
    info=records[g['code']]
    f=Path(g['local'])
    assert info['name']==g['title'] and f.is_file()
    games.append(dict(id=info['game'],filename=f.name,rom=str(f.relative_to(pc)),**{k:g[k] for k in ['title','size','code','platform','gen','sha']}))
    cover=base64.b64decode(info['art'])
    assert cover.startswith(b'\x89PNG')
    target=art/(str(info['game'])+'.png')
    assert not target.exists() or target.read_bytes()==cover
    target.write_bytes(cover)
assert len({g['id'] for g in games})==13
(base/'games.json').write_text(json.dumps(games,ensure_ascii=False,indent=2),'utf8')
dll=w/'gba/engine/mgba_libretro.dll'
assert hashlib.sha256(dll.read_bytes()).hexdigest()=='6dcb169412f098179b95c9f99b920b988caeaed4fef83854fabdd2b43bad3a0c'
with zipfile.ZipFile(base/'mgba.zip','w',compression=zipfile.ZIP_DEFLATED) as z:
    z.write(dll,'mgba_libretro.dll')
    z.write(dll.with_suffix('.info'),'mgba_libretro.info')
print([(g['id'],g['title']) for g in games])
