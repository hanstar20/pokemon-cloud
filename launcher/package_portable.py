"""Build from the clean executable only. Never include the PC's data folder."""
from pathlib import Path
import zipfile,hashlib
here=Path(__file__).resolve().parent
exe=here/'PokemonCloud.exe'
guide="""Pokemon Cloud  ·  Windows 64비트

1. ZIP 전체를 쓰기 가능한 폴더에 압축 해제해 주세요.
2. 본인 계정으로 Tailscale에 연결하고 PokemonCloud.exe를 실행하세요.
3. 게임을 선택하고 '설치 후 실행'을 누르면 필요한 엔진과 ROM을 내려받습니다.
4. 게임에서 레포트를 저장한 후 에뮬레이터를 종료하고 동기화 완료를 확인하세요.

팬게임 탭의 가이아, 글레이즈드, 언바운드는 한글 패치가 적용된 상태로 내려받습니다.
레포트는 PokemonCloudData 안의 Saves / FanGames 아래에 작품별로 저장됩니다.
이 폴더에는 게임, 개인 설정, 세이브가 들어 있지 않습니다.
기존 포터블 버전을 업데이트할 때는 게임과 런처를 닫고 실행 파일만 교체하세요.
다른 위치로 이동할 때는 PokemonCloudData와 실행 파일을 함께 옮기세요.
"""
dest=here/'PokemonCloud-Portable.zip'
tmp=dest.with_suffix('.zip.tmp')
with zipfile.ZipFile(tmp,'w',compression=zipfile.ZIP_DEFLATED) as z:
    z.write(exe,'Pokemon Cloud/PokemonCloud.exe')
    z.writestr("Pokemon Cloud/시작하기.txt",guide.replace('\n','\r\n').encode("utf-8-sig"))
    for name in ['ROMs','Saves','ROMs/FanGames','Saves/FanGames','Backups','Emulators','Settings','Sync','Screenshots','States']:
        z.writestr('Pokemon Cloud/PokemonCloudData/'+name+'/',b'')
with zipfile.ZipFile(tmp) as z:
    assert not z.testzip() and z.read('Pokemon Cloud/PokemonCloud.exe')==exe.read_bytes()
    assert len([i for i in z.infolist() if not i.is_dir()])==2
tmp.replace(dest)
print(hashlib.sha256(dest.read_bytes()).hexdigest())
