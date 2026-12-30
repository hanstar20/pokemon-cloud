import hashlib,json,sys,zipfile
from pathlib import Path
here=Path(__file__).resolve().parent
project=Path(sys.argv[1])
data=project/'data/native'
ra=data/'RetroArch-Win64'
inventory=json.loads(Path(sys.argv[2]).read_text('utf-8-sig'))
games=[]
for g in json.loads((data/'games.json').read_text('utf-8-sig')):
    f,=[t for t in inventory if t['code']==g['code']]
    assert f['size']==g['size'] and Path(f['remote']).name==Path(g['rom']).name
    games.append(dict(g,platform="nds",filename=Path(g['rom']).name,sha=f['sha']))
games.sort(key=lambda g:(g['gen'], ['IPKK','IPGK','ADAK','APAK','CPUK','IRBK','IRAK','IREK','IRDK'].index(g['code']) if g['code'] in ['IPKK','IPGK','ADAK','APAK','CPUK','IRBK','IRAK','IREK','IRDK'] else 10))
if (here/'games.json').exists():
    for g in json.loads((here/'games.json').read_text('utf8')):
        if g.get('platform')=='3ds':
            games.append(g)
        if g.get('platform')=='gba':
            assert hashlib.sha256((project/g['rom']).read_bytes()).hexdigest()==g['sha']
            games.append(g)
assert len({g['id'] for g in games})==len(games)
print([(g['id'],g['title']) for g in games])
(here/'games.json').write_text(json.dumps(games,ensure_ascii=False,indent=2),'utf8')
target=here.parent/'runtime.zip'
with zipfile.ZipFile(target,'w',zipfile.ZIP_DEFLATED,compresslevel=3) as z:
    for f in sorted(ra.rglob('*')):
        p=f.relative_to(ra).as_posix()
        if not f.is_file():continue
        if (f.parent==ra and (f.suffix=='.dll' or f.name in ('retroarch.exe','qt.conf','melondsds-LICENSE.txt'))) or p in ('cores/melondsds_libretro.dll','info/melondsds_libretro.info') or p.startswith(('platforms/','autoconfig/','assets/ozone/','assets/pkg/fonts/','assets/xmb/monochrome/')):
            z.write(f,p)
sha=hashlib.sha256(target.read_bytes()).hexdigest()
(here/'runtime.sha256').write_text(sha)
print(sha,target.stat().st_size)
