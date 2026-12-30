"""Native DS launch/sync. Requires local installed games and owner's Tailscale SSH."""
from pathlib import Path
import base64, hashlib, json, os, subprocess as sp, sys, tempfile, time, threading, queue

ROOT=Path(__file__).resolve().parents[1]
DATA=ROOT/'data'/'native'
PORTABLE=ROOT/'PokemonCloudData'
RA=PORTABLE/'Emulators'/(ROOT/'launcher/runtime.sha256').read_text().strip()[:12]
SERVER_IP=ROOT/'.local/server-ip.txt'
CMD='cd /home/ubuntu/pokemon-cloud && docker compose exec -T -w /backend romm python -c "$(cat nds_sync.py)"'
def digest(data):
    return hashlib.sha256(data).hexdigest() if data else None

def validate(data):
    if len(data)!=524288 or len(set(data))<=2:
        raise ValueError('비어 있거나 예상과 다른 세이브입니다. 기존 저장본을 보존했습니다.')

def atomic(path,data):
    path.parent.mkdir(exist_ok=True,parents=True)
    with tempfile.NamedTemporaryFile(dir=path.parent,delete=False) as f:
        f.write(data)
        f.flush()
        os.fsync(f.fileno())
    os.replace(f.name,path)

def call(req):
    ssh=Path(os.environ['SystemRoot'])/'System32/OpenSSH/ssh.exe'
    try:
        proc=sp.run([str(ssh),'-T','-o','BatchMode=yes','-o','ConnectTimeout=6',
                     '-o','StrictHostKeyChecking=yes','ubuntu@'+SERVER_IP.read_text().strip(),CMD],input=json.dumps(req).encode(),
                    capture_output=True,timeout=38,creationflags=sp.CREATE_NO_WINDOW)
    except sp.TimeoutExpired:
        raise ConnectionError('서버 응답 시간 초과')
    if proc.returncode==255:
        raise ConnectionError('사무실 서버에 연결할 수 없습니다. Tailscale 연결을 확인하세요.')
    if proc.returncode:
        with (DATA/'logs'/'sync.log').open('ab') as out:
            out.write(proc.stderr[-1600:])
        raise RuntimeError('서버에서 저장본을 확인하지 못했습니다. 동기화를 중단하고 두 파일을 보존했습니다.')
    line=next((x for x in proc.stdout.splitlines() if x.startswith(b'PCLOUD:')),None)
    if not line: raise RuntimeError('서버 응답을 확인할 수 없습니다.')
    return json.loads(line[7:])

def decision(base,local,cloud):
    if local==cloud:return 'same'
    if local is None and cloud:return 'pull'
    if local==base['sha'] and cloud:return 'pull'
    if local and cloud==base['sha']:return 'push'
    return 'conflict'

class Game:
    def __init__(self,game):
        self.id=game['id']
        self.name=game['title']
        self.rom=ROOT/game['rom']
        self.save=PORTABLE/'Saves'/'NDS'/(self.rom.stem+'.srm')
        self.basefile=PORTABLE/'Sync'/f'{self.id}.json'
        self.backup=PORTABLE/'Backups'/str(self.id)
        self.info={'id':self.id,'rom':self.rom.name}
        self.base=json.loads(self.basefile.read_text('utf8')) if self.basefile.exists() else {'rev':None,'sha':None}
        if not self.rom.is_file() or self.rom.stat().st_size!=game['size']:raise ValueError('Pokemon Cloud에서 이 게임을 다시 설치해 주세요.')
        with self.rom.open('rb') as f:
            f.seek(12)
            if f.read(4)!=game['code'].encode():raise ValueError('게임 코드가 다릅니다.')

    def keep(self,data):
        if data:
            p=self.backup/(digest(data)+'.srm')
            if not p.exists():atomic(p,data)
            if p.read_bytes()!=data:raise IOError('백업 확인 실패')

    def local(self):
        if not self.save.exists():return b''
        data=self.save.read_bytes()
        self.keep(data)
        validate(data)
        return data

    def mark(self,obj):
        self.base={'rev':obj['rev'],'sha':obj['sha']}
        atomic(self.basefile,json.dumps(self.base).encode())

    def push(self,data):
        validate(data)
        self.keep(data)
        reply=call(dict(self.info,op='push',base=self.base,sha=digest(data),data=base64.b64encode(data).decode()))
        if reply['status'] not in ('saved','unchanged') or reply['sha']!=digest(data):
            raise RuntimeError('다른 기기에서도 저장했습니다. PC와 서버 양쪽을 보존했습니다. 저장본을 선택해야 합니다.')
        self.mark(reply)

    def sync(self):
        local=self.local()
        reply=call(dict(self.info,op='read'))
        data=base64.b64decode(reply['data'],validate=True)
        if data:validate(data)
        if reply['sha']!=digest(data):raise IOError('서버 세이브 검증 실패')
        self.keep(data)
        action=decision(self.base,digest(local),digest(data))
        if action=='conflict':
            raise RuntimeError('PC와 서버의 진행도가 다릅니다. 양쪽을 백업했습니다. 저장본을 선택하기 전에는 실행하지 않습니다.')
        if self.local()!=local:raise RuntimeError('확인 중 로컬 세이브가 변경되었습니다.')
        if action=='push':
            self.push(local)
        else:
            if action=='pull':atomic(self.save,data)
            self.mark(reply)
        return action

    def play(self):
        before=self.local()
        cfg=DATA/'config/nds.cfg'
        cmd=[str(RA/'retroarch.exe'),'-c',str(cfg),'-L',str(RA/'cores/melondsds_libretro.dll'),str(self.rom)]
        with (DATA/'logs'/f'{self.id}.log').open('wb') as log:
            result=sp.run(cmd,cwd=RA,stdout=log,stderr=sp.STDOUT)
        if result.returncode:raise RuntimeError('실행 중 오류가 발생했습니다. 세이브를 서버에 올리지 않았습니다.')
        if before and not self.save.exists():raise RuntimeError('PC 세이브가 사라졌습니다. 백업은 보존했습니다.')
        after=self.save.read_bytes() if self.save.exists() else b''
        if not before and after and len(set(after))<=2:
            self.keep(after)
            os.replace(self.save,self.backup/'empty.srm')
            return None
        if after!=before:return self.local()
        return None

def launch(game):
    import tkinter as tk
    from tkinter import messagebox
    import msvcrt
    root=tk.Tk()
    root.title('Pokémon Cloud')
    root.resizable(False,False)
    root.configure(bg='#15243e')
    root.geometry('410x142+%d+%d'%((root.winfo_screenwidth()-410)//2,(root.winfo_screenheight()-142)//2))
    root.protocol('WM_DELETE_WINDOW',lambda:None)
    root.attributes('-topmost',True)
    tk.Label(root,text=game.name,font=('맑은 고딕',14,'bold'),fg='white',bg='#15243e').pack(pady=(22,6))
    title=tk.StringVar(value='클라우드 저장 확인 중…')
    tk.Label(root,textvariable=title,font=('맑은 고딕',11),fg='#9fdbff',bg='#15243e').pack()
    tk.Label(root,text='Space  3배속     ·     X  확인     ·     Esc  종료',font=('맑은 고딕',9),fg='#ced9ed',bg='#15243e').pack(pady=(9,0))
    lock=(PORTABLE/'Sync'/'running.lock').open('a+b')
    try:msvcrt.locking(lock.fileno(),msvcrt.LK_NBLCK,1)
    except OSError:
        messagebox.showwarning('Pokémon Cloud','다른 게임이 실행 중이거나 저장 중입니다.',parent=root)
        return
    events=queue.Queue()
    response=queue.Queue()
    def task():
        try:
            try:game.sync()
            except ConnectionError as e:
                events.put(('ask',str(e)+'\n\n오프라인으로 PC 저장본을 사용하시겠어요?\n다음 실행 때 동기화를 재시도합니다.' if game.save.exists() else str(e)+'\n\n이 PC에는 저장본이 없습니다. 새 게임으로 시작할까요?'))
                if not response.get():return events.put(('close',''))
            events.put(('hide',''))
            data=game.play()
            if data:
                events.put(('show','게임 내 리포트를 서버에 저장하는 중…'))
                game.push(data)
                events.put(('done','클라우드 저장 완료'))
            else:events.put(('close',''))
        except ConnectionError:events.put(('warn','PC에 저장했습니다. 서버 전송은 다음 실행 때 재시도합니다.'))
        except Exception as e:events.put(('warn',str(e)))
    def poll():
        while not events.empty():
            op,msg=events.get()
            if op=='ask':response.put(messagebox.askyesno('Pokémon Cloud',msg,parent=root))
            if op=='hide':root.withdraw()
            if op=='show':title.set(msg);root.deiconify()
            if op=='done':
                title.set(msg);root.after(1450,root.destroy);return
            if op=='close':root.destroy();return
            if op=='warn':
                root.deiconify();messagebox.showwarning('Pokémon Cloud',msg,parent=root)
                root.destroy();return
        root.after(100,poll)
    threading.Thread(target=task,daemon=True).start()
    root.after(100,poll)
    root.mainloop()
    lock.close()

if __name__=='__main__':
    try:
        games=json.loads((DATA/'games.json').read_text('utf8'))
        game=Game(next(g for g in games if g['id']==int(sys.argv[1])))
        if '--sync' in sys.argv: print(game.sync(),game.base['rev'])
        else:launch(game)
    except Exception as error:
        if sys.stdout:raise
        import ctypes
        ctypes.windll.user32.MessageBoxW(0,str(error),'Pokémon Cloud',16)
