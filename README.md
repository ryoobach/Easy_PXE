# Easy PXE 0.03

Tiny PXE Server 엔진을 사용하는 Windows x64용 한국어 런처입니다.

## 실행
압축을 한 번 풀고 최상위의 `EasyPXE.exe`를 실행합니다. 실행 파일 아이콘은 `easy boot icon.png`를 사용하고, 창 안의 팀 로고는 `js_choiPD_icon.png`를 사용합니다.

**용량 최소화 빌드**이므로 실행 PC에 **.NET 8 Desktop Runtime (x64)** 설치가 필요합니다. .NET 런타임을 실행 파일에 포함하지 않아 배포 파일 크기를 크게 줄였습니다.

## 연결 방식
- **다이렉트 연결**: 서버 PC와 클라이언트 PC를 랜 케이블로 직접 연결하는 방식입니다. 현재 연결 버튼은 TinyPXE 엔진을 실행합니다.
- **공유기 연결**: 화면만 배치되어 있으며 실제 네트워크 기능은 후속 구현 대상입니다.

## 현재 제한
- 선택한 이미지가 iPXE 부팅 설정으로 자동 연결되는 기능과, 네트워크 설정 없이 다이렉트 부팅하는 전체 흐름은 아직 구현·검증되지 않았습니다.
- 격리 네트워크에서 DHCP/ProxyDHCP 및 실제 BIOS/UEFI 클라이언트 부팅 검증이 필요합니다.
- Secure Boot 환경은 별도 확인이 필요합니다.

기반 엔진: https://github.com/erwan2212/tinypxeserver

Ryoo Jaesang & 최피디
