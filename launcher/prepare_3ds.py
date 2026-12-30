"""Append the user's four RomM entries, leaving originals untouched."""
from pathlib import Path
import hashlib,json,sys,base64,shutil,zipfile
base=Path(__file__).resolve().parent
w=base.parent
pc=Path(sys.argv[1])
def read(p):return json.loads(p.read_text('utf-8-sig'))
art=pc/'data/native/art'
games=[g for g in read(base/'games.json') if g['gen']!=6]
records={x['code']:x for x in read(w/'3ds-checked.json')}
for g in read(w/'games.json'):
    if g['gen']!=6:continue
    info=records[g['code']]
    f=Path(g['local'])
    assert info['name']==g['title'] and f.is_file()
    with f.open('rb') as src:head=src.read(0x4200)
    assert head[0x4150:0x4160].rstrip(b'\0').decode('ascii')==g['code']
    tid=head[0x4118:0x4120][::-1].hex()
    assert tid in ['0004000000055d00','0004000000055e00','000400000011c400','000400000011c500']
    games.append(dict(id=info['game'],filename=f.name,titleId=tid,**{k:g[k] for k in ['title','code','platform','gen']}))
    cover=base64.b64decode(info['art'])
    assert cover.startswith(b'\x89PNG')
    target=art/(str(info['game'])+'.png')
    assert not target.exists() or target.read_bytes()==cover
    target.write_bytes(cover)
assert len({g['id'] for g in games})==17
(base/'games.json').write_text(json.dumps(games,ensure_ascii=False,indent=2),'utf8')
archive=w/'az/azahar.zip'
assert hashlib.sha256(archive.read_bytes()).hexdigest()=='54837abdc6c884df35aa1c0d1e225b257e168b5c278e3fbf4dbc52e8a0bc4ecd'
shutil.copyfile(archive,base/'azahar.zip')
shutil.copyfile(w/'az/azahar_libretro.info',base/'azahar_libretro.info')
print([(g['id'],g['title'],g['titleId']) for g in games if g['gen']==6])
