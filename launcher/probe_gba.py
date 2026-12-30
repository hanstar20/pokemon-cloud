from pathlib import Path
import json, subprocess,hashlib
work=Path(__file__).resolve().parents[1]
engine=next((work/'fresh/engine').glob('7e20611afa0f'))
root=work/'gba'/'probe'
root.mkdir(parents=True,exist_ok=True)
core=work/'gba/engine/mgba_libretro.dll'
cfg=root/'probe.cfg'
cfg.write_text((work/'fresh/nds.cfg').read_text('utf8').replace(str(work/'fresh/saves'),str(root))+'\nvideo_scale = "3"\nvideo_windowed_scale = "3"\nvideo_vsync = "false"\naudio_sync = "false"\n',encoding='utf8')
for g in json.loads((work/'gba.json').read_text('utf8')):
    logfile=root/(g['code']+'.log')
    shot=root/(g['code']+'.png')
    with logfile.open('wb') as f:
        result=subprocess.run([str(engine/'retroarch.exe'),'-v','-c',str(cfg),'-L',str(core),'--max-frames=330','--max-frames-ss','--max-frames-ss-path='+str(shot),g['local']],cwd=engine,stdout=f,stderr=f,timeout=40,creationflags=subprocess.CREATE_NO_WINDOW)
    print(g['title'],result.returncode,[(p.suffix,p.stat().st_size,len(set(p.read_bytes()))) for p in root.glob(Path(g['local']).stem+'.*')],flush=True)
