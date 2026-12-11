# Easy PXE 빌드 가이드

## 1. 기본 원칙
- 빌드 전에 저장소의 최신 변경 사항과 이 문서를 확인합니다.
- 본앱은 소스가 공개되어 있는 pxesrv를 토대로 인터페이스만 바꾸는 것으로 한다. 전체 파일의 크기를 최소화하기 위해, 한글과 영문만 지원한다.
- 버전 번호는 빌드 성공 여부와 상관없이 무조건 0.01씩 증가시킨다.
- js_choipd_icon.png Ryoo jaesang & 최피디

- 모든 앱은 버전 업데이트를 위해 서명키를 보존한다.(서명키가 존재할 경우)
- 로그를 전송 받으면 바로 그내용을 토대로 수정하여 다음 빌드를 한다.
- 아래 문구의 입력이 있으면 현재가지의 대화내용을 바탕으로 수정하여 한번의 확인만 묻고 빌드한다.
- 빌드시작, 고고고, 고고, 돌격앞으로, 고고씽...등의 합성어
- 빌드가 실패되면 해결책을 바로 마련해서 성공할 때까지 다시 빌드한다.

## 2. 빌드 절차
프로젝트의 기술 스택이 확인되면 아래 항목을 실제 명령으로 채웁니다.
- 산출물: GitHub Actions artifacts

일반적인 진행 순서:
1. 의존성 복원 및 설치
2. 정적 검사 및 컴파일
3. 자동 테스트 실행
4. 실행 파일 또는 배포 패키지 생성
5. 생성된 파일의 실행 및 기본 기능 확인
6. PXE 환경에서 네트워크 부팅 흐름 검증
7. 결과와 로그를 저장소에 기록

## 3. PXE 기능 테스트 시 주의 사항
- 실제 운영망보다 격리된 테스트 네트워크를 우선 사용합니다.
- 기존 DHCP 서버와 PXE 서버의 역할 및 옵션 충돌을 확인합니다.
- 테스트 전에 DHCP, Proxy DHCP, TFTP, HTTP 등의 사용 여부를 확인합니다.
- 부팅 클라이언트의 BIOS/UEFI 모드와 아키텍처를 구분해 시험합니다.
- 부팅 파일 경로, 네트워크 연결, 이미지 무결성 및 로그를 확인합니다.
- 실제 장비에 적용하기 전 복구 가능한 테스트 환경에서 검증합니다.

## 4. 버전 및 배포 관리
- 정식 버전은 성공적으로 빌드하고 기본 검증까지 통과한 경우에만 증가시킵니다.
- 실패한 빌드는 정식 버전 번호를 소비하지 않습니다.
- 앱 표시 버전, 실행 파일 버전, 설치 패키지 버전 및 ZIP 파일 버전을 일치시킵니다.
- 배포 파일명에도 버전을 표시합니다.
- 배포 시 변경 사항, 테스트 결과, 알려진 문제 및 빌드 날짜를 기록합니다.
- 버전 체계는 첫 번째 정상 빌드 전에 프로젝트 상황에 맞게 확정합니다.

## 5. 빌드 실패 기록
실패할 때마다 다음 항목을 `feedback.md` 또는 별도 빌드 로그에 남깁니다.
- 시도한 버전 또는 빌드 식별자
- 커밋 또는 소스 기준점
- 실행한 빌드 명령
- 오류 메시지와 로그
- 실패 원인
- 수정 내용
- 재빌드 및 검증 결과

## 6. 빌드 완료 보고
빌드 완료 시 다음을 보고합니다.
- 결과: 성공 / 실패
- 버전:
- 빌드 날짜:
- 주요 변경 사항:
- 테스트 결과:
- 산출물:
- 알려진 문제:

## 6. 문서 갱신
실제 빌드 결과에서 명령, 산출물 경로 또는 SDK 요구 사항이 다르게 확인되면 검증된 결과를 기준으로 이 문서를 갱신합니다.


## 7. 공통 로그 시스템 기준
- 앱에는 로그 전송 버튼을 제공하며, 최소한의 조작으로 프로젝트 GitHub 저장소의 전용 로그 폴더에 자동 등록합니다.
- 전송에 실패해도 로컬 원본 로그는 보존합니다.
- 로그 전송 기능은 별도 테스트 항목으로 검증하며, 실제 전송 성공 전까지 완료로 표시하지 않습니다.

## 8. Artifact 
- x64용만을 우선적으로 개발하며 한번의 압축해제로 바로 앱이 실행할수이도록 여러번 압축하지 않는다.
- 안드로이드용은 x64용의 개발이 완료된 후에 한다.


## EasyPXE 버전 체계 확정
- 새 버전 체계는 1.01부터 시작했으며, 1.10 성공 빌드 이후 다음 빌드 기준은 1.11이다.
- 1.11 빌드가 실패하면 정식 버전 번호를 소비하지 않고, 수정 후 같은 버전으로 재빌드한다. 성공 빌드가 확인된 뒤에만 다음 번호로 올린다.
- 이전 0.13 계열 번호로 되돌리지 않는다.
- Casper Ubuntu/Debian Live 부팅에는 ip=dhcp, boot=casper, netboot=url, url= 및 ISO 크기 기반 ramdisk_size를 사용한다. RHEL 계열에는 Casper 인자를 적용하지 않는다.


## 1.11 Bodhi ATI 그래픽 호환성 실험
- Bodhi 전용 Casper 인자에 `nomodeset`을 추가해 구형 ATI Radeon Xpress 1250 계열에서 커널 모드 설정 충돌 가능성을 분리 시험한다.
- `root=/dev/ram0` 및 `ramdisk_size=2500000`은 1.10 실험값을 유지한다. TFTP에서 실제 전달되는 boot.ipxe와 HTTP fallback 인자를 동일하게 유지한다.
- `nomodeset`은 그래픽 KMS를 비활성화하는 시험 옵션이며, `interrupt took too long`의 원인이 그래픽이라고 확정하는 것은 아니다. `acpi=off`는 이번 시험에 포함하지 않는다.
- 다른 ISO 프로파일과 HTTP 전송 구현은 변경하지 않는다. CI 성공과 실제 R60 부팅 성공은 별도로 기록한다.

## EasyPXE 1.50 자동 이미지 분석 구조
- 사용자가 ISO/WIM/ESD 파일을 선택하면 서버 연결 준비 단계에서 파일명과 무관하게 이미지 내부 구조를 분석한다.
- OS 이름, 버전, 아키텍처 및 부팅 구조를 화면에 표시한다. 확인되지 않은 항목은 추측하지 않고 미확인으로 표시한다.
- ISO는 서버의 임시 작업 폴더에 마운트하고 내부 파일을 추출한다. 원본 이미지는 수정하거나 클라이언트에 통째로 전송하지 않는다.
- Linux는 Debian/Ubuntu 계열을 우선한다. Casper 및 Debian Live 구조에서 커널, initrd, filesystem.squashfs를 확인한다.
- Windows ISO/WIM/ESD는 DISM 메타데이터와 설치 미디어 구조로 제품명·버전·빌드를 식별한다. XP/98은 레거시 설치 미디어 마커로 구분한다.
- 서버는 이미지 분석과 필수 파일 준비가 성공한 뒤에만 실행한다.
- 1.50은 새 구조의 첫 구현이다. CI 빌드, 자동 분석 결과, 실제 PXE 부팅은 각각 별도로 검증한다.
- 1.50의 Linux fetch 방식은 ISO 전체 대신 filesystem.squashfs 파일을 요청하는 1차 구현이다. 이는 NFS/SMB처럼 파일시스템 블록을 완전한 온디맨드로 마운트하는 것과 동일하지 않다. 저메모리 네트워크 마운트는 별도 검증 과제로 남긴다.
- Windows 전용 PXE 부팅, XP/98 레거시 부팅은 자동 식별·파일 준비와 구분해 지원 완료를 보고한다.


## 1.51 단일 작업 버튼 및 준비 단계 분리
- 부팅 이미지 선택은 별도 "찾기" 버튼으로 유지하고, 압축 해제/서버 연결/연결 해제를 단일 상태 버튼으로 통합한다.
- 상태 전이: 이미지 미선택(비활성) → 이미지 선택("압축풀기") → 이미지 준비 성공("서버 연결") → 서버 실행("연결 해제") → 연결 해제("서버 연결").
- 이미지 분석 및 임시폴더 준비는 서버를 열기 전에 별도로 완료한다. 진행 창에서 실제 파일 복사량 기반 진행률을 표시한다.
- 기존 다이렉트/공유기 화면과 상태·전송·실시간 로그 UI는 최대한 유지한다.


## 1.52 저장된 이미지 선택 복원
- 저장된 이미지 경로를 앱 시작 시 복원한 경우에도 "압축풀기" 버튼이 활성화되도록 한다.
- 초기 안내 문구와 OS 분석 안내를 새 단일 버튼 흐름에 맞춘다.


## 1.53 화면 간격 및 기존 이미지 캐시
- 화면에서 단계별 랜 케이블/번호 안내 문구를 제거한다.
- 로고와 앱 제목을 위로 이동해 타이틀바와의 간격을 줄인다. "네트워크 부팅 서버"는 제목 오른쪽 같은 줄에 배치한다.
- 이미지 경로 칸을 넓히고 단일 상태 버튼 폭을 줄인다.
- 이전에 성공적으로 추출한 이미지는 원본 경로·크기·수정 시각을 조합한 지문과 성공 manifest로 식별한다. 앱 시작 시 캐시가 유효하면 재추출하지 않고 "서버 연결" 상태로 복원한다.
- 이미지마다 캐시 폴더를 분리하고, Linux 재사용 시 해당 이미지의 커널/initrd를 PXE 부팅 폴더에 복원한다.


## 1.56 Linux NFS and Windows PE network boot profiles
- Replace the unsupported Casper `fetch=filesystem.squashfs` path. Ubuntu Casper recognizes `netboot=nfs`, `nfsroot=` and `nfsopts=`; Debian live-boot also supports NFS network mounts. The server exports the prepared ISO root over NFSv3 so the client reads files on demand rather than copying the squashfs image into RAM.
- Bundle WinNFSd 2.4.0 for Windows-hosted NFSv3 service. Bind it to the selected PXE server IPv4 address and export the prepared image root as `/images`. Stop the child process when the PXE server stops. Add a temporary Windows Firewall application rule for the NFS server executable.
- Add official iPXE wimboot to the x64 package. For Windows PE ISO images containing `boot/BCD`, `boot/boot.sdi` and `sources/boot.wim`, generate a wimboot script and serve these files over HTTP. Other Windows/legacy media remain unsupported until their own boot profiles are implemented.
- Update all version labels and artifact names to 1.56. CI success is not proof of physical PXE boot; Bodhi, HamoniKR, Zorin and Windows PE still require client tests.


### 1.56 WinNFSd 프로세스 유지 및 준비 확인 보완
- WinNFSd 2.4.0은 NFS RPC 서비스 시작 후 표준 입력을 읽는 대화형 명령 루프를 유지한다. 숨김 프로세스의 표준 입력을 연결하지 않으면 EOF로 즉시 종료할 수 있으므로, `RedirectStandardInput=true`로 실행하고 StandardInput을 프로세스 종료까지 열어 둔다.
- stdout/stderr는 비동기 수집하여 앱 활동 로그에 남긴다. 단순히 프로세스가 500ms 살아 있는지만 확인하지 않고, 공식 서버 시작 출력 `Listening on`을 최대 8초 대기하여 NFS 준비 완료를 판정한다. 프로세스 조기 종료/준비 시간 초과는 실패 처리한다.
- 실제 NFS 마운트와 PXE 클라이언트 부팅 검증은 별도이며, 성공 확인 전 완료로 표시하지 않는다.


## 1.58 WinNFSd Portmap 충돌 진단
- 1.57 사용자 실기동 결과: PXE 서버 시작 실패. 가장 최근에 전송된 진단 로그(앱 버전 1.56)에는 WinNFSd가 "Portmap daemon starts failed."를 출력한 뒤 종료한 기록이 있음. 1.57 재시험의 별도 진단 로그는 아직 확보되지 않았으므로 동일 원인으로 단정하지 않는다.
- WinNFSd는 Portmap TCP/UDP 111, NFS TCP/UDP 2049, Mount TCP/UDP 1058 포트를 사용한다. Portmap 시작 실패는 해당 포트의 선점 또는 소켓 바인딩 실패와 연관될 수 있다.
- WinNFSd가 Portmap 시작 실패를 출력하면 netstat -ano로 세 포트의 TCP/UDP 점유 PID를 조회하고, 가능한 경우 프로세스 이름과 실행 경로를 앱 활동 로그에 기록한다. 외부 프로세스는 자동 종료하지 않는다.
- CI 성공과 별개로 사용자 로그에서 실제 점유 프로세스 및 NFS 마운트/PXE 부팅을 확인한다.


## 1.59 WinNFSd Portmap 숨은 포트 예약 진단
- 1.58 사용자 실기동 로그에서 앱 버전 1.58임을 확인했으며, 이미지 준비 및 DHCP/TFTP/HTTP 시작 뒤 WinNFSd가 `Portmap daemon starts failed.`를 출력하고 종료함.
- `netstat -ano`에서는 TCP/UDP 111, 2049, 1058의 점유 프로세스가 발견되지 않음. 따라서 일반적인 리스닝 프로세스 충돌로 단정하지 않음.
- Windows HNS/Hyper-V/WinNAT의 포트 제외 예약은 리스닝 프로세스가 없어도 bind를 막을 수 있으므로, 실패 시 IPv4/IPv6 TCP/UDP excludedportrange와 HNS/WinNAT/VMCompute/VMMS 서비스 상태를 진단 로그에 수집한다.
- 예약 범위와 NFS 포트가 실제로 겹치는지 확인하기 전에는 HNS/WinNAT/Hyper-V 서비스를 자동 중지하거나 시스템 네트워크 설정을 변경하지 않는다.

## 1.60 WinNFSd 소켓 바인딩 사전 진단
- 1.59 사용자 로그 logs/EasyPXE_20261209_055354_116_e16f48b9.txt에서 앱 버전 1.59 및 Windows 10.0.18363.0을 확인. Bodhi 7.0 이미지 준비와 DHCP/TFTP/HTTP 시작은 성공했으나 WinNFSd가 Portmap daemon starts failed.를 출력하고 종료 코드 0으로 종료함.
- IPv4/IPv6 excludedportrange에는 TCP 5357/8080만 보였고 NFS 관련 111/2049/1058은 포함되지 않음. HNS/VMCompute/VMMS는 설치되어 있지 않고 WinNAT은 STOPPED. netstat에서도 세 포트의 점유 PID가 발견되지 않음. 따라서 1.59 로그로는 HNS/포트 예약 또는 일반 리스닝 프로세스 충돌을 원인으로 확인할 수 없음.
- 1.60에서는 WinNFSd 실행 직전 동일한 서버 IP에서 TCP/UDP 111, 2049, 1058 각각의 bind 가능 여부를 앱 내부에서 사전 점검하고 SocketErrorCode/NativeErrorCode를 기록한다. IPv4 인터페이스 주소 상태도 함께 수집한다.
- 사전 점검은 포트를 잠시 열었다가 즉시 해제하는 진단이며, 다른 프로세스 종료나 Windows 네트워크 설정 변경은 하지 않는다.
- 1.60 CI 성공 여부와 실제 WinNFSd/NFS 마운트/PXE 부팅 성공 여부는 별도로 기록.

## 1.61 이미지 캐시 및 다이렉트 IP 검증
- 기존 압축 해제본 재사용 시 manifest의 원본 ISO 경로/크기/수정 시간뿐 아니라 Linux 커널, initrd, filesystem.squashfs의 파일 크기와 SHA-256을 재검증한다. Windows PE는 BCD, boot.sdi, boot.wim을 검증한다. 누락·크기 불일치·해시 불일치는 캐시 무효로 처리해 다시 추출한다.
- 다이렉트 연결에서 192.168.77.1 설정 명령이 성공했다는 사실만으로 IP 적용 완료로 판단하지 않는다. 선택한 네트워크 어댑터에 해당 주소가 실제로 나타날 때까지 최대 10초 확인하고, 확인되지 않으면 어댑터의 현재 IP 설정을 기록하고 PXE 서비스 시작을 중단한다.


## 1.62 실제 네트워크 주소 확인
- 직접 연결 IP는 .NET의 NetworkInterface 캐시만으로 확인 완료 처리하지 않는다. 선택한 어댑터의 netsh 주소 목록에서 정확한 IP 문자열을 확인하고, 해당 IP에 실제 소켓 bind가 성공해야 한다.
- NFS 실행 직전에도 주소와 소켓 bind를 재확인한다. 누락 시 주소 재등록 후 제한 시간 동안 재시도하고, 실패하면 NFS 시작을 중단한 뒤 기존 DHCP 설정을 복구한다.
- NFS/실제 PXE 클라이언트 부팅 성공은 사용자 로그와 실기동 시험으로 별도 확인한다.


## 1.63 WinNFSd readiness
- Do not rely solely on redirected stdout containing the literal "Listening on". WinNFSd may buffer console output when redirected.
- Verify the WinNFSd process owns TCP LISTENING and UDP endpoints for RPC ports 111, 2049, and 1058 on the selected server address (wildcard listener accepted). Poll up to 15 seconds, then log PID-specific netstat rows and fail safely.
- A successful readiness check confirms server sockets only; NFS client mount and real PXE boot remain separate acceptance tests.


## 1.63 release
- All UI, assembly, informational, workflow and artifact version strings must be 1.63.
- NFS readiness is verified from WinNFSd PID-owned TCP/UDP RPC sockets, not solely from redirected console text.
- Successful CI build is not proof of a successful client-side NFS mount or Bodhi PXE boot.


## 1.64 DHCP/TFTP/HTTP/NFS 요청 추적
- DHCP 수신 패킷은 유효성 검사 전부터 출발지 IP/포트, 길이, BOOTP 헤더, XID 및 MAC을 기록한다. 메시지 유형(DISCOVER/REQUEST 등), 응답 OFFER/ACK 송신 및 제외 사유도 기록한다.
- TFTP RRQ/파일명/클라이언트/옵션/전송 완료 및 오류를 기록한다.
- HTTP 요청 경로/클라이언트/상태/파일 전송 진행·완료·중단을 기록한다.
- WinNFSd stdout/stderr와 프로세스 종료를 수집한다. RPC 소켓 준비는 NFS 클라이언트 마운트 성공과 구분한다.
- 진단 로그에 인증 토큰이나 불필요한 개인정보를 기록하지 않는다.
- 1.64 합격 기준은 x64 빌드/ZIP 검증 및 단계별 로그 구현 확인이며, 실제 PXE 부팅은 사용자 실기동 로그로 별도 판정한다.


## 1.65 DHCP 미수신 진단
- 1.64 사용자 로그에서 서버 서비스는 정상 준비됐으나 DHCP 수신 패킷이 한 건도 없었다. 1.65에서는 DHCP UDP 소켓의 실제 바인딩 주소/브로드캐스트 설정, 선택 어댑터의 링크 및 IPv4 구성, Windows 방화벽 프로필과 EasyPXE 인바운드 규칙의 실제 상태를 로그로 확인한다.
- 방화벽 명령 실행 결과와 실제 등록 규칙을 별도로 기록한다. 네트워크 설정은 읽기 전용으로 진단하며 임의 변경하지 않는다.
- CI 성공은 PXE 클라이언트 DHCP 수신 및 실제 부팅 성공과 구분한다.


## 1.66 build
- Build the latest 1.65 network/firewall diagnostic source as 1.66.
- Keep every visible, assembly, diagnostic-log, workflow, package and artifact version string aligned at 1.66.
- Windows x64 only; one-extraction portable package with EasyPXE.exe at the top level and BootFiles/Resources folders.
- Advance to 1.67 only after a successful build and baseline package validation. A failed attempt remains 1.66.


## 1.67 서버 준비·서버 연결·서버 해제 단계
- 기존 UI의 "압축풀기" 표기를 "서버 준비"로 변경한다. 이미지 분석과 필요한 파일의 추출·캐시 준비 작업을 이 단계에 포함한다.
- 이미지 준비가 성공하면 주 동작 버튼은 "서버 연결"로 바뀌며, 이를 누르면 네트워크 어댑터 확인, 부팅 구성, 방화벽 규칙 및 PXE 서비스 시작을 수행한다.
- PXE 서버가 실행 중일 때 버튼은 "서버 해제"로 표시한다. 이를 누르면 PXE/NFS 프로세스와 임시 방화벽 규칙을 정리하고, 변경했던 네트워크 주소를 복구한다.
- 서버 해제 후 준비된 이미지가 유지되면 버튼은 "서버 연결", 준비 데이터가 없으면 "서버 준비"로 돌아간다.
- 버튼, 진행 창 제목·단계, 안내 문구 및 활동 로그의 사용자 노출 용어를 동일하게 맞춘다. 내부 파일 추출 동작 자체는 변경하지 않는다.
- 모든 앱/어셈블리/정보창/진단 로그/workflow/artifact 버전을 1.67로 정렬한다. 실패 빌드는 1.67을 유지한다.


## 1.68 NFS 요청 집계 및 서버 프로세스 생존 진단
- 1.67 사용자 로그 `logs/EasyPXE_20261209_231928_011_d4efa493.txt` 확인: 앱 버전 1.67, Windows 10.0.18363.0, Bodhi 7.0 ISO. NFSv3 요청이 WinNFSd까지 도달했고 initrd 및 여러 메타데이터 파일 READ가 기록됨. `casper/filesystem.squashfs`는 GETATTR만 확인되고 READ는 기록되지 않아, squashfs 본문 읽기 시작 여부가 미확인 상태임.
- 이 로그만으로 NFS 서버 프로세스 종료 또는 클라이언트의 squashfs 실패 원인을 확정하지 않는다. 서버 프로세스의 실제 종료 이벤트와 종료 코드를 별도로 기록한다.
- WinNFSd의 개별 READ/GETATTR/ACCESS 로그가 UI 활동 목록에 매 요청마다 쌓여 최근 100개 항목을 덮어쓰고, 각 항목 추가 때마다 전체 목록 문자열 폭을 다시 계산하던 코드를 확인했다. 대량 로그가 UI 메시지 큐를 밀어 응답없음처럼 보이게 할 수 있으므로, 일반 NFS 요청은 5초 단위 집계로 표시하고 squashfs READ/GETATTR 건수는 별도로 집계한다. UI 목록 폭 계산은 새 항목 하나만 측정한다.
- WinNFSd 비정상 종료 감지 시 PID와 종료 코드를 활동 로그 및 상태 영역에 표시한다. 서버 해제에 의한 정상 종료는 비정상 종료로 기록하지 않는다.
- 리디렉션된 표준 출력 이벤트가 시작 메서드 종료 후 도착할 수 있으므로, 메서드 종료 시 폐기되는 readiness 이벤트 객체에 뒤늦게 접근하는 구조를 제거한다. RPC 포트 소유 상태를 폴링해 초기 준비를 판정한다.
- 모든 앱/어셈블리/정보창/진단 로그/workflow/package/artifact 버전을 1.68로 정렬한다. Windows x64만 빌드한다. CI 성공과 실기동 NFS/클라이언트 부팅 성공은 별도로 판정한다.
- Build result: SUCCESS (Actions run #299, run ID 48432980284; commit 42bf47290a5474d090f3064c2795037e64de2ebc). Artifact: EasyPXE-1.68-x64 (artifact ID 16347861342). ZIP contents and version strings verified; physical PXE boot remains pending.


## Easy PXE 2.0 메이저 전환
- 1.68은 마지막 1.x 기준 성공 빌드로 보존하고, 다음 개발 기준 버전은 2.0이다.
- 제품 방향은 Easy PXE 자체가 네트워크 부팅용 Ventoy 역할을 하는 구조다. Windows x64 서버 앱이 ISO/WIM 폴더를 자동 검색하고, PXE 클라이언트에 Easy PXE 브랜딩의 동적 부팅 메뉴를 제공한다.
- 기존 단일 이미지 선택/추출 중심 구조를 2.0의 기본 경로로 삼지 않는다. 원본 ISO를 보존하고, 공통 네트워크 부팅 계층을 우선 검증한다.
- ISO 직접 부팅은 공식 iPXE HTTP SAN(sanboot) 경로를 우선 프로토타입으로 검증하되 HTTP Range 지원이 필수다. 모든 ISO/BIOS/UEFI 호환성을 가정하지 않고 실기기 테스트 결과를 기록한다.
- WIM은 ISO와 다른 Windows 부팅 구성요소가 필요하므로 별도 경로로 구현한다. WIM 단독 파일은 필요한 BCD/boot.sdi/boot.wim 등 구성요소를 확인하기 전 부팅 가능하다고 표시하지 않는다.
- NBD/iSCSI/NFS/SMB는 필요성과 클라이언트 초기화 조건을 확인한 뒤 도입한다. Ventoy/iVentoy 독점 코드·바이너리는 복사하지 않는다.
- 구현 세부 및 단계별 합격 기준은 EASYPXE_2.0_ARCHITECTURE.md를 따른다.
- Windows x64 only, one-extraction portable package, top-level EasyPXE.exe with BootFiles/Resources. 앱/어셈블리/정보창/로그/workflow/package/artifact 버전은 모두 2.0으로 일치시킨다.


## Easy PXE 2.0 멀티부팅 구현 및 검증 기준
- 기본 앱 흐름은 ISO/WIM 폴더 선택 → 하위 폴더 포함 카탈로그 검색 → 서버 연결이다. 개별 ISO를 선택해 압축 해제하는 기존 1.x 흐름을 2.0 기본 동작으로 사용하지 않는다.
- 원본 ISO/WIM은 수정하거나 전체 압축 해제하지 않는다. 카탈로그 ID는 상대 경로·크기·수정 시각으로 생성하며, HTTP 요청은 카탈로그 ID를 통해서만 원본 ISO에 매핑한다.
- BIOS/UEFI iPXE 진입 후 TFTP boot.ipxe가 HTTP 동적 메뉴를 chain-load한다. ISO는 HTTP Range 기반 iPXE SAN 부팅을 1차 프로토타입으로 사용한다.
- HTTP SAN 호환성은 ISO 및 펌웨어마다 다를 수 있다. CI 성공 또는 메뉴 표시만으로 ISO 부팅 지원을 선언하지 않는다.
- WIM은 카탈로그 표시와 Windows PE 부팅 지원을 구분한다. BCD, boot.sdi, boot.wim, wimboot 등 필수 구성요소를 확인하지 못한 WIM은 부팅 가능으로 표시하지 않는다.
- 검증 단계: (1) 폴더/하위 폴더 카탈로그 (2) BIOS/UEFI PXE DHCP 및 TFTP chain-load (3) HTTP 메뉴 표시 (4) ISO HEAD/Range 및 대용량 전송 (5) 실제 SAN 부팅 (6) Windows PE 전용 경로.
- 실제 클라이언트 테스트 전까지 2.0은 프로토타입이며, Bodhi/Slax/HamoniKR/Zorin/Windows PE의 성공 여부를 추정하지 않는다.


## Current Easy PXE build rule override (2026-12-10)
- This current rule supersedes older historical versioning notes below: every build attempt consumes exactly +0.01, whether the build succeeds or fails. A retry is another build attempt and increments again.
- Keep application title, About dialog, diagnostic log, assembly/file version, workflow display name, portable package folder and artifact name synchronized for each attempt.
- Current source version at this rule's adoption: 2.02; next build attempt: 2.03.
- Default desktop window should fit low-resolution laptop screens; current target is 900×650 with 760×560 minimum, subject to visual verification.


## 2.04 로그 전송 상태 표시 및 버전 규칙 갱신
- 로그 전송 버튼 왼쪽에 최근 로그 전송 상태를 표시한다. 전송 성공 전에는 `최근 로그: 미전송`을 표시하고, GitHub 업로드가 성공한 뒤에만 실제 파일명으로 갱신한다.
- 최근 성공 파일명은 `%LOCALAPPDATA%\\EasyPXE\\last-log-upload.txt`에 저장해 앱 재시작 후에도 복원한다. 업로드 실패/취소 시 기존 성공 기록을 유지한다.
- 사용자 변경 규칙: 앞으로 빌드를 시도할 때마다 성공/실패와 관계없이 버전을 반드시 0.01씩 올린다. 이전의 성공한 빌드에서만 버전을 올리는 규칙은 폐기한다. 이번 시도 버전은 2.04이며 앱/어셈블리/정보창/진단로그/workflow/artifact 문자열을 일치시킨다.


## Easy PXE 2.05 로그 기반 TFTP 수정 및 클라이언트 MAC 허용 목록
- Samsung R60 Legacy BIOS 로그에서 DHCP는 정상이나 실제 TFTP RRQ의 OACK 이후 클라이언트가 연결을 종료했다. TFTP 전송 소켓이 0.0.0.0에 바인딩되어 응답 출발지 IP가 PXE 서버 IP와 달라질 수 있는 코드를 확인했다.
- TFTP 전송용 UDP 소켓을 선택된 서버 IPv4 주소와 임시 포트에 명시적으로 바인딩한다. OACK/데이터 ACK는 RRQ 클라이언트의 IP와 포트가 모두 일치하는 경우에만 유효 처리한다. 실제 R60 재시험 로그로 결과를 확인하며, 이 코드 수정만으로 부팅 성공을 선언하지 않는다.
- 이미지 라이브러리 위치 바로 아래에 여러 MAC 주소를 입력하는 필드를 추가한다. 쉼표·세미콜론·공백·줄바꿈 구분을 지원하고, 콜론/하이픈/구분자 없는 12자리 16진수 형식을 정규화한다. 입력값은 `%LOCALAPPDATA%\\EasyPXE\\allowed-macs.txt`에 저장해 앱 재실행 후 복원한다.
- MAC 목록이 비어 있으면 기존처럼 모든 클라이언트를 허용한다. 하나 이상 입력되면 DHCP 요청을 클라이언트 MAC 기준으로 필터링하고, 제외 내역을 진단 로그에 남긴다.
- 2.04의 최근 로그 업로드 파일명 표시 기능을 유지한다. 앱/어셈블리/정보창/진단 로그/PxeHost 기본 버전/workflow/package/artifact 문자열은 2.05로 정렬한다. Windows x64만 빌드한다.
- 빌드 성공은 컴파일 및 패키지 검증이며, Samsung R60에서의 TFTP chain-load, 메뉴 표시, ISO 선택 및 실제 OS 부팅은 별도 사용자 실기동 로그로 판정한다.


## Easy PXE 2.06 — MAC 주소 파서 컴파일 오류 수정
- 2.05 빌드 시도 #358 (Actions run ID 48665187718)은 Program.cs의 MAC 주소 구분자 문자 리터럴에 불필요한 이스케이프가 중복되어 CS1012 컴파일 오류로 실패했다. 실행파일/패키지는 생성되지 않았다.
- 2.06에서는 구분자 문자를 C#의 단일 문자 이스케이프로 바로잡고, 오류 안내 줄바꿈은 Environment.NewLine을 사용한다. 2.05에 추가한 TFTP 서버 IP 바인딩, 클라이언트 IP+포트 ACK 검증, MAC 주소 입력/저장 및 DHCP 필터링은 유지한다.
- 현재 빌드 규칙에 따라 실패한 2.05 다음 시도 버전은 2.06이다. 앱/어셈블리/정보창/진단 로그/workflow/package/artifact 버전을 모두 2.06으로 정렬한다.


## Easy PXE 2.07 MAC 주소 입력 UI
- 허용 MAC 주소 입력은 기존 긴 다중행 문자열 상자 대신 MAC 표준 표기처럼 16진수 두 자리씩 여섯 개의 개별 칸으로 표시한다. 글자 크기는 기존 8.5pt에서 12.5pt로 키운다.
- 한 줄에 MAC 주소 하나를 입력하며 `+`로 주소 행을 추가하고 `−`로 추가 행을 제거할 수 있다. 기존 `%LOCALAPPDATA%\\EasyPXE\\allowed-macs.txt`의 여러 줄 저장 형식과 기존 주소를 그대로 읽고 쓴다.
- 빈 행은 허용 목록에서 제외하며 모든 행이 비어 있으면 전체 클라이언트를 허용한다. 완성되지 않은 주소는 기존 MAC 유효성 검사에서 오류로 처리한다.
- 모든 앱/어셈블리/정보창/진단/workflow/artifact 버전을 2.07로 맞춘다. Windows x64만 빌드한다. 빌드 시도는 성공/실패와 무관하게 버전 번호를 소비한다.


## Easy PXE 2.08 MAC 입력칸 초기 복원 안정성
- 2.07에서 저장된 MAC 주소를 각 입력칸에 미리 채울 때 다음 칸이 아직 생성되기 전 자동 포커스 이동 이벤트가 실행될 수 있는 순서 문제를 보완한다.
- 자동 이동은 다음 입력칸이 실제로 생성된 경우에만 수행한다. 기존 주소 복원, 여섯 칸 UI, 다중 주소 행 및 저장 형식은 유지한다.
- 모든 버전 표기를 2.08로 맞추고 x64만 빌드한다. 빌드 시도마다 버전은 성공/실패와 무관하게 증가한다.


## Easy PXE 2.09 MAC 입력 가독성 및 공통 허용 목록
- MAC 주소는 콜론 없이 2자리 16진수 입력칸 여섯 개로 표시한다. 칸 사이에는 시각적 간격만 두고 콜론 문자는 표시하지 않는다.
- 입력칸은 Arial 14pt 굵은 글꼴, 48px 너비로 설정하고 Windows IME를 비활성화해 한글/한자 조합 입력으로 인한 표시 문제를 막는다. 영문 16진수(0-9, A-F)만 키 입력으로 허용한다.
- 자동 다음 칸 이동은 사용자가 입력할 때만 실행하고, 저장된 MAC 주소를 시작 시 복원할 때는 포커스를 이동하지 않는다.
- MAC 허용 목록은 직접 연결/공유기 연결 화면에서 공통으로 사용하는 클라이언트 필터 데이터다. 다만 공유기 연결 기능 자체는 현재 UI의 준비 단계 안내 상태이므로, MAC UI 변경만으로 공유기 DHCP/PXE 서버 기능이 구현됐다고 표시하지 않는다.
- 모든 버전 문자열을 2.09로 정렬하고 x64만 빌드한다. 빌드 시도마다 성공/실패와 무관하게 버전 +0.01.


## 2.10 이후 iVentoy 공개 소스 우선 재사용 원칙 (최신 우선 규칙)
- 기능이 겹치는 공개 소스는 자체 구현보다 검증된 공개 소스의 재사용을 우선한다. iVentoy 공식 저장소 `ventoy/PXE`의 공개 범위에 포함된 iPXE 소스를 기준으로 사용한다.
- 2.10 빌드에서는 iVentoy/PXE 커밋 `37a7e99816147dd02eb97c49f16997f82d9cc8ee`에 포함된 `iPXE/ipxe-bd13697` 소스로 BIOS `undionly.kpxe`와 x86_64 UEFI `ipxe.efi`를 빌드한다. 기존 별도 iPXE 공식 릴리스 바이너리 다운로드를 대체한다.
- iVentoy 서버 핵심 및 비공개 초기화 도구는 공개 저장소에 없으므로 가져다 쓴다고 주장하거나 재현했다고 표시하지 않는다. 공개되지 않은 기능만 Easy PXE에서 구현하고, Easy PXE UI는 별도 제품 인터페이스로 유지한다.
- iPXE 라이선스 고지 파일을 배포 패키지의 BootFiles 폴더에 포함한다. 수정/재배포 시 각 라이선스 조건을 준수한다.
- 버전은 빌드 시도마다 성공 여부와 관계없이 0.01 증가한다. 이 규칙은 문서 내 과거 성공 빌드만 버전 증가 규칙보다 우선한다.
- 진단 로그 파일명과 캡처 시각은 한국 표준시(KST, UTC+9)를 사용한다.
- CI 성공은 부트 파일 생성과 패키징 성공만 의미한다. 삼성 R60 실제 부팅 및 OS 시작 성공은 별도 로그로 확인한다.


## 2.11 iVentoy iPXE 빌드 변수 및 생성 디렉터리 보완
- 2.10 CI 실패 원인: iVentoy에 포함된 iPXE 소스는 일반 upstream iPXE와 달리 GRUB 호환 계층에 `CPU_TYPE` 및 `TOY_ARCH` 정의가 필요하고 `config/local` 생성 디렉터리를 전제로 한다. 기본 `bin/undionly.kpxe` 목표로는 CPU_TYPE이 비어 있어 컴파일에 실패했다.
- 2.11에서는 iVentoy 저장소의 `src/build.sh`에 명시된 빌드 설정을 그대로 적용한다. BIOS는 `bin-x86_64-pcbios/undionly.kpxe` + `BIOS_MODE=BIOS TOY_ARCH=x86 CPU_TYPE=1`, UEFI는 `bin-x86_64-efi/ipxe.efi` + `BIOS_MODE=UEFI TOY_ARCH=X64 CPU_TYPE=2`로 각각 빌드한다. `config/local`을 먼저 생성한다.
- 2.10 실패로 버전 번호를 소비했으며, 이번 재시도 버전은 2.11이다.


## 2.12 GCC 최신 경고 호환 빌드
- 2.11 컴파일은 BIOS 소스의 `ISO9660_ID` 초기화가 최신 GCC에서 `-Werror=unterminated-string-initialization` 경고로 처리되어 중단됨. iVentoy의 소스 코드 자체 오류로 단정하지 않으며, 최신 컴파일러 경고 정책과 기존 소스 호환 문제로 기록한다.
- iPXE Makefile은 `NO_WERROR=1`을 공식 제공해 `-Werror`를 비활성화할 수 있다. 2.12 BIOS/UEFI 빌드에 이 옵션을 적용해 기존 경고는 표시하되 컴파일을 막지 않도록 한다.
- 다음 빌드 시도는 사용자 규칙에 따라 2.12.


## 2.13 iVentoy iPXE 레거시 소스 호환 컴파일러 고정
- 2.12는 `NO_WERROR=1`로 ISO9660 경고는 통과했으나, 최신 Ubuntu/GCC에서 오래된 iPXE 드라이버의 함수 포인터 타입 불일치가 기본 컴파일 오류로 처리되어 중단됐다 (`drivers/net/3c509-eisa.c`). 이는 사용자 타깃과 무관한 오래된 EISA 드라이버에서 발생했다.
- iVentoy가 고정한 구형 iPXE 소스를 최신 컴파일러에 억지로 맞추는 대신, 해당 소스 시대와 호환되는 Ubuntu 22.04/GCC 11 빌드 러너를 사용한다. BIOS 및 UEFI 타깃 설정과 `NO_WERROR=1`은 유지한다.
- 다음 시도 버전은 2.13.


## 2.14 iPXE 첫 단계에서 TFTP 부팅 스크립트 직접 실행
- 2.13 사용자 로그 logs/EasyPXE_20261211_143529_531_54d3b3a9.txt 및 logs/EasyPXE_20261211_143721_120_5ac0687e.txt 분석: BIOS 클라이언트 00:13:77:5B:7A:52의 DHCP OFFER/ACK와 undionly.kpxe TFTP 전송 134,036/134,036 bytes는 성공했다. 그러나 후속 boot.ipxe TFTP RRQ 및 HTTP /boot.ipxe 요청이 전혀 없고 DHCP DISCOVER가 반복됐다. 따라서 2.13 로그는 iPXE 이후 부팅 스크립트 진입 이전에 정체된 것을 보여준다.
- 2.13의 undionly.kpxe/ipxe.efi는 iVentoy 공개 iPXE 소스에서 기본 설정으로 빌드되어, 부팅 스크립트를 바이너리에 내장하지 않았다. DHCP 서버의 iPXE 클라이언트 식별 및 다음 부트파일 재요청 동작에 의존하는 구조를 제거한다.
- 2.14에서는 BIOS/UEFI iPXE 바이너리 양쪽에 공통 bootstrap 스크립트를 EMBED로 내장한다. 내장 스크립트가 DHCP를 수행한 뒤 DHCP의 next-server 주소에서 TFTP boot.ipxe를 직접 chain-load한다. 기존 앱이 생성하는 TFTP boot.ipxe와 HTTP 동적 Easy PXE 메뉴는 그대로 사용한다.
- 다음 검증 합격 기준은 실제 클라이언트 로그에 boot.ipxe TFTP RRQ/전송 완료와 HTTP GET /boot.ipxe가 순서대로 나타나는 것이다. 그 후에야 메뉴 표시, ISO 선택 및 HTTP Range 전송을 평가한다. CI 성공만으로 실기기 부팅 성공을 선언하지 않는다.
- 모든 앱/어셈블리/정보창/진단 로그/workflow/package/artifact 버전을 2.14로 정렬하고 Windows x64만 빌드한다.
- Build result: pending.


## 2.15 iVentoy Free를 실제 PXE 엔진으로 직접 사용
- 사용자의 방향 전환: Easy PXE 자체 DHCP/TFTP/iPXE/ISO 부팅 구현을 중단하고, iVentoy 원본을 그대로 PXE 엔진으로 사용한다. Easy PXE의 기존 인터페이스는 폐기해도 되며, iVentoy 원본 Web UI와 부팅 메뉴를 그대로 사용한다.
- iVentoy Free 1.0.52 Windows x64 공식 패키지를 확인했다. 공식 GitHub release asset은 iventoy-1.0.52-win64-free.zip, 24,941,214 bytes, SHA-256 5e13c7097b01035346ec440de7da113238fa9ece392cc41c298df6c9f95d75c4이다.
- iVentoy 서버는 독점/비공개이므로 Easy PXE 빌드에 바이너리를 재패키징하지 않는다. Easy PXE 2.15는 최초 실행 시 공식 GitHub release에서 직접 다운로드하고 SHA-256을 검증한 뒤 C:\EasyPXE 아래에 압축을 풀고 원본 iVentoy 실행 파일을 실행하는 경량 런처로 변경한다. 이로써 원본 서버/클라이언트/부팅 엔진을 수정하지 않는다.
- 공식 iVentoy Web UI는 http://127.0.0.1:26000에서 사용한다. 서버 IP와 DHCP 풀은 iVentoy 원본 화면에서 설정한다. ISO는 iVentoy 설치 폴더의 iso 디렉터리를 사용한다. 이전 Easy PXE 이미지 폴더는 경로 및 하위 파일명이 ASCII-only이고 공백이 없을 때만 junction 연결을 시도한다.
- 공식 Free Edition 조건: 비상업적 사용 전용, 최대 클라이언트 20대. 상업적 사용은 Pro 라이선스 필요. 원본 UI/부팅 메뉴 브랜딩은 수정하지 않는다.
- 2.14의 iPXE bootstrap 변경은 이 방향으로 대체되며, 2.14 빌드 성공 여부와 무관하게 새 구조를 2.15에서 빌드한다. 모든 버전 표기를 2.15로 맞추고 Windows x64만 빌드한다.
- 2.15 빌드 검증: 런처 컴파일/패키징 성공, 실행 파일 버전, README 포함 여부 확인. 실제 iVentoy 다운로드/시작 및 Samsung R60 PXE 부팅은 사용자 환경에서 별도 검증한다.
- Build result: pending.


## Easy PXE 2.16 — restore Easy PXE interface and connect iVentoy
- Restore the 2.14 WinForms interface, ISO/WIM library scan/list, MAC input rows, status panel, log upload and branding.
- Use official iVentoy Free 1.0.52 as the PXE engine. Download the official archive at runtime, verify SHA-256, extract under C:\\EasyPXE and start its original executable.
- Link the selected image library to the iVentoy iso folder with a Windows junction. Preserve source ISO files and reject relative ISO paths containing spaces or non-ASCII characters.
- Wait for local management page 127.0.0.1:26000. The original management page remains required for server-interface and DHCP-pool selection; this build does not automate an undocumented API.
- MAC entry rows remain visible and saved but per-MAC filtering is not integrated. WIM-only boot is not supported.
- Every build attempt consumes +0.01. Attempt 2.16; Windows x64 only. CI success is separate from PXE and Samsung R60 Legacy BIOS testing.


## Easy PXE 2.17 — MAC address display and persistence
- Normalize all MAC values to 12 uppercase hexadecimal characters without colons, hyphens or dots.
- Legacy saved values containing ':' / '-' / '.' remain accepted and are loaded into the six two-character input boxes correctly.
- Persist values in compact 12-character format so the user does not need to re-enter existing addresses.
- Keep x64 only. Every build attempt increments the version by +0.01.
