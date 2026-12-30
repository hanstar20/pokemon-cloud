# Pokémon Cloud 운영

## 서버

지정한 서버의 `/home/ubuntu/pokemon-cloud`에서 실행한다. 먼저 [개발 환경](../README.md)에서 설정을 생성한다. 홈 테마 변경은 [RomM 작업 노트](romm-customization.md)를 따른다. `.env`와 `private/`는 서버에만 보관한다.

```bash
FIRST_DEVICE_IP=기기주소 bash setup.sh
docker compose ps
docker compose logs --tail 30 romm
python3 devices.py
```

`setup.sh`는 최초 실행 시 DB 암호와 서명 키를 생성하고 이후 기존 설정을 사용한다. 프록시 설정을 변경했을 때는 `docker compose exec -T gate nginx -t` 확인 후 `docker compose exec -T gate nginx -s reload`로 반영한다. 정지와 재개는 `docker compose stop`, `docker compose start`를 사용한다.

## 접속 범위

nginx는 Tailscale IP <SERVER_IP>의 18981번만 수신한다. HTTPS 인증서를 쓰지 않고 Tailscale 터널 안에서 HTTP를 사용한다. 공유기와 기존 포털 설정은 그대로 둔다. 프록시는 원본 IP를 직접 확인하도록 호스트 네트워크를 쓴다. Docker 브리지에 포트를 게시하면 서버에서 출발지가 브리지 주소로 보일 수 있다. 브리지 주소 전체를 허용하지 않는다.

RomM은 127.0.0.1의 18982번에만 게시한다. DB는 내부 Docker 네트워크에서만 접근한다. 서버 자체는 신뢰 범위에 포함된다. 초기 계정을 신속히 설정하고, 기기 교체·분실 시 허용 목록과 Tailscale 등록을 갱신한다. 다른 사람에게 포털 주소나 계정을 공유하지 않는다.

## 저장 위치와 복구 준비

| 경로 | 내용 |
|---|---|
| data/library/roms 및 bios | gb, gbc, gba, nds, 3ds |
| data/assets | 세이브, 상태 저장, 스크린샷 |
| data/config | RomM 설정 |
| Docker 볼륨 pokemon-cloud_database | MariaDB 데이터 |
| Docker 볼륨 pokemon-cloud_resources | 게임 표지 등 리소스 |

보존용 백업에는 게임별 파일과 함께 DB 덤프, 설정, 서버 비밀 키를 포함하고 NAS에 따로 보호한다. 백업 연결 전에는 세이브 원본을 서버 밖에 복사해 둔다. 게임별 저장 이력만으로 디스크 손실에 대응할 수 없다.

## 확인

Windows에서 `python -m unittest discover -s tests -v`와 `.\check.ps1`를 실행한다. 웹은 200, 로그인 전 개인 API는 401 또는 403이어야 한다. 허용 목록에 없는 서버 자신의 주소로 `curl -i "http://$(cat .local/server-ip.txt):18981/"`를 실행하면 403이어야 한다.

## 처음 구성하거나 1.7 소스를 이전할 때

운영 중인 서버는 Git 복제만으로 바뀌지 않는다. 기존 설치에 새 소스를 올리는 경우 먼저 설정과 DB, 세이브, 기존 배포 파일을 별도로 백업한다. Windows PC의 `.local`을 통째로 전송하지 않는다.

1. Ubuntu에서 `umask 077`을 설정한다. 프로젝트 루트에서 `python3 tools/configure.py "$(tailscale ip -4)"`를 실행해 `.local/server-ip.txt`와 두 배포 설정을 만든다. 원본은 `compose.yaml.in`과 `gateway.conf.in`이다. 기존 파일이 다르면 먼저 비교한다.
2. 올바른 운영 서버인지 확인하고 `hostname > .local/server-name.txt`로 대상 서버 이름을 기록한다. `tailscale status --json`의 `Self.UserID`를 본인 계정과 대조한 뒤 숫자만 `.local/owner-id.txt`에 저장한다. 이 값은 Windows 클라이언트용 런처 서버가 사용한다. 로컬 웹 미리보기나 Windows 빌드에는 필요 없다.
3. 첫 설치에서만 `FIRST_DEVICE_IP`를 본인 PC의 실제 Tailscale 주소로 지정한다. `python3 devices.py set`은 전체 허용 목록을 교체하므로 기존 기기도 포함한다. 기존 `.env`와 `private/allow.conf`를 보존한다.
4. 기본 `setup.sh`는 RomM과 게이트웨이를 구성한다. Windows 연동에는 별도 `launcher/worker.yaml`과 `launcher/pokemon-cloud-launcher.service`가 필요하다. 기존 서버의 `launcher/games.json`, 프로필, 런타임 파일, `launcher/ipc/`, 게임 라이브러리와 RomM DB ID 대응을 검증한다. 빈 DB에 운영 카탈로그를 그대로 적용하지 않는다.
5. 기존 설치에서 워커 상태는 `docker compose -f compose.yaml -f launcher/worker.yaml ps`, 런처 상태는 `systemctl --user status pokemon-cloud-launcher`로 확인한다. 18983 포트의 런처 API는 Tailscale 인터페이스 전용으로 유지한다. 웹 테마 작업만으로는 워커와 런처 서비스 변경이 필요 없다.
