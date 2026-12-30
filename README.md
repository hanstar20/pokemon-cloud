# Pokemon Cloud

개인용 RomM 라이브러리와 Windows 포터블 런처를 연결한다. 게임은 PC에서 실행하고 게임 내 레포트만 서버와 동기화한다. 현재 기준은 **Windows 1.7 · RomM 5.5.2**다. Android 전용 앱은 보류 중이다.

**[RomM 커스텀 작업 노트](docs/romm-customization.md)** · [Windows 사용법](launcher/Pokemon-Cloud-Windows.md) · [서버 운영](docs/operations.md)

## 다른 PC에서 화면 작업 시작하기

Git과 Python 3.10 이상을 설치하고 아래 명령을 실행한다. 로컬 미리보기에는 로그인이나 서버 접속이 필요 없다.

```powershell
git clone https://github.com/hanstar20/pokemon-cloud.git
Set-Location pokemon-cloud
python tools/preview.py
```

[낮 화면](http://127.0.0.1:8765/?theme=day)과 [밤 화면](http://127.0.0.1:8765/?theme=night)을 열고 `portal/ui/`를 수정한 뒤 새로 고친다. 기본 주소에서는 기기 시각에 따라 테마가 바뀐다. 화면용 데이터는 가상이며 게임 표지는 복원 전까지 기본 그림으로 표시된다. Ctrl+C로 종료한다.

**다음 작업**은 로그인과 리프그린 상세 페이지의 낮·밤 시안 네 장이다. 운영 반영 전에 화면을 먼저 검토한다. [현재 구현 범위와 시안 기준](docs/romm-customization.md)을 참고한다.

## 표지 복원과 Windows 빌드

1. 본인 Tailscale에 연결해 기존 RomM의 **PC 런처 다운로드 → 실행 파일 EXE**를 받는다. 이 저장소에서는 원본 1.7을 기준으로 리소스 해시를 검증한다.
2. Windows PowerShell 5.1로 아래 명령을 실행한다. `-Launcher`에는 내려받은 원본 경로를 지정한다. 스크립트는 EXE를 실행하지 않고 표지, 런처 이미지, 카탈로그, mGBA 묶음만 복원한다. 다른 내용의 기존 파일은 덮어쓰지 않는다.
3. 런처를 빌드하려면 .NET SDK와 .NET Framework 4.8이 설치된 64비트 Windows에서 서버의 Tailscale IPv4를 입력한다. 복원한 원본 EXE는 다음 빌드를 위해 개인 저장소에 별도 보관한다.

```powershell
powershell.exe -NoProfile -File .\tools\restore.ps1 -Launcher "$env:USERPROFILE\Downloads\PokemonCloud.exe"
$serverIp = Read-Host 'Server Tailscale IPv4'
python tools/configure.py $serverIp
powershell.exe -NoProfile -File .\launcher\build.ps1
python launcher/package_portable.py
```

실행 파일과 포터블 ZIP은 `launcher/` 안에 생성된다. 빌드와 Git push는 운영 서버 배포와 별개다. 일반 플레이만 할 PC에서는 개발 도구 없이 RomM에서 포터블 ZIP을 받으면 된다.

## 구성과 테스트

| 경로 | 역할 |
| --- | --- |
| `portal/` | 다운로드 페이지와 RomM 홈 UI |
| `gateway.conf.in`, `compose.yaml.in` | nginx와 Docker Compose 원본 템플릿 |
| `tools/configure.py` | 로컬 주소 파일과 두 배포 설정 생성. 변경된 설정은 기본적으로 덮어쓰지 않음 |
| `launcher/Main.xaml`, `Main.cs`, `Cloud.cs` | WPF 화면, 키와 배속, 설치, 세이브 동기화 |
| `launcher/server.py`, `worker.py`, `rom_sync.py` | 비공개 런처 API와 RomM 세이브 연동 |
| `native/` | 초기 DS 전용 유틸리티. 현재 런처 개발은 `launcher/`에서 진행 |

```powershell
python -m unittest discover -s tests -v
python launcher/test_cartridges.py
node --check portal/portal.js
node --check portal/ui/library.js
```

마지막 두 명령은 Node.js를 사용한다. Linux에서는 추가로 `python3 launcher/test_romm.py`를 실행해 심볼릭 링크와 경로 검증을 확인한다. `launcher/api_test.py`와 `check.ps1`은 실제 서버를 조회하므로 로컬 테스트와 구분한다.

## 저장소 경계

- ROM, 패치, BIOS, 레포트, 상태 저장, 에뮬레이터, 설치본과 백업은 개인 환경에만 보관한다. Git은 게임 데이터 백업 용도가 아니다.
- `.env`, `.local/`, `private/`, `data/`, `PokemonCloudData/`, `launcher/games.json`, `launcher/profile.json`과 생성된 설정은 커밋하지 않는다. 공개 변경 전 `git diff --cached --stat` 및 `git diff --cached`로 검토한다.
- 공개 소스에 운영 IP, Tailscale 사용자 ID, 실제 계정 정보, 세이브나 인증 정보를 넣지 않는다. 서버 변경 시 [운영 문서](docs/operations.md)를 확인한다.

개인 프로젝트이며 공식 Pokémon 서비스와 무관하다. UI 스프라이트 출처는 [PokéAPI sprites](https://github.com/PokeAPI/sprites)이며 게임 및 그래픽의 권리는 각 권리자에게 있다.
