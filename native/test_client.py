import os,sys,tempfile,subprocess,json,hashlib
from pathlib import Path
pc=Path.home()/'Documents/Workspace/Project/Personal/pokemon-cloud'
sys.path.insert(0,str(pc/'native'))
import pc_ds as ds
items=json.loads((ds.DATA/'games.json').read_text('utf8'))
for g in items: ds.Game(g)
hg=next(x for x in items if x['id']==5)
if 'smoke' in sys.argv:
    game=ds.Game(hg)
    print('Resync:',game.sync())
    old=game.local()
    assert game.base['sha']==ds.digest(old)
    assert len(old)==524288
    orig=subprocess.run
    def bounded(cmd,**kwargs):
        info=subprocess.STARTUPINFO()
        info.dwFlags|=subprocess.STARTF_USESHOWWINDOW
        info.wShowWindow=subprocess.SW_HIDE
        append=Path(__file__).resolve().parent/'test'/'quiet.cfg'
        append.write_text('audio_mute_enable = "true"\npause_nonactive = "false"\n',encoding='utf8')
        return orig([cmd[0],'-v','-M','load-nosave','--appendconfig',str(append),'--max-frames=180']+cmd[1:],startupinfo=info,timeout=20,**kwargs)
    subprocess.run=bounded
    assert game.play() is None and game.local()==old
    print('PASS: native load without cloud write')
else:
    import base64
    base={'rev':2,'sha':'A'}
    for expected,local,cloud in [('same','A','A'),('push','B','A'),('pull','A','B'),('conflict','B','C'),('conflict','A',None),('pull',None,'C')]:
        assert ds.decision(base,local,cloud)==expected
    cloud=os.urandom(524288)
    def read(req):
        assert req['op']=='read'
        return {'rev':1,'sha':ds.digest(cloud),'data':base64.b64encode(cloud).decode()}
    ds.call=read
    with tempfile.TemporaryDirectory() as temp:
        ds.DATA=Path(temp)
        (ds.DATA/'saves').mkdir()
        game=ds.Game(hg)
        assert game.sync()=='pull' and game.local()==cloud
        assert game.sync()=='same'
        local=os.urandom(524288)
        game.save.write_bytes(local)
        cloud=os.urandom(524288)
        try:game.sync()
        except RuntimeError:pass
        else:raise AssertionError('failed conflict test')
        assert game.local()==local and len(list(game.backup.glob('*.srm')))==3
    print('PASS: all game codes, save conflicts, backups, synchronization logic')
