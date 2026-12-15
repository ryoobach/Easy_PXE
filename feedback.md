# Easy PXE Feedback & Acceptance Ledger

This file records user requirements, feedback, build outcomes, and unresolved issues. Add new dated entries; do not erase prior feedback. Read this file before every build.

## 2026-12-14 — Baseline requirements and feedback

### User's working requirements
- The repository must contain durable build instructions and a feedback ledger so the user does not have to repeat the same requirements in every session.
- Use `interface.png` as the source of truth for the main interface and `info.png` for the information dialog. Do not invent a different layout.
- The application is Easy PXE. Do not show an iVentoy browser/web page; use the Easy PXE application UI.
- Primary purpose is Windows and Windows PE installation/recovery over the network. Windows XP, 7, 10, 11 and PE are in scope. Linux support comes later, after Windows boot is working.
- Support both direct Ethernet connection and router/LAN multi-client operation. Direct mode must not require a router.
- The server may use Wi-Fi to reach the router while a separate wired adapter connects to the PXE client. Detect and use the correct wired interface.
- Router mode must work with multiple clients and per-client image assignment. Requested addressing convention is server .200 and clients .201 onward, subject to subnet/DHCP/conflict validation.
- Select an image folder, scan it locally for ISO/WIM files, show the candidates, select one, then start the server. Do not imply that merely listing an ISO makes it PXE-bootable.
- Support manual MAC entry and wired-client discovery. Keep discovery distinct from confirmation of an actual PXE client connection.
- Find uses a magnifier icon; Add uses a plus icon. Add creates another MAC entry row.
- Include a visible in-app “로그 전송” control. Upload diagnostics directly to the repository `Logs/` folder with timestamped KST filenames; do not require manual log copying.
- Keep the application responsive and show server/client state, transfer progress/activity, and live logs.
- Do not load a full ISO into client RAM; serve boot and installation content over the network.
- Keep the package compact. Deliver one ZIP, extract once, and run the EXE at the top level. No nested ZIP and no loose resource images in the extraction root.
- Ensure “Network Multiboot” is fully visible and not clipped.
- About dialog must show app name, version, build date, relevant icons, and the exact line `Ryoo Jaesang & 최피디`. Do not use “공동제작”. Use a small circular information button and no separate Help window.

### Version policy
- Version reset starts at 0.01.
- Increase version by 0.01 for every build attempt, successful or failed.
- All version strings and package/artifact names must match.
- Current repository source/project/workflow identify the target as 0.02. Next target after this attempt is 0.03.

### Findings from repository inspection
- `interface.png` and `info.png` exist in the repository root.
- `BUILD_GUIDELINES.md`, `feedback.md`, and `Logs/` were missing before this entry was created.
- Current project targets .NET 8 Windows Forms and Windows x64.
- Current code scans only the selected folder's top level for ISO/WIM candidates and supports manual MAC entry plus an ARP-table picker.
- Current code explicitly reports that DHCP/TFTP and the Windows network-boot engine are not connected. PXE client boot is therefore not implemented yet.
- Current workflow creates a 0.02 ZIP but the artifact upload step references a 0.01 ZIP. This must be fixed.
- Current workflow has conflicting self-contained publish flags; validate and correct before relying on package output.

### Build attempt record
- 0.02: repository source/project/workflow inspected on 2026-12-14. This entry does not claim that a new build was run or that PXE boot works.
- Outcome: documentation and repository baseline only; PXE boot engine remains unimplemented pending source changes and a verified build.

## New feedback entry template

### YYYY-MM-DD — Short title
- User feedback:
- Required change:
- Files/areas affected:
- Build target:
- Build result:
- Verification:
- Remaining issues:


### 2026-12-14 — 0.02 build failure and 0.03 attempt
- Build target: 0.02
- Build result: GitHub Actions runs triggered by the documentation commits failed. The workflow's artifact step referenced a 0.01 ZIP although the ZIP creation step produced a 0.02 ZIP.
- Required correction: align ZIP/artifact names and paths, and make the self-contained publish setting consistent.
- Next build target: 0.03 (version advances by 0.01 after failed attempts, per user rule).
- Scope of this attempt: correct version metadata and CI packaging path. This is not a PXE engine implementation; DHCP/TFTP and Windows network boot remain unimplemented.


## 0.04 크기 개선 빌드
- 0.03은 자체 포함 .NET 런타임으로 인해 ZIP이 약 62.6MB로 커졌음.
- 0.04부터 framework-dependent 단일 파일 게시로 변경하여 .NET 8 Windows Desktop Runtime을 별도 요구하는 대신 배포 파일 크기를 줄임.
- 이번 변경은 패키지 크기 개선이며 PXE DHCP/TFTP 엔진 구현을 의미하지 않음.


### 2026-12-14 — 0.04 실패 및 0.05 재시도
- 0.04 빌드 결과: 실패. 단일 파일 압축 옵션이 framework-dependent 게시와 호환되지 않아 게시 단계에서 중단됨.
- 수정: framework-dependent 게시 명령에서 EnableCompressionInSingleFile 옵션 제거.
- 버전: 프로젝트, 앱 표시 문자열, ZIP 및 아티팩트 이름을 0.05로 통일.
- 0.05 목표: 우선 실행 파일 게시 및 패키징 성공 여부 확인. PXE DHCP/TFTP 엔진은 아직 미구현이며, pxesrv 소스 통합도 별도 작업으로 남아 있음.


### 2026-12-14 — 0.06 MAC 입력 UI 수정
- 사용자 피드백: MAC 주소 두 글자 입력 후 다음 칸 자동 이동이 되지 않음. 찾기/추가 버튼을 아이콘으로 표시 요청. 서버 실행을 눌러도 준비 중 안내 후 동작이 멈춤.
- 수정: MAC 각 칸에 두 글자가 입력되면 다음 칸으로 자동 포커스 이동. 빈 칸에서 Backspace를 누르면 이전 칸으로 이동. 찾기는 돋보기(🔍), 다음 MAC 행 추가는 플러스(＋) 아이콘으로 표시.
- 주의: 현재 앱에는 DHCP/TFTP/HTTP PXE 서비스 엔진이 아직 연결되지 않아 실제 클라이언트 부팅은 동작하지 않음. UI 수정만으로 PXE 서비스가 구현된 것으로 표시하지 않음.
- 빌드 목표: 0.06.


### 2026-12-14 — 0.06 빌드 실패 및 0.07 수정
- 0.06 빌드 결과: MAC 자동 이동 코드에서 Form이 아닌 MacRow 클래스에 정의되지 않은 BeginInvoke를 호출해 컴파일 실패.
- 0.07 수정: TextBox.BeginInvoke로 포커스 이동 호출을 바로잡음.
- 찾기와 추가 버튼을 각각 독립된 버튼으로 분리. 찾기는 돋보기 아이콘, 추가는 + 아이콘이며 어느 MAC 행에서든 새 행 추가 가능.
- MAC 각 칸에 두 글자를 입력하면 다음 칸으로 자동 이동하고, 빈 칸에서 Backspace를 누르면 이전 칸으로 이동.
- PXE 서비스 엔진은 아직 미연결 상태이며 실제 DHCP/TFTP/HTTP 부팅 기능 구현은 남아 있음.


### 2026-12-15 — 0.08 로그 전송 복구 및 MAC 아이콘 정리
- 사용자 요청: MAC 찾기 버튼은 글씨 없이 돋보기 그림으로 표시. 추가 버튼은 '+' 기호로 유지. 앱 안의 로그 전송 기능을 복구.
- 현재 소스 확인: 찾기/추가 버튼은 분리되어 있었으나 찾기는 이모지 문자였고, 로그 전송은 EASYPXE_GITHUB_TOKEN 환경변수가 없는 PC에서 즉시 실패하는 상태였음.
- 변경: 찾기 버튼에 선명한 벡터 돋보기 아이콘을 직접 그리도록 수정. 추가 버튼은 '+' 기호로 표시.
- 변경: 로그 전송 시 환경변수 또는 Windows 자격 증명 관리자에서 인증정보를 읽고, 최초 사용 시 마스킹된 입력창에서 토큰을 받아 Windows 자격 증명 관리자에 저장. 토큰은 소스/로그에 기록하지 않음.
- 업로드 대상: ryoobach/Easy_PXE 저장소의 Logs/ 폴더. 파일명은 KST 기준 밀리초까지 포함한 타임스탬프 사용.
- 빌드 목표: 0.08. 빌드/실행/실제 GitHub 로그 업로드 검증 결과는 완료 후 기록.
- 주의: DHCP/TFTP 및 Windows PXE 부팅 엔진은 여전히 미구현이며, 이번 변경은 아이콘 및 로그 전송 복구 범위임.


### 0.08 빌드 결과 — 2026-12-15
- 빌드 대상: 0.08
- GitHub Actions: 성공 (run 49398581428)
- 아티팩트: EasyPXE_0.08_win-x64
- 배포 ZIP 내부 검사: EasyPXE.exe 단일 파일만 포함, 중첩 ZIP 없음.
- 배포 ZIP 크기: 120,228 bytes. 실행 파일 크기: 225,858 bytes.
- 구현 확인: 찾기 버튼의 돋보기 벡터 아이콘, 추가 버튼의 '+' 표시, GitHub 로그 전송 인증정보를 Windows 자격 증명 관리자에 보관하는 흐름.
- 미검증: 사용자 PC에서 최초 토큰 입력 및 실제 Logs/ 업로드, 앱 실행/화면 확인, PXE 부팅.
- 후속 정리: PXE 엔진 미구현 상태는 그대로임. 서버 실행 안내문 안의 구버전 0.07 표기를 다음 빌드에서 0.09로 바로잡고, 자격 증명 버퍼 정리도 보강.
- 다음 빌드 목표: 0.09.


### 2026-12-15 — 0.09 기준 정리 및 빌드
- 사용자 목적 확인: Easy PXE는 기존 배포 PE로 부팅한 뒤 PE 안의 Acronis True Image를 사용해 로컬 D: 또는 네트워크 백업 이미지로 C:를 복구하는 작업 흐름을 우선 고려한다. Ghost 호환도 배제하지 않는다.
- 사용자는 홍차의 꿈 PE를 이용해 이미 여러 차례 백업과 복구를 수행했으며, 별도 PE 제작보다 기존 PE ISO를 그대로 사용하는 방식을 원한다.
- 0.09 변경: 시작/정보/로그 전송 버전을 0.09로 통일하고, 서버 실행 안내문에 PXE DHCP/TFTP 엔진이 아직 미연결임을 명확히 표시. 기존 PE ISO는 실제 PXE 엔진 구현 및 호환성 검증 후 지원 대상으로 확인하도록 안내.
- 범위 제한: 이번 0.09는 버전/상태 안내 정리 빌드이며 DHCP/TFTP/HTTP 부팅 엔진 구현이 아니다. 실제 클라이언트 PXE 부팅 성공으로 표현하지 않는다.
- 패키지: Windows x64 단일 ZIP, 한 번 압축 해제 후 최상위 EasyPXE.exe 실행. workflow 및 artifact 버전 0.09로 통일.
- 빌드 결과: Actions 결과 및 아티팩트 검증 대기.
- 다음 작업: 실제 PXE 서버 엔진 연결, 기존 WinPE ISO의 BIOS/UEFI 부팅 및 True Image 네트워크/로컬 이미지 접근 검증.


### 2026-12-15 — 0.09 패키징 오류 및 0.10 수정
- 사용자 확인: 다운로드한 아티팩트 ZIP을 한 번 풀면 내부에 별도 ZIP이 다시 나타남.
- 원인 확인: workflow에서 이미 ZIP 파일을 만든 뒤 upload-artifact가 그 ZIP을 다시 아티팩트 ZIP으로 포장하고 있었음.
- 수정: 0.10부터 중첩 ZIP 생성 단계를 제거하고 publish/EasyPXE.exe를 아티팩트로 직접 업로드. GitHub Actions 다운로드 ZIP을 한 번 풀면 EasyPXE.exe가 바로 나오도록 변경.
- 프로젝트/앱/workflow 버전을 0.10으로 통일.
- 검증 조건: Actions 성공 후 아티팩트 내부 파일 목록이 최상위 EasyPXE.exe인지 확인. 확인 전에는 수정 성공으로 단정하지 않음.
- PXE DHCP/TFTP 부팅 엔진은 여전히 미구현.


### 2026-12-15 — 0.11 단일 압축 해제 패키징 확인
- 사용자 요청: 다운로드한 ZIP을 한 번만 압축 해제하면 최상위에 실행 파일 EasyPXE.exe가 바로 나타나야 함. ZIP 안에 ZIP이 있거나 추가 압축 해제 단계가 있으면 안 됨.
- 기존 0.10 workflow 확인: publish/EasyPXE.exe 단일 파일을 GitHub Actions artifact로 직접 업로드하는 구조. Actions에서 내려받는 artifact ZIP을 한 번 풀면 실행 파일이 최상위에 위치하도록 구성됨.
- 0.11 변경: 앱/프로젝트/workflow 버전을 0.11로 통일하고, artifact 이름을 EasyPXE_0.11_win-x64로 변경. 업로드 대상은 publish/EasyPXE.exe 한 개로 유지하여 중첩 ZIP을 만들지 않음.
- 검증: Actions 성공 및 실제 artifact 내부 파일 목록을 확인하기 전까지 압축 구조가 최종 검증되었다고 단정하지 않음.
- PXE DHCP/TFTP 네트워크 부팅 엔진은 미구현 상태.


### 2026-12-15 — 0.12 interface.png 화면 재구성
- 사용자 피드백: 다운로드한 앱 화면이 저장소에 올린 interface.png와 전혀 다름. 화면을 먼저 완성한 뒤 실제 PXE 부팅 테스트를 진행하기로 함.
- 기준: 저장소 루트의 interface.png를 유일한 메인 화면 배치 기준으로 사용.
- 변경: 상단 Easy PXE 헤더와 정보 버튼, 왼쪽 이미지 위치/MAC 입력 영역, 돋보기 검색 및 이미지 검색 버튼, 아래쪽 초록색 + 버튼과 클라이언트 이미지 박스, 오른쪽 네트워크 서버 상태 및 사용 순서, 하단 실시간 로그/로그 전송의 위치와 크기를 참조 그림에 맞춰 재배치.
- 변경: MAC 입력행의 돋보기와 6개 2자리 입력칸 간격을 참조 화면에 맞춤. + 버튼은 MAC 행 안에 중복 표시하지 않고 설정 영역 아래에 배치.
- 변경: 이미지 검색 결과 목록은 별도 독립 패널을 추가하지 않고 참조 그림의 클라이언트 이미지 박스 안에 표시하도록 조정.
- 패키징: 0.11에서 정상 확인된 단일 압축 해제 방식은 유지.
- 빌드 목표: 0.12.
- 범위: 이번 작업은 화면 재구성. DHCP/TFTP 및 실제 PXE 부팅 엔진 구현/검증을 의미하지 않음.
- 검증 대기: GitHub Actions 빌드, 실행 화면의 reference 비교, MAC 입력/검색/추가/로그 동작.


### 2026-12-15 — 0.13 클라이언트 박스 전체 추가
- 사용자 명확화: + 버튼을 누르면 MAC 입력 줄만 추가하는 것이 아니라 클라이언트 설정 박스 자체가 아래에 하나 더 생성되어야 함.
- 구현: 각 클라이언트 카드마다 이미지 폴더 경로/폴더 선택, MAC 6칸/검색, 이미지 검색/선택 목록을 독립 보유.
- + 버튼: 기존 카드 아래에 새 전체 카드 추가. 기존 카드의 경로/MAC/선택 이미지는 유지.
- 여러 카드가 세로로 쌓이며 영역을 넘으면 왼쪽 카드 목록 내부 스크롤.
- 버전 0.13. 화면 동작 및 빌드 결과 검증 대기.


### 2026-12-15 — 0.14 클라이언트 박스 여백 축소
- 사용자 피드백: 클라이언트 박스, 특히 MAC 주소 입력칸 아래의 빈 공간이 너무 큼.
- 변경: 이미지 목록이 표시되지 않은 기본 상태에서는 클라이언트 카드 높이를 91px로 축소하여 MAC 입력줄 아래 여백을 최소화.
- 변경: 이미지 검색 결과가 표시되면 카드 높이를 146px로 확장해 목록 영역을 확보하고, 폴더를 다시 선택하면 91px로 복귀.
- 기존 카드 전체 추가(+), 카드별 독립 폴더/MAC/이미지 선택 동작은 유지.
- 빌드 목표: 0.14. UI 화면 및 카드 높이 변화의 실행 검증은 Actions 빌드 후 별도 확인.
- PXE DHCP/TFTP 부팅 엔진은 여전히 미구현.


### 2026-12-15 — 0.15 클라이언트 박스 하단 여백 및 + 아이콘 정렬
- 사용자 피드백: MAC 주소 입력칸 아래 빈 공간이 여전히 크며, + 버튼의 기호가 버튼 중앙보다 아래쪽으로 치우쳐 보임.
- 변경: 기본 클라이언트 카드 높이를 91px에서 84px로 줄여 MAC 입력 컨트롤 아래 여백을 약 3px로 축소. 이미지 검색 결과가 표시되는 확장 높이 146px와 목록 배치는 유지.
- 변경: + 버튼의 글꼴 렌더링에 의존하지 않고 Paint에서 가로/세로 선을 직접 그려 버튼 정중앙에 플러스 아이콘 표시.
- 기존 클라이언트 카드 전체 추가 및 카드별 독립 설정 동작은 유지.
- 빌드 목표: 0.15. Actions 빌드 및 실제 화면 확인 전까지 실행 화면 검증 완료로 간주하지 않음.
- PXE DHCP/TFTP 부팅 엔진은 여전히 미구현.


### 2026-12-15 — 0.16 버튼 명칭 및 이미지 선택 흐름
- 사용자 요청: 폴더 선택 버튼은 글씨 대신 폴더 아이콘으로 표시. “이미지 위치” 문구는 “이미지 선택”으로 변경. “이미지 검색” 버튼은 “서버 실행”으로 변경.
- 변경: 폴더를 선택하면 해당 폴더의 ISO/WIM 파일을 자동 검색해 목록에 표시. 이미지 선택 전에는 서버 실행 버튼 비활성화.
- 상태 표시 설계: 실제 PXE 엔진이 연결되어 서버가 실행되면 “서버 중지”, 모든 파일 전송이 끝나면 “전송 완료”로 표시할 수 있도록 클라이언트별 상태 갱신 구조 추가.
- 정직성: 현재 DHCP/TFTP 및 PXE 전송 엔진은 아직 미연결이므로 0.16에서 실제 서버 실행/전송 완료 상태를 흉내 내지 않음. 서버 실행을 누르면 엔진 미연결 사실을 안내.
- 선택된 클라이언트 카드 정보는 우측 네트워크 서버 영역에 표시. 실제 연결 상태는 엔진 이벤트 연동 후 갱신해야 함.
- 버전/프로젝트/워크플로/아티팩트 이름: 0.16으로 통일.
- 빌드 결과 및 UI 실행 검증은 Actions 완료 후 기록.


### 2026-12-15 — 0.17 빌드 시도
- 사용자 요청: 설명을 중단하고 즉시 빌드 진행.
- 버전: 앱 표시/프로젝트/워크플로/아티팩트 이름을 0.17로 통일.
- 패키징: EasyPXE.exe를 ZIP 최상위에 넣어 한 번 압축 해제하는 단일 실행 파일 패키지로 업로드.
- 주의: 이번 빌드 소스에는 아직 DHCP/TFTP/iPXE 기반 PXE 부팅 엔진이 구현되지 않았다. 따라서 0.17 빌드 성공은 실제 클라이언트 부팅 성공을 의미하지 않는다.
- 검증: GitHub Actions 실행 및 아티팩트 생성 결과 확인 후 기록.


## 2026-12-15 — 0.18 build attempt
- Changed image selection from folder browsing to selecting one ISO/WIM file directly with a file picker, matching the user's explicit workflow.
- Added Windows ISO mount and structural inspection for `sources/boot.wim`, BCD, and `boot/boot.sdi`. The inspection reports file presence only and does not claim PXE boot readiness.
- Preserved the existing interface layout and branding; updated app, assembly, file, informational, workflow, ZIP, artifact, About, and log User-Agent versions to 0.18.
- Important limitation: DHCP/TFTP/iPXE/HTTP PXE serving is still not connected in this build. Do not present 0.18 as a working PXE server; the existing StartServer placeholder remains. This build is a tangible ISO-selection/inspection milestone, not the promised end-to-end boot engine.
- Build outcome: pending GitHub Actions.


## 2026-12-15 — 0.19 작업 기록
- 사용자 요구: 다이렉트 연결에서 매번 MAC 주소를 다시 입력하지 않도록 이전 MAC 주소를 저장하고 목록으로 다시 선택할 수 있어야 함.
- 구현: Windows 사용자별 LocalAppData 설정 파일에 최근 MAC 주소 최대 30개와 선택한 이미지 경로 최대 30개를 저장하는 저장소 추가. MAC 주소가 완성되면 저장하고, 앱 재실행 시 가장 최근 MAC을 첫 카드에 복원. MAC 찾기 목록에 저장된 MAC을 우선 표시.
- 로그 업로드 성공 표시: 버튼 옆 상태 텍스트에 전송 완료라는 고정 문구 대신 실제 업로드 파일명을 표시하고, 클릭하면 전체 파일명을 확인하도록 수정.
- 빌드 목표: 0.19.
- 제한: 이 변경은 MAC/이미지 이력 저장과 로그 파일명 표시이며 DHCP/TFTP/iPXE/HTTP PXE 부팅 엔진 구현이 아님. PXE 엔진은 다음 핵심 작업으로 계속 구현해야 함.
- 빌드 및 실행 검증: GitHub Actions 결과 확인 전.
