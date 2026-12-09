# Easy PXE 1.67

Windows x64용 PXE 네트워크 부팅 런처입니다.

## 1.67 서버 준비 흐름
- ISO/WIM/ESD를 선택하면 서버 준비 단계에서 이미지 내부 구조를 자동 분석합니다.
- Linux 배포판 정보와 Windows WIM 메타데이터를 이용해 운영체제와 버전을 식별합니다.
- ISO는 서버의 임시 작업 폴더에 마운트·추출하며 원본 이미지는 변경하지 않습니다.
- Linux Casper/Debian Live 이미지의 커널과 initrd는 PXE 부팅 캐시에 준비하고, filesystem.squashfs는 HTTP 파일 요청으로 제공합니다.
- 원본 ISO 전체를 클라이언트에 전송하는 경로는 비활성화했습니다.

## 현재 지원 범위
- 자동 식별: Debian/Ubuntu 계열 Live ISO, Windows 설치 ISO 및 WIM/ESD, 구형 Windows 설치 미디어의 구조 탐지
- PXE 부팅 프로파일: Casper 및 Debian Live 계열의 fetch 기반 부팅 실험
- Windows 설치 미디어의 자동 식별·파일 준비는 포함되며, Windows 전용 PXE 부팅 프로파일은 후속 단계입니다.
- XP/98 계열은 BIOS 전용 레거시 부팅 구조가 필요하며 자동 식별과 실제 네트워크 부팅은 별도 검증 대상입니다.

## 실행
압축을 한 번 풀고 최상위의 `EasyPXE.exe`를 실행합니다. .NET 8 Desktop Runtime (x64)이 필요합니다.

## 테스트 주의
실제 운영망보다 격리된 테스트 네트워크에서 DHCP/PXE를 검증하세요. CI 빌드 성공과 실제 BIOS/UEFI 장비 부팅 성공은 별도입니다.

Ryoo Jaesang & 최피디


## 주 동작 버튼 단계
- 이미지 선택 후 **서버 준비**: 이미지 분석 및 필요한 파일 준비
- 준비 완료 후 **서버 연결**: PXE 네트워크 서비스 시작
- 실행 중 **서버 해제**: 서비스 중지 및 임시 네트워크 설정 복구
