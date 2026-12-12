# Build feedback

## 0.01 initial CI
- Fresh source project created; no prior Easy Boot application code reused.
- Upstream engine: erwan2212/tinypxeserver pxesrv.zip.
- CI: Windows x64, .NET 8 WinForms, portable ZIP artifact.
- Build result: success (GitHub Actions run 47713278484).
- Artifact: EasyPXE-0.01-x64.
- PXE boot verification: not performed; no isolated LAN/client test available.

## 0.02 interface and branding
- Build result: SUCCESS (GitHub Actions run 47714217435, run #11).
- Commit: 1a138370f9cec1fc723ba701a744381f085a63e2.
- Artifact: EasyPXE-0.02-x64 (artifact ID 16014453943).
- Replaced the placeholder launcher screen with the repository's two-mode Easy PXE Boot layout.
- Added the repository's js_choiPD_icon.png as the app identity and window branding; generated a square ICO for the executable.
- Direct tab: S1/C1 layout, boot image picker, connect/disconnect controls and direct-link help.
- Router tab is present but deliberately deferred; its network implementation is not part of 0.02.
- Package ZIP integrity and required executable/engine/icon entries checked after download.
- IMPORTANT: The current connect action only starts the TinyPXE engine. Selected-image-to-iPXE configuration and zero-configuration direct-link networking are NOT complete or verified.
- No isolated LAN test or BIOS/UEFI client boot test has been performed.

## 0.03 package size reduction
- Build attempts #16, #17 and #18 initially failed with NETSDK1176 because single-file compression was enabled for a framework-dependent publish.
- Fix: removed the unsupported compression option from the project and workflow; kept framework-dependent single-file x64 publishing.
- Build result: SUCCESS (GitHub Actions run 47767694585).
- Commit: cfc68c6ec71e644cc6a6f6e9856e790008db2d25.
- Artifact: EasyPXE-0.03-x64 (artifact ID 16035974762).
- Portable ZIP size: 5,793,755 bytes (about 5.5 MiB); launcher EXE: 393,794 bytes; packaged team logo: 54,048 bytes.
- Removed self-contained .NET runtime from the package; .NET 8 Desktop Runtime x64 is required on the target PC.
- App icon is generated from easy boot icon.png and embedded in the EXE. js_choiPD_icon.png remains the separate team logo and is resized for package use.
- The interface reference image and build-only files are not included in the portable package.
- The complete upstream Tiny PXE engine payload is retained to avoid deleting unknown required engine files.
- Package contents and required launcher/engine/logo entries verified by downloading and inspecting the artifact ZIP.
- PXE network boot, DHCP/TFTP behavior, and BIOS/UEFI client boot remain unverified on physical machines.

## Internal PXE implementation - first CI attempt (version remains 0.03 until a successful build)
- Replaced the external pxesrv.exe process-launch path with an in-process C# PXE host.
- Added DHCP discovery/offer handling, TFTP read service, and HTTP ISO/script delivery.
- Added BIOS and UEFI iPXE client boot payloads to the portable package; these are client boot files, not host-side applications.
- Updated the Direct tab to show the selected wired adapter's actual IPv4 address and removed the C1 badge.
- Reworked the workflow to stop downloading or packaging the Tiny PXE Server executable.
- CI compilation and package validation: pending.
- Physical LAN DHCP/TFTP and Zorin ISO boot: not yet verified. The host currently uses the IPv4 address already configured on the selected Ethernet adapter; automatic adapter reconfiguration is not implemented.

- CI build result: SUCCESS (GitHub Actions run 47776934527, run #23).
- Commit: b8642e7e205d4cfaf8543adb9b5b23e882f0e99f.
- Artifact: EasyPXE-0.03-x64 (artifact ID 16040382173; ZIP size 1,024,642 bytes).
- iPXE download step, x64 compile, package assembly and artifact upload all succeeded.
- After the 0.03 internal-PXE implementation build succeeded, matching app/project/package labels were advanced to 0.04 and rebuilt successfully (GitHub Actions run 47777175428, run #24).
- Important: CI success verifies compilation and packaging only. Actual DHCP/TFTP operation and physical Zorin ISO network boot have not yet been tested.

- 0.04 build result: SUCCESS (GitHub Actions run 47777175428, run #24).
- Commit: 25eabc579fb00c8a4f55ae9695dee83642bdadde.
- Artifact: EasyPXE-0.04-x64 (artifact ID 16041430165; ZIP size 1,024,629 bytes).
- iPXE payload download, x64 compilation, portable ZIP assembly and artifact upload all succeeded.
- Physical direct-LAN PXE boot, DHCP client lease, TFTP transfer and Zorin ISO handoff remain unverified; do not treat CI success as proof of a working physical boot.

## 0.05 live status and APIPA clarification
- First 0.05 UI build attempts #28, #29 and #30 failed at C# compilation because two WinForms Font constructors used a Font where a FontFamily was required.
- Corrected both constructors in the subsequent commit.
- The 0.05 UI now explicitly distinguishes the server's adapter address from a connected PXE client.
- If the selected adapter has a 169.254.x.x address, the UI labels it as a link-local/APIPA address and warns that this does not prove a client has connected. It also explains that Windows assigns this address when DHCP address acquisition fails.
- Server-ready state is amber and says client not connected / waiting for PXE request. The traffic arrow animation starts only after an actual DHCP/PXE request is received.
- DHCP request receipt updates the client status and activity log. Transfer progress remains driven by bytes actually written.
- Corrected build attempt #31 is queued (commit 991a8dbcdaed437b36217c5c2f2934c6b2f9dd86); compile/package validation pending.

## 0.05 build follow-up and clearer operation display
- Build #31/#32 still failed because the earlier font-constructor replacement missed two overloads that included an explicit font size. Both remaining calls now use Font.FontFamily; corrected in commit 7b92f9b384094f25ca3e6407e524806d3e0412c7.
- Added visible startup stages: network adapter check, BIOS/UEFI boot-file check, PXE service startup, then server ready / waiting for client.
- Progress bar uses an indeterminate marquee while a task is active but exact byte progress is not yet available. During actual transfer it switches to measured bytes and percentage.
- Activity labels distinguish client PXE request, TFTP boot-file download, iPXE script delivery, OS ISO download, completion, and errors. While idle, the UI explicitly says no download has started and is waiting for client network boot.
- Build #34 is queued with the latest source; package validation pending.


## 0.06 Zorin Casper direct-PXE boot path
- Build result: SUCCESS (GitHub Actions run 47780809551, run #48).
- Commit: 0c4a9532357a0310a80af03a30689e5b94810b1a.
- Artifact: EasyPXE-0.06-x64 (artifact ID 16042800667; ZIP size 1,164,479 bytes).
- Replaced the incorrect ISO sanboot handoff with an iPXE Linux kernel/initrd flow using Casper parameters: boot=casper, ip=dhcp, netboot=url, and url=http://server:8080/boot.iso.
- Added ISO9660 inspection and extraction of casper/vmlinuz plus casper/initrd from the selected Zorin live ISO; validates that both extracted files are nontrivial in size.
- Added an actual TFTP boot.ipxe file for firmware-to-iPXE chainloading, BIOS undionly.kpxe and x64 UEFI ipxe.efi selection, DHCP iPXE user-class detection, DHCP lease response, TFTP ACK retry/timeout handling, and HTTP serving of kernel/initrd/ISO with byte progress and range responses.
- Direct-link APIPA handling: when the selected Ethernet adapter has a DHCP-managed 169.254.x.x address, configure it as 192.168.77.1/24 for the PXE session and restore DHCP addressing on normal disconnect or startup failure. Other adapter addresses are not automatically changed.
- Added temporary Windows Firewall inbound rules for UDP 67/69 and TCP 8080; remove on normal disconnect and startup failure.
- ISO boot-file extraction runs in a background task so the UI remains responsive and shows the current extraction stage.
- CI verified .NET restore, iPXE payload preparation, x64 compilation, portable ZIP assembly, and artifact upload.
- IMPORTANT: No physical LAN client test has been performed. DHCP discovery/lease, BIOS/UEFI chainloading, TFTP transfer, kernel/initrd loading, Casper ISO download, and successful Zorin desktop boot remain unverified on the target PC. CI success is not proof of real PXE boot success.
- Operational note: the app requests administrator permission for direct-link adapter and firewall configuration. Normal disconnect restores DHCP settings; abrupt power loss/process termination may leave the temporary static adapter configuration or firewall rules in place.


## 0.06 compact layout and expanded live activity log
- User requested the top connection/disconnect panel be reduced by about one third, the next status/transfer panels by about one quarter, and more real-time activity entries be visible.
- Reduced the direct/router connection panel height from 150 to 100 px and tightened its inner controls to fit.
- Reduced the live status panel from 104 to 78 px and the transfer panel from 76 to 57 px.
- Moved the activity section upward and expanded its list to fill the newly available vertical space, retaining the bottom status line.
- Source change: `src/EasyPXE/Program.cs`, commit `0b9005e648c7b9ab9cc75f92f5321155387f4db0`.
- Previous DHCP compatibility source build #51 completed successfully (run 47782574821). The compact-layout source commit is queued for its own CI validation; no physical PXE boot claim is made.


## TFTP file-size-zero / repeated-request diagnosis
- User's physical PXE test reached TFTP after DHCP assigned a client address, but reported TFTP flashing/repeating, file size 0, and buffer size 540762; PXE then exited.
- Source review found the TFTP server ignored RRQ transfer options and did not return an OACK with the actual file size for the `tsize` option. It also ignored requested block size and timeout options.
- Updated `src/EasyPXE/PxeHost.cs` to parse RRQ filename/mode/options, validate octet mode, return OACK with the real file length for `tsize`, negotiate `blksize` (up to 1468 bytes) and timeout, wait for ACK block 0, then transfer DATA blocks and verify ACKs.
- Added activity entries with the requested filename, actual file size, negotiated block size, retries, bytes sent and completion/error state.
- Source commit: 1b09162e5e10c879ef5b24e656b40e59a6e2508c.
- Build and physical PXE verification: pending. Do not claim the TFTP fix or Zorin boot is successful until a new artifact is built and tested on the target PC.


## Follow-up: repeated TFTP file-not-found on client
- User reports the client receives an IP, then PXE repeatedly reports TFTP and the app reports "TFTP file not found".
- The first TFTP fix commit (1b09162) built successfully as Actions run #54, but the user test exposed a separate path-resolution issue.
- Updated TFTP lookup to normalize leading/directory path prefixes, check the boot root and Casper subfolder, search recursively within BootFiles, and log the exact requested filename plus searched root.
- If a requested file is genuinely absent, the server now sends a TFTP ERROR code 1 response rather than silently ignoring the request.
- Follow-up commits: 63629a6 (lookup/error response), 433c744 (TFTP error packet construction correction).
- Current follow-up build is not yet confirmed. Re-test only with an artifact built from the latest main commit; do not reuse run #54 artifact as it predates this follow-up.


## 0.06 larger activity window and TFTP diagnostics
- Increased the default window size to 800x760 and minimum size to 780x700 so the live activity list has substantially more vertical room.
- Corrected the activity/status layout to position the status line relative to the client-area height and let the activity list expand with the window.
- Added startup inventory entries for files available in the TFTP boot root and Casper directory, including exact sizes.
- Added a TFTP RRQ log with the exact requested filename, transfer mode, and request options before file resolution.
- Added a UEFI x64 fallback mapping from firmware's standard BOOTX64.EFI request to the packaged ipxe.efi payload; other unknown names still receive a proper TFTP file-not-found response.
- Source commits: 08f76192a4b9e250a51935e2f01eb7a856c2948b and 12fb16f64c7ac2b9f8b4ca0a61e15c0729d3fe78.
- Build and physical PXE/TFTP verification: pending. Version remains 0.06 until build and baseline validation succeed.


## 0.07 selected ISO path and source-file handling
- User identified that the boot image is stored outside the application directory (example: D:\Recovery\Windows Backup) and that the visible missing-file behavior made it appear the app searched only beside its executable.
- Preserve the complete absolute path selected in the file picker and remember it under %LocalAppData%\RyooJaesang\EasyPXE\selected-image.txt.
- On server start, open and validate the selected ISO at its actual source location; report the full source path and exact byte size in the activity log.
- Keep the original ISO at its selected location. Do not copy it into the executable folder. Pass the same absolute path to ISO extraction and the HTTP ISO endpoint.
- Move generated kernel/initrd and copied BIOS/UEFI iPXE payloads into a writable per-user LocalAppData boot cache, rather than writing extracted files beside the executable.
- Log both the original ISO path and the separate boot-cache path so the user can distinguish source image from served boot files.
- CI compile/package verification pending. Physical PXE boot remains unverified; XP/98 ISO boot methods are not implemented by the Zorin Casper path.


## 0.07 branded application information window
- Added a dedicated information button beside Help.
- The About window displays the Easy PXE application icon and name, version 0.07, development date (2026-12-07), the project team logo, and the exact credit line "Ryoo Jaesang & 최피디".
- Windows XP and Windows 98 are not supported by the current Zorin Casper/iPXE Linux boot workflow. Their network installation/boot methods require separate implementations and are not advertised as working.
- CI build and package verification pending. Physical PXE boot remains unverified.


## 0.07 live activity horizontal scrolling
- User reported that the activity list had vertical scrolling but no horizontal scrollbar, hiding the ends of long file paths and diagnostic messages.
- Enabled the ListBox horizontal scrollbar and dynamically recalculated its horizontal extent from the currently retained activity entries, while preserving the existing vertical scrolling and 100-entry limit.
- Source commit: 4b4318f8853752f06cc161eb4bb4f2982e0745a2.
- CI build pending; physical PXE behavior unchanged and remains unverified.


## 0.08 interface cleanup and per-user data directory
- Removed the Help button and its help dialog entirely, as requested.
- Replaced the filled rectangular About button with a small transparent circled-information glyph; it still opens the application information window.
- Changed selected-image settings and generated BootFiles cache from a developer-name subfolder to %LocalAppData%\\EasyPXE, so the path is independent of the Windows account display name.
- Updated window title, About version, assembly/package version and artifact naming to 0.08 (the next build after successful 0.07).
- Source commit: fe8f0092101847f4b28118edc869626a68d86029; project version commit: 0a22145c2a182da4febe8881c5688d10f060f0a3; workflow commit: 7f5011f5cef91277dee22d7417756bb062940b6f.
- CI build and package verification pending. Physical PXE boot remains unverified.


## 0.08 About dialog wording refinement
- Removed the phrase “함께 만드는 사람들” from the application information window; kept the team logo and the exact developer credit.
- Moved the developer credit slightly upward to keep the layout balanced.
- Source commit: e2b102e8fd621c157609a802753f53e40c2616f0.
- A fresh CI build is required because the earlier 0.08 run began before this final wording change.


## 0.08 one-click GitHub diagnostic log upload
- Added a single **GitHub 로그 전송** button beside the real-time activity heading.
- Each upload creates a uniquely timestamped file under the repository's `logs/` directory; filenames include UTC date/time and a short random suffix to prevent collisions.
- Captures app/environment details, current status, selected ISO filename (not its full local path), and the latest activity entries.
- Saves a local copy first under `%LOCALAPPDATA%\\EasyPXE\\Logs`; failed/cancelled uploads do not delete the local copy.
- First use requires a fine-grained GitHub Personal Access Token restricted to `ryoobach/Easy_PXE` with **Contents: Read and write**. The token is stored encrypted for the current Windows account using DPAPI and is never written into diagnostic logs.
- Added the Windows DPAPI package dependency for protected token storage.
- Source commit: 920512e993803c339b756f231bcbff4aa82a367e; project dependency commit: dd67c4ac2eb1c1d37d6382cc54173d3648c4b11f.
- Build and upload validation pending. Version remains 0.08 until successful build. Physical PXE boot remains unverified.


## 0.08 GitHub 로그 업로드 인증 재시도 및 오류 진단 보완
- 사용자가 새 Fine-grained PAT를 생성하고도 로그 업로드가 실패한다고 보고함.
- 코드 점검 결과, 업로드 요청 전에 토큰을 먼저 로컬 저장하고 있어 인증/권한 오류가 나도 잘못된 토큰이 계속 재사용될 수 있었음.
- HTTP 401/403 응답 시 저장된 토큰 파일을 초기화해 다음 전송 시 새 토큰을 다시 입력하도록 수정.
- GitHub API 응답 본문을 오류 대화상자에 표시해 실제 거부 사유를 확인할 수 있도록 수정.
- GitHub API 버전 헤더 `2022-11-28` 추가.
- 토큰은 업로드 성공 후에만 DPAPI로 저장하도록 변경. 실패 시 로컬 로그는 계속 보존.
- Source commit: 5301e35f78a3b2eef039bb33611c7e630c1b981e.
- CI 빌드 및 실제 GitHub 로그 업로드 검증 대기. 업로드 성공 확인 전까지 기능 완료로 표시하지 않음.


## 0.09 BIOS TFTP filename normalization
- Latest uploaded physical-test log confirms DHCP DISCOVER/OFFER and REQUEST/ACK succeed and assigns client 192.168.77.100.
- The selected Zorin ISO is read from its original D: path; Casper kernel (16,734,280 bytes) and initrd (86,228,157 bytes) are extracted successfully.
- The BIOS PXE ROM requests `undionly.kpxe?`; the trailing question mark was treated as part of the filename, causing TFTP file-not-found despite the boot payload being present in the cache.
- Normalize TFTP RRQ names by removing URI query/fragment suffixes and URL-decoding before resolving the local file. Log both raw request and normalized filename.
- CI build #84 for the preceding 0.08 authentication/log-uploader fix succeeded; artifact EasyPXE-0.08-x64 was produced. User's latest upload is confirmed in logs/.
- Version advanced to 0.09 only after successful 0.08 build; this TFTP fix is queued for its own CI build. Physical PXE boot remains unverified until the user retests with the 0.09 package.


## 0.10 HTTP ISO transfer diagnostics and single-extraction artifact
- New physical-test log logs/EasyPXE_20261207_111246_934_9705ac7d.txt confirms BIOS DHCP assignment, successful TFTP chainload, successful HTTP kernel/initrd delivery, then an HTTP failure while serving the 3,909,091,328-byte Zorin ISO: "지정된 네트워크 이름을 더 이상 사용할 수 없습니다."
- Added per-request client IP, requested path, HTTP method/status, Range start, requested transfer length, and full file size to server activity.
- Added measured HTTP transfer progress entries at 5% intervals with sent bytes, transfer target bytes, full file size, and percentage.
- On client disconnect/write failure, record exact bytes sent, percentage, client IP, Range header, exception type, and exception message; treat it as a client-side transfer interruption rather than implying the server process itself failed.
- Updated server UI wording from client download perspective to server-side "클라이언트로 파일 전송 중".
- Corrected artifact packaging: upload the prepared EasyPXE-0.10-x64/ directory directly as the GitHub Actions artifact instead of placing a ZIP inside the artifact ZIP. The downloaded artifact now contains the executable and support folders directly, avoiding the same-name double extraction.
- Source and packaging changes committed for version 0.10. CI build and artifact inspection pending. Physical ISO transfer and successful Zorin desktop boot remain unverified until the user retests.


## 0.11 Zorin Casper URL handoff and direct-interface HTTP delivery
- Latest 0.10 physical-test log (logs/EasyPXE_20261207_114446_243_86545f77.txt) confirms the BIOS client receives DHCP, chainloads iPXE, and downloads the kernel and initrd completely, but the ISO HTTP transfer is terminated by the client at 981,467,136 / 3,909,091,328 bytes (25%). The server records HttpListenerException: "지정된 네트워크 이름을 더 이상 사용할 수 없습니다."
- Updated the iPXE kernel command line to use the current Casper spelling `iso-url=` for the live ISO, retaining `ip=dhcp` and enabling `debug=1` to expose more initramfs diagnostics. Removed the redundant explicit `netboot=url`; Casper enables URL netboot from the ISO URL parameter.
- Bound the HTTP listener to the selected direct-link server IP rather than all local interfaces, so Wi-Fi/internet can remain connected while PXE HTTP traffic is served only on the USB Ethernet adapter address.
- Disabled HTTP keep-alive for file responses and reduced the server write buffer to 256 KiB to avoid large burst writes and simplify client-side transfer behavior.
- Version advanced to 0.11 for this corrective build. CI compile/package verification pending. Physical Zorin boot is still unverified and must be retested.


## 0.12 HttpListener startup regression correction
- User tested the 0.11 package and uploaded logs/EasyPXE_20261207_121216_326_fd0a9c37.txt. The server configures the direct Ethernet adapter as 192.168.77.1/24 and extracts the Zorin kernel and initrd successfully, but startup fails immediately after preparing the HTTP ISO source with "지정된 네트워크 이름의 형식이 틀립니다."; DHCP/TFTP/HTTP ready messages are never emitted.
- The 0.11 change from the previously working wildcard HttpListener prefix to an IP-specific prefix is the only new listener startup change and is the likely regression. Restore the wildcard prefix `http://+:8080/`; retain the direct-link server IP in DHCP/iPXE URLs, Casper `iso-url=` handoff, HTTP keep-alive disablement, and 256 KiB response buffer.
- Advance the next package to 0.12 because 0.11 already built successfully. CI build pending; physical server startup and Zorin boot must be retested.


## 0.13 HTTP 대용량 ISO 전송 안정화 시도
- 0.12 사용자의 최신 로그(logs/EasyPXE_20261207_124329_279_615349ce.txt)에서 Bodhi ISO 1,290,584,064 bytes 전송이 727,973,888 bytes(56%)에서 연결 종료됨을 확인. DHCP 요청/응답, BIOS iPXE 체인로딩, vmlinuz 11,586,408 bytes 및 initrd 117,857,411 bytes 전송은 완료됨.
- HTTP 전송 예외는 클라이언트 192.168.77.100과의 연결에서 발생했고 Range 헤더는 없었음.
- HTTP 응답 스트림의 전송 단위를 256 KiB에서 64 KiB로 낮추고 각 청크 기록 후 FlushAsync를 수행해 대용량 파일 전송 시 버퍼링을 줄이고 전송 흐름을 더 자주 네트워크 스택에 전달하도록 변경.
- 앱 창 제목, Assembly/File/Informational 버전, 진단 로그 버전 및 Actions artifact 이름을 모두 0.13으로 통일.
- CI 성공 여부 확인 전까지 0.13 성공 빌드로 간주하지 않음. 물리 PXE 재시험은 새 artifact로 별도 확인 필요.


## 1.04 HTTP 전송 및 Casper 인자 일치화 / UI 정리
- 기준: 사용자가 지정한 다음 버전 1.04. 버전 표기는 앱 창, 정보창, 진단 로그, Assembly/File/InformationalVersion, Actions 산출물 이름을 1.04로 통일.
- 최신 사용자 로그 `logs/EasyPXE_20261207_214652_717_3ad6dc98.txt` 확인: BIOS DHCP 및 iPXE 체인로딩 정상, vmlinuz 11,586,408 bytes 및 initrd 117,857,411 bytes HTTP 전송 완료. Bodhi ISO 1,290,584,064 bytes는 728,039,424 bytes(56%)에서 클라이언트 192.168.77.100 연결이 종료되었고 Range 요청은 없었음.
- 소스 점검에서 TFTP로 실제 배포되는 `boot.ipxe`는 `netboot=url url=...`를 사용하지만 HTTP의 `/boot.ipxe` 응답은 `iso-url=...`를 사용해 Casper 부팅 인자가 서로 달랐음. 두 경로를 `boot=casper ip=dhcp iso-url=...`로 일치.
- HTTP ISO 전송은 64 KiB 단위로 매번 FlushAsync를 호출하던 방식을 1 MiB 버퍼 쓰기 + 응답 완료 시 flush로 변경. 전송 진행 UI 콜백은 250ms 간격으로 제한해 대량 BeginInvoke 큐 누적 방지. 사용자 에이전트도 전송 시작 로그에 기록.
- UI: 상태/전송 패널을 단일 카드로 통합. 오류 시 카드 제목은 `PXE 작업 오류`, 상세 오류는 같은 카드 안에 표시. 맨 아래 중복 상태 표시줄 제거. 서버 실행 전 4단계 안내를 표시하고 실행 중 숨김. 서버 실행 중 다이렉트/공유기 탭 비활성화, 종료/시작 실패 시 다시 활성화.
- 빌드 및 패키지 검증: 대기. 물리 PXE 전송/부팅 검증: 대기. 성공 확인 전 1.04 성공 빌드로 간주하지 않음.


## 1.05 Casper ISO 네트워크 부팅 인자 호환성 수정
- 기준: 1.04 (Actions run #149) 빌드 성공 후 다음 버전 1.05.
- 사용자 진단 로그 `logs/EasyPXE_20261207_224910_479_f9906099.txt` 확인: HamoniKR Hanla 5.0 ISO 3,405,774,848 bytes. BIOS DHCP가 클라이언트 192.168.77.100에 주소를 할당하고 iPXE가 실행됨. 커널 11,780,352 bytes 및 initrd 50,240,387 bytes HTTP 전송은 모두 100% 완료. 그러나 `/boot.iso` 요청이 기록되지 않아 Casper가 라이브 ISO를 네트워크에서 가져오지 못한 상태로 판단.
- 1.04의 TFTP 및 HTTP iPXE 스크립트가 모두 `iso-url=`을 전달하고 있었음. HamoniKR 5.0 기반 Ubuntu 22.04 계열 Casper에서는 `url=` 및 `netboot=url` 방식이 호환되므로, 두 스크립트의 인자를 `boot=casper ip=dhcp netboot=url url=http://서버:8080/boot.iso`로 통일.
- 향후 로그에서 `/boot.iso` HTTP 요청과 ISO 전송 시작/완료 여부를 확인할 것. ISO 다운로드와 실제 라이브 데스크톱 진입은 아직 검증되지 않음.
- ISO 분석 메시지와 오류 문구에서 Zorin 전용 표현을 제거하고 Casper 기반 Linux 일반 표현으로 수정.
- 앱 창/정보창/로그/Assembly/File/InformationalVersion/Actions 산출물 표기를 1.05로 통일.
- CI 빌드/패키지 검증: SUCCESS (Actions run #150, run ID 47939959655, commit 7cd3e8bc6e58a04dd5e4449e85dfb97b05ef958d). Artifact: `EasyPXE-1.05-x64` (artifact ID 16113858038, 1,171,638 bytes). ZIP 내부 확인: EasyPXE.exe, BootFiles/ipxe.efi, BootFiles/undionly.kpxe, Resources/js_choiPD_icon.png 포함.
- 물리 PXE 재시험 대기: 새 1.05 패키지에서 `/boot.iso` 요청 및 ISO 전송 완료, 라이브 데스크톱 진입 여부를 확인해야 함.


## 1.06 부팅 이미지 선택 잠금 및 대용량 ISO 전송 재검증
- 기준: 1.05 빌드 성공 후 다음 빌드 번호 1.06.
- 최신 1.05 사용자 로그에서 Casper Wget의 /boot.iso 요청 확인. Bodhi ISO 1,290,584,064 bytes는 727,711,744 bytes(56%)에서, Zorin ISO 3,909,091,328 bytes는 981,467,136 bytes(25%)에서 클라이언트 연결 종료. 두 로그 모두 Range 헤더 없이 클라이언트 연결이 종료됨.
- 서버 실행 중 부팅 이미지 찾기 버튼과 입력란을 비활성화하고, 서버 시작 실패 또는 연결 해제 시 다시 활성화하도록 수정.
- 앱 창, 정보창, 진단 로그, Assembly/File/InformationalVersion 및 Actions 산출물 이름을 1.06으로 통일.
- CI 빌드/패키지 검증 및 실제 PXE 재시험 대기. CI 성공만으로 실제 네트워크 부팅 성공으로 간주하지 않음.


## 1.07 HTTP ISO transfer compatibility and PXE architecture diagnostics
- 1.06 user logs confirm the same failure across two different Casper-based Linux images on the same BIOS client (192.168.77.100): Zorin OS 18.1 ISO (3,909,091,328 bytes) ended at 981,467,136 bytes (25%); HamoniKR Hanla 5.0 ISO (3,405,774,848 bytes) ended at 895,483,904 bytes (26%).
- Both tests completed DHCP, iPXE chainloading, kernel download and initrd download. The ISO GET was HTTP 200, User-Agent Wget, no Range header. Windows HttpListener then observed the client connection closing (HttpListenerException: network name no longer available). This points to a common large-ISO HTTP/client transfer issue, not a kernel/initrd download failure. The exact client-side reason is not yet established.
- 1.07 experiment: serve a full ISO response using HTTP/1.1 chunked transfer encoding rather than a single multi-gigabyte Content-Length response; retain fixed-length 206 responses for explicit byte-range requests. Use 256 KiB writes for full ISO chunked delivery.
- Added suffix byte-range support (bytes=-N), clearer response-mode logging, transfer elapsed time and average throughput.
- DHCP Option 93 logging now distinguishes Legacy BIOS x86, UEFI IA32, UEFI EFI Byte Code, UEFI x64 and UEFI ARM64. The current package explicitly identifies IA32/ARM64 as unsupported rather than mislabeling them as BIOS; supported payloads remain BIOS x86 and UEFI x64.
- Updated app, assembly, diagnostic and Actions artifact labels to 1.07.
- CI compile/package verification pending. The chunked ISO delivery is an experiment; it is not considered fixed until Zorin and HamoniKR complete ISO delivery and reach the live desktop on the user's client. No physical PXE validation is claimed.

 
## 1.08 Casper boot arguments and initramfs capacity
- 1.07 CI succeeded (Actions run #159, artifact EasyPXE-1.07-x64). The user's latest 1.07 log (logs/EasyPXE_20261208_055436_662_a5d3301f.txt) confirms kernel and initrd delivery completed, but the ISO transfer again stopped at 895,483,904 / 3,405,774,848 bytes (26%) while using HTTP/1.1 Chunked. Do not ask the user to resend this log.
- For the currently implemented Casper-based Ubuntu/Debian Live boot path, explicitly generate ip=dhcp, boot=casper, netboot=url, url=http://server:8080/boot.iso and ramdisk_size.
- Compute ramdisk_size in KiB from the selected ISO's actual byte size plus 256 MiB headroom. Log the exact effective arguments and ISO size. ramdisk_size sets the ramdisk capacity limit; it does not create physical RAM.
- Keep the 1.07 chunked HTTP and range implementation unchanged for this test, so the next physical test also shows whether the Casper ramdisk argument resolves the repeated cutoff.
- RHEL/Rocky/AlmaLinux installer parameters (inst.repo=/inst.stage2=) are a separate profile and are not applied to Casper.
- Update app title, About, diagnostic log, assembly/file/informational versions, and artifact name to 1.08.
- CI and physical boot validation pending.


## 1.09 실제 TFTP boot.ipxe 인자 경로 수정
- 1.08 CI build succeeded (Actions run #163, run ID 47999184812), but the user's 1.08 physical test log logs/EasyPXE_20261208_061127_593_4b137c4c.txt shows the Zorin OS 18.1 ISO still stops at 982,253,568 / 3,909,091,328 bytes (25%) after 87.5 seconds using HTTP/1.1 Chunked; server reports client connection closed. Kernel and initrd downloads complete.
- Root cause of unchanged kernel arguments: the client obtains boot.ipxe through TFTP (confirmed by TFTP RRQ boot.ipxe in the log), while 1.08 only changed the HTTP fallback script in PxeHost.HandleHttp. The actual TFTP script is generated separately in Program.cs and still contained the old fixed argument string without dynamic ramdisk_size. The new 1.08 arguments therefore never reached the client.
- Fix the actual TFTP boot.ipxe generator in Program.cs: calculate ramdisk_size in KiB from the selected ISO file length plus 256 MiB headroom, include ip=dhcp boot=casper netboot=url url=http://server:8080/boot.iso, and write the exact generated kernel arguments and ISO byte size to the activity log. Keep the HTTP fallback script's parameters consistent.
- Keep the 1.07/1.08 HTTP chunked transfer implementation unchanged for this test. The 1.08 transfer cutoff remains unresolved; do not claim this kernel-argument fix resolves the separate HTTP transfer failure until physical retest.
- Update app title, About, diagnostic log, Assembly/File/InformationalVersion and Actions artifact name to 1.09.
- CI build/package and physical PXE retest pending.


## 1.10 Bodhi ramdisk 부팅 인자 실험
- 기준: 1.09 빌드 이후 다음 버전 1.10.
- 1.09의 Bodhi 7.0.0 실제 로그에서 ISO 1,290,584,064 bytes 중 992,215,040 bytes(76%)가 90.8초 동안 전송된 뒤 클라이언트 연결이 종료됨. Zorin의 이전 로그도 약 87.5초 후 중단되어 두 사례 모두 특정 파일 크기보다는 공통 전송/클라이언트 제한 가능성을 시사하지만, 90초 자체가 원인으로 확정된 것은 아님.
- Bodhi에서만 사용자가 제안한 `root=/dev/ram0` 및 `ramdisk_size=2500000` 조합을 실험하도록 TFTP boot.ipxe와 HTTP fallback 스크립트의 커널 인자를 일치시킴. ISO 파일명에 Bodhi가 포함된 경우에만 적용하고, 다른 Casper ISO는 기존 동적 ramdisk_size 인자를 유지.
- 이 변경은 실험적 호환성 검사이며 저메모리 네트워크 마운트 구현이 아님. `fetch=`는 squashfs를 RAM으로 내려받는 방식일 수 있어 저메모리 해법으로 단정하지 않으며, NFS/HTTPFS는 initrd 지원 여부 확인 후 별도 프로파일로 구현.
- CI 성공과 Bodhi 실제 부팅/전송 완료는 별도 검증. Zorin의 대용량 ISO 전송 문제는 이 Bodhi 전용 인자로 해결된 것으로 간주하지 않음.


## 1.11 Bodhi nomodeset 호환성 실험
- 기준 소스: main 8e193205fa2e9b08e0bc773c5d91fe7fb733775e (1.10 성공 빌드 이후 최신 진단 로그 포함).
- Bodhi 전용 TFTP boot.ipxe와 HTTP fallback 커널 인자에 `nomodeset`을 추가하고, 기존 `root=/dev/ram0` 및 `ramdisk_size=2500000` 설정은 유지.
- Program 창 제목, 정보창, 진단 로그, .NET Version/FileVersion/InformationalVersion 및 Actions 산출물 이름을 1.11로 통일.
- 다른 ISO의 커널 인자, HTTP chunked/range 전송 로직, `acpi=off`는 변경하지 않음.
- 목적: Samsung R60 / ATI Radeon Xpress 1250 환경의 `interrupt took too long` 증상에 대해 그래픽 KMS 비활성화가 영향을 주는지 단일 변수로 확인.
- CI 빌드 결과: SUCCESS (Actions run #173, run ID 48006914771; commit 3936a8d7e70b750692d9a48812fa0a8c10a85630).\n- Artifact: EasyPXE-1.11-x64 (artifact ID 16144460803; ZIP 1,172,789 bytes).\n- .NET x64 publish, portable package assembly 및 artifact upload 모두 성공.\n- PXE 실기기 검증: 사용자 R60에서 Bodhi 재시험 대기. CI 성공은 실제 `nomodeset` 부팅 성공을 의미하지 않음.

## 1.50 자동 이미지 분석 및 서버 추출 구조 (초기 구현)
- 사용자가 새 설계 방향을 확정함: ISO/WIM 파일명과 무관하게 이미지 내부를 분석해 OS 이름·버전·빌드 정보를 표시하고, 서버 실행 전에 부팅/설치 파일을 서버 임시폴더에 준비한다. 클라이언트에 ISO 전체를 전송하는 기존 방식을 중단한다.
- 테스트 이미지 범위: Zorin OS, HamoniKR, Bodhi Linux, Windows 7/10/11, Windows XP SP3, Windows 98 SE. Linux는 Debian/Ubuntu 계열을 우선한다.
- ImageAnalyzer.cs 추가: ISO를 Windows 이미지 마운트로 열어 서버 임시폴더에 추출하고, .disk/info 및 os-release 기반 Linux 식별, DISM 기반 WIM/ESD 제품/버전/아키텍처 식별, XP/98 설치 미디어 마커 식별을 구현.
- Casper/Debian Live 이미지에서 커널/initrd를 PXE 캐시에 준비하고, filesystem.squashfs의 상대 경로를 분석 결과로 보관한다.
- HTTP 서버의 /boot.iso 원본 전체 제공 경로를 제거하고 /image/... 아래의 추출 파일만 요청 경로에 따라 제공하도록 변경. 경로 탈출을 막기 위해 추출 루트 내부 경로만 허용한다.
- Linux iPXE 인자는 ISO 전체 URL 방식에서 fetch=http://server:8080/image/.../filesystem.squashfs 방식으로 변경한다. 즉 ISO 전체가 아닌 라이브 파일시스템 squashfs만 요청한다.
- Windows ISO/WIM/ESD의 OS 식별 및 부팅 파일 추출을 추가했으나, Windows 전용 PXE 부팅 프로파일은 아직 구현되지 않았다. XP/98 네트워크 부팅도 후속 작업이다.
- 주의: fetch 방식은 ISO 전체 다운로드를 없애지만 squashfs 파일 자체는 클라이언트가 내려받는다. NFS/SMB 방식의 완전한 온디맨드 파일시스템 마운트로 오인하지 않는다.
- 버전: 1.50 (사용자 지정 시작 번호). CI 빌드 및 실제 이미지 분석/네트워크 부팅 검증 대기.

## 1.50 CI 빌드 결과 기록
- 최종 소스 기준 커밋: a33dfc377a75deb83e38c03459940930146299b3.
- GitHub Actions run #186 (48181559505): SUCCESS.
- x64 .NET 8 Release publish, portable package assemble, artifact upload 단계 모두 성공.
- Artifact: EasyPXE-1.50-x64 (artifact ID 16226876552, 1,179,639 bytes).
- 앱 표시 버전/Assembly 버전/Actions artifact 이름: 1.50.
- 실제 Windows PC에서 ISO 마운트·전체 파일 추출·OS 자동 식별을 실행한 검증은 아직 수행하지 않음.
- 실제 PXE 클라이언트의 BIOS/UEFI 부팅 및 fetch 방식의 filesystem.squashfs 전달도 미검증. CI 성공은 실제 이미지 처리나 PXE 부팅 성공을 의미하지 않음.


## 1.51 단일 상태 버튼 및 이미지 준비 진행 창
- 1.50 성공 빌드(run #186) 이후 UI 동작 변경을 1.51로 적용.
- 기존 다이렉트/공유기 탭과 상태·전송·실시간 로그 패널은 유지.
- 별도 "연결 해제" 버튼을 제거하고 단일 작업 버튼을 사용: 이미지 선택 전 비활성, 이미지 선택 후 "압축풀기", 준비 완료 후 "서버 연결", 서버 실행 후 "연결 해제".
- "찾기"는 이미지 파일 선택 전용으로 유지. 새 이미지를 선택하면 기존 분석 결과를 폐기하고 다시 "압축풀기" 단계로 초기화.
- 압축 해제/분석은 서버 실행과 분리. 진행 창에서 실제 복사 바이트/전체 바이트 기준 진행률을 표시. WIM/ESD도 스트림 복사량 기준 진행률 표시.
- 준비 실패 시 진행 창을 닫고 버튼을 "압축풀기"로 되돌리며 서버는 시작하지 않음. 준비 성공 후 OS 식별 결과를 표시하고 버튼을 "서버 연결"로 변경.
- 서버 연결 성공 후 버튼은 "연결 해제"로 변경. 연결 해제 후 준비된 이미지는 유지하고 버튼을 "서버 연결"로 복귀.
- CI 빌드와 실제 이미지 준비/네트워크 부팅 검증은 별도로 기록.
- CI 결과: pending.


## 1.51 빌드 결과
- GitHub Actions run #195 (run ID 48182853495), commit 985b7553b6359816a62f2f6806a96e33b8084b15: SUCCESS.
- Artifact: EasyPXE-1.51-x64 (artifact ID 16228092384, 1,182,497 bytes).
- .NET x64 publish, package assembly, and artifact upload succeeded.
- 실제 ISO/WIM 압축 해제 진행률 표시, 사용자 이미지 분석, 실제 클라이언트 PXE 부팅은 아직 사용자 PC에서 별도 검증 필요.

## 1.52 저장된 이미지 경로 복원 시 버튼 활성화
- 1.51 성공 빌드 이후 시작 시 저장된 이미지 경로가 복원되면 "압축풀기" 버튼을 바로 활성화하도록 수정.
- 시작 안내 문구에 이미지 찾기와 압축풀기 단계를 명시하고, OS 정보 안내 문구를 새 흐름에 맞춤.
- CI 결과: pending.


## 1.53 화면 간격 및 기존 이미지 준비 캐시 재사용
- 제거: 메인 화면의 단계 안내 문구(랜 케이블 연결, 이미지 찾기, 압축풀기, 서버 연결, 클라이언트 부팅 번호 안내).
- 헤더를 위로 올려 타이틀바 아래 여백을 줄이고, "네트워크 부팅 서버"를 "Easy PXE Boot" 오른쪽에 같은 줄로 배치.
- 부팅 이미지 경로 입력 칸을 확장하고 "압축풀기/서버 연결/연결 해제" 단일 상태 버튼 폭을 줄임.
- 상단 탭과 이미지 패널도 위로 이동하고, 안내 문구 제거 공간에 맞춰 상태·활동 패널을 위로 배치.
- 이미지 준비 캐시를 원본 전체 경로 + 파일 크기 + 마지막 수정 시각의 SHA-256 지문별 디렉터리로 분리. 서로 다른 이미지가 캐시를 덮어쓰지 않도록 함.
- 이미지 분석/추출 성공 후에만 manifest를 원자적으로 기록. 앱 시작 시 저장된 이미지의 원본 지문과 manifest를 대조하고 핵심 추출 파일을 확인해 캐시가 유효하면 재압축 해제를 생략하고 바로 "서버 연결" 상태로 시작.
- Linux 캐시 재사용 시 공유 PXE 부팅 폴더의 커널/initrd도 해당 이미지의 캐시에서 복구. 원본 경로/크기/수정 시각이 달라지면 새 캐시로 재추출.
- CI 빌드 및 캐시 실사용 검증 pending.


## 1.53 빌드 실패 및 수정
- GitHub Actions run #206 (run ID 48183874604), commit f1a3de1f9743e278839b1e53cd413cb9c04fa068: compile failed at Program.cs line 72 due to malformed browse-button constructor expression introduced while adjusting the button layout.
- 정식 버전 번호는 유지(1.53). 생성자 인자 괄호를 바로잡고 재빌드한다.
- No artifact was produced by the failed run.


## 1.53 빌드 성공 및 ISO 추출 용량 이상 수정 계획
- Actions run #212 (run ID 48186312958), commit 3d8769593252148b08920c53abc6fc0c4d7505bb: SUCCESS.
- Artifact: EasyPXE-1.53-x64 (artifact ID 16228383658, 1,184,769 bytes). x64 publish, portable package assembly, artifact upload all completed.
- 사용자 Bodhi 이미지 추출 중 전체 크기가 50,791,994,171 bytes로 표시되는 이상 현상 보고. 이전 Bodhi 7.0.0 원본 ISO 크기 기록은 1,290,584,064 bytes로, 마운트 대상 볼륨 또는 파일 탐색 범위를 잘못 선택했을 가능성이 있음.
- 1.54 수정: Mount-DiskImage 결과에서 드라이브 문자뿐 아니라 볼륨 크기/레이블을 함께 확인. 마운트 볼륨 크기 또는 내부 파일 합계가 원본 ISO 크기의 2배를 초과하면 파일 복사 전에 중단. 실제 ISO 내부 파일 목록만 대상으로 상대 경로를 검증한 뒤 복사하고, 드라이브 전체를 재귀 복사하는 경로 제거.
- 1.54는 원본 ISO 대비 비정상적으로 큰 추출을 방지하는 보호 조치이며, Bodhi 이미지 분석/실제 PXE 부팅은 새 빌드와 사용자 시험으로 별도 확인.
- 1.54 CI 빌드 결과: pending.


## 1.54 Bodhi ISO 마운트 호환성 수정
- 사용자 진단 로그: `logs/EasyPXE_20261209_032301_309_25d649d1.txt`.
- 테스트 환경: Windows 10.0.18363.0, .NET 8.0.34, Bodhi 7.0.0 ISO, 원본 크기 1,290,584,064 bytes.
- 실제 실패 지점은 ISO 내부 추출이 아니라 MountIso의 PowerShell 파이프라인 `Get-DiskImage | Get-Disk | Get-Partition | Get-Volume` 중 `Get-Disk` 단계. Windows 10 1909에서 Disk CIM 객체에 Number 속성이 없다는 오류가 발생.
- 수정: ISO에 한해 `Get-DiskImage -ImagePath $p | Get-Volume`를 직접 사용해 해당 디스크 이미지의 볼륨을 조회. 불필요한 Get-Disk/Get-Partition 의존성을 제거하고, 기존 볼륨 크기 및 내부 파일 합계 검증은 유지.
- 정식 버전은 1.54 유지. 1.54 CI 빌드 결과는 이전 기록에서 pending이므로 성공 전 버전 번호를 올리지 않음.
- CI 빌드 및 Windows 10 1909 실제 Bodhi 마운트/추출 재시험 대기.

## 1.54 빌드 성공 및 Bodhi PXE 재시험 로그
- Actions run #222 (run ID 48220569256), commit 8c0f44ffacacb7fd29c9f016ba672320aeea4513: SUCCESS.
- Artifact: EasyPXE-1.54-x64 (artifact ID 16243839451, 1,185,543 bytes). x64 publish, package assembly, artifact upload 모두 성공.
- 사용자 후속 로그: `logs/EasyPXE_20261209_033208_526_14d1b122.txt`. 앱 버전 1.54, Windows 10.0.18363.0, Bodhi 7.0.0 ISO.
- Bodhi ISO 분석 및 이미지 준비 완료: Bodhi Linux 22.04, x64. 원본 ISO는 1,290,584,064 bytes이며, 서버 추출 이미지 캐시에서 커널/initrd 준비 완료. 50GB 비정상 추출 문제는 이번 로그에서 재현되지 않음.
- PXE DHCP 및 iPXE 체인로딩 확인. vmlinuz 11,586,408 bytes와 initrd 117,857,411 bytes가 HTTP로 각각 100% 전송 완료. undionly.kpxe TFTP 옵션 ACK 재시도/시간초과 기록이 있으나 이후 boot.ipxe 요청 및 커널/initrd 전송이 진행됨.
- 이 로그에는 filesystem.squashfs 요청/전송 기록과 실제 Bodhi 라이브 환경 진입 기록이 없음. 따라서 이미지 준비 및 커널/initrd 전달은 성공, 실제 라이브 부팅은 미확인으로 기록.
- 버전 관리: 1.54는 성공 빌드로 확정. 이후 새 기능/수정 빌드는 1.55부터 시작. 실패한 1.55 시도는 1.55로 재빌드하며 성공 전에는 1.56으로 올리지 않는다. 앱 표시/Assembly/File/InformationalVersion/ZIP artifact 이름을 모두 동일 버전으로 맞춘다.


## 1.55 Windows ISO cache read-only attribute cleanup
- 기준: 1.54 성공 빌드 이후 다음 정식 버전 1.55.
- 사용자 1.54 로그 `logs/EasyPXE_20261209_033912_555_462070db.txt`: Bodhi 7.0.0 ISO 이미지 준비 중 `UnauthorizedAccessException`; `Directory.Delete(preparedRoot, true)`의 재귀 삭제에서 `base_installable` 경로 접근 거부. 캐시 복원 단계에서도 `AppData\\Local\\EasyPXE\\BootFiles\\casper\\vmlinuz` 덮어쓰기 접근 거부가 선행 기록됨.
- 원인 판단: ISO9660에서 복사된 파일/폴더의 읽기 전용 속성이 준비 캐시에 남아 기존 파일 덮어쓰기 및 캐시 재귀 삭제를 차단할 가능성이 높음.
- 수정: 이미지 파일을 캐시에 복사한 뒤 읽기 전용 속성을 제거하고, 캐시 삭제 전 하위 파일/폴더 속성을 정규화. Linux 커널/initrd 및 Windows 부팅 파일 복사, PXE 펌웨어 캐시 덮어쓰기에도 동일한 안전 복사 함수를 사용.
- 앱 제목, 정보창, 진단 로그, Version/FileVersion/InformationalVersion 및 Actions artifact 이름을 1.55로 통일.
- CI 빌드 결과: SUCCESS (Actions run #227, run ID 48222845942; commit b6ed164410e933e136965f5a7666e64ea1c88954). Artifact: `EasyPXE-1.55-x64` (artifact ID 16245414211, 1,185,917 bytes). x64 publish, portable package assembly 및 artifact upload 성공.
- 실제 Windows 10 1909에서 Bodhi ISO 재시험: 대기. CI 성공은 사용자 PC의 접근 거부 문제가 해결되었거나 실제 PXE 부팅이 성공했다는 의미가 아님.


## 1.56 Linux NFS and Windows PE profile implementation
- Source baseline: successful 1.55. Keep the version at 1.56 until CI succeeds.
- Replace the Linux `fetch=filesystem.squashfs` kernel argument with `boot=casper|live netboot=nfs nfsroot=<server>:/images nfsopts=vers=3,tcp`. This is intended to mount the server-exported prepared ISO directory on demand and avoid downloading the squashfs into client RAM.
- Add WinNFSd 2.4.0 as the Windows-hosted NFSv3 service. It is bound to the PXE server address, exports the prepared image root as `/images`, and is stopped with the PXE host. Add a temporary firewall application rule for the helper process.
- Add official iPXE wimboot to the package and generate a Windows PE boot script using the ISO's `boot/BCD`, `boot/boot.sdi` and `sources/boot.wim`. Windows PE is enabled only when all three files exist. XP/98 and other legacy media are not declared supported.
- CI result: pending. Physical tests for Bodhi, HamoniKR, Zorin and Windows PE: pending. No boot success is claimed by this source change alone.

- CI workflow repair: corrected the 1.56 workflow file after the first malformed workflow attempt. The repaired workflow now downloads and validates WinNFSd and wimboot before compiling and packaging. Rebuild status: pending.


## 1.56 WinNFSd immediate-exit correction
- 사용자 실기동 결과: PXE 서버 시작 실패, 상세 메시지 "시작 직후 종료되었습니다. 종료코드 0".
- WinNFSd 2.4.0 공식 소스 `src/winnfsd.cpp`의 `inputCommand()`는 서버 RPC 서비스 초기화 후 `fgets(command, 20, stdin)` 입력 루프를 계속 실행한다. 표준 입력이 EOF이면 대화형 루프가 정상 종료 경로로 빠질 수 있으므로, 기존 숨김 실행 방식에서 표준 입력을 연결하지 않은 것이 즉시 종료의 원인으로 확인됨.
- 수정: WinNFSd를 표준 입력/출력/오류 리디렉션으로 실행하고 표준 입력 스트림을 프로세스 수명 동안 열린 상태로 유지. stdout/stderr를 앱 활동 로그에 연결. 임의의 500ms 생존 확인을 제거하고, WinNFSd가 실제로 출력하는 `Listening on` 문구를 최대 8초 동안 기다려 NFS 준비 완료를 판정. 프로세스 종료 또는 준비 시간 초과는 명확한 실패로 표시.
- WinNFSd 공식 README의 CLI 인자와 실행 예시를 대조했으며 기존 `-addr <IP> -log on <imageRoot> /images` 인자 순서는 유효함.
- 소스 수정 commit: 65c1e46dd44d5985557f0e5d1b6d3464da0c261f.
- 버전은 1.56 유지. 수정본 CI 빌드 및 NFS 실제 마운트/클라이언트 PXE 부팅 검증 대기. 빌드 성공만으로 실제 Linux/Windows PE 부팅 성공을 주장하지 않음.


## 1.57 versioning correction and WinNFSd stdin fix build
- 1.56 had already completed a successful CI build before the user's runtime report. Therefore the subsequent corrected build must be 1.57; do not publish another corrected 1.56 package.
- Corrected WinNFSd process stdin lifetime/readiness implementation is retained.
- Aligned project Version=1.57, FileVersion=1.57.0.0, InformationalVersion=1.57, workflow display label and package/artifact name EasyPXE-1.57-x64.
- Earlier in-flight 1.56 runs are obsolete and must not be given to the user as the corrected build. 1.57 CI and client PXE validation pending.


## 1.57 runtime failure follow-up
- 1.57 CI build: SUCCESS (Actions run #247, run ID 48229568135; commit 7a26369fd0c6ea41b8a25ab554ff2775c15e102a).
- Artifact: EasyPXE-1.57-x64 (artifact ID 16249867502). The package was delivered to the user.
- User reported that PXE server startup still fails on 1.57.
- Latest diagnostic log already present in the repository at the time of analysis is logs/EasyPXE_20261209_043442_536_8ba6ab35.txt; it identifies App version 1.56, Windows 10.0.18363.0, Bodhi Linux 7.0.0-64 and the WinNFSd message "Portmap daemon starts failed.". Do not claim this is a fresh 1.57 log.
- WinNFSd source binds Portmap on TCP and UDP 111 before NFS 2049 and Mount 1058. Upstream WinNFSd issue #63 documents the same message caused by another hidden NFS daemon already running; the reporter resolved it by stopping/uninstalling the conflicting Cygwin NFS server. This is a strong diagnostic lead, not proof of the process on the user's PC.
- Do not automatically terminate unrelated services. The 1.58 diagnostic build records TCP/UDP listeners on ports 111, 2049 and 1058, including PID, process name and executable path where accessible.
- 1.57 has already succeeded as a build; therefore this follow-up is version 1.58. Keep all app/project/file/informational versions and artifact names aligned at 1.58.
- 1.58 CI and physical PXE/NFS validation: pending.


## 1.58 embedded application version label correction
- The 1.58 project metadata and artifact name were updated, but the user-provided 1.56 diagnostic log exposed that Program.cs still hard-coded the window title, About dialog version and diagnostic log App version as 1.56.
- Corrected all three embedded labels in Program.cs to 1.58. This correction remains part of version 1.58; do not increment the version for this failed/inconsistent package.
- Rebuild the corrected 1.58 package and verify the executable's visible title/About version and generated log version before delivery.
- The previously delivered 1.58 artifact is superseded and must not be used.


## 1.58 사용자 실기동 재시험 및 1.59 진단 보강
- 사용자 로그 `logs/EasyPXE_20261209_054320_134_7a874e1b.txt` 확인: App version 1.58. Bodhi 7.0 ISO 분석/추출 및 준비 완료, DHCP UDP 67/TFTP UDP 69/HTTP TCP 8080 시작 후 WinNFSd 2.4.0이 `Portmap daemon starts failed.`를 출력하고 종료 코드 0으로 즉시 종료.
- netstat 진단에서는 TCP/UDP 111, 2049, 1058의 점유 PID가 발견되지 않음. 기존 1.58 진단만으로 포트 점유 여부를 배제할 수 없음.
- WinNFSd upstream issue #72에는 Windows 10에서 HNS/Hyper-V 네트워크 서비스가 포트 바인딩 실패와 연관된 사례가 보고되어 있음. 이는 사용자 PC의 원인으로 확정된 것이 아니며, #63의 숨은 NFS 데몬 사례와 함께 추가 확인 대상임.
- 1.59에서는 Portmap 실패 시 netstat 결과에 더해 IPv4/IPv6 TCP/UDP excludedportrange와 HNS/WinNAT/VMCompute/VMMS 서비스 상태를 자동 기록하도록 진단을 확장함.
- 사용자 PC의 HNS/WinNAT/Hyper-V 서비스나 포트 예약을 자동 변경/중지하지 않음. 해당 진단 결과 확인 후 안전한 해결책을 결정함.
- 1.59 빌드 성공 여부 및 실제 PXE 서버 시작 여부는 별도 기록.

## 1.59 사용자 실기동 로그 분석 및 1.60 진단
- 사용자 로그 logs/EasyPXE_20261209_055354_116_e16f48b9.txt 확인. App version 1.59, Windows 10.0.18363.0, .NET 8.0.34, Bodhi 7.0.0-64 ISO(1,290,584,064 bytes).
- 이미지 분석/추출 캐시 재사용, DHCP UDP 67, TFTP UDP 69, HTTP TCP 8080 시작은 정상. WinNFSd 2.4.0은 Portmap daemon starts failed.를 출력하고 종료 코드 0으로 즉시 종료. 두 차례 시작 시도 모두 같은 결과.
- netstat -ano: TCP/UDP 111, 2049, 1058의 점유 PID 없음.
- IPv4/IPv6 excludedportrange: TCP 5357 및 8080만 확인, UDP 제외 범위는 비어 있음. 111/2049/1058은 제외 범위에 포함되지 않음.
- HNS, VMCompute, VMMS 서비스는 설치되어 있지 않음. WinNAT은 STOPPED. 따라서 HNS/Hyper-V 포트 예약 가설은 이번 환경에서 뒷받침되지 않음.
- 다음 진단에서는 WinNFSd 실행 직전 앱 프로세스가 실제 서버 IP에 TCP/UDP 111, 2049, 1058을 bind해 보고, 성공/실패와 SocketErrorCode/NativeErrorCode를 기록한다. netsh interface ipv4 show addresses도 추가해 지정 IP의 인터페이스 적용 상태를 대조한다.
- 이 단계는 진단 전용이며 기존 프로세스 종료, 서비스 중지, 방화벽/네트워크 설정 변경을 하지 않는다. 1.59 빌드는 성공했으므로 다음 수정 버전은 1.60이다.
- 1.60 CI 빌드 및 사용자 실기동 결과: pending.

## 1.60 첫 빌드 실패 및 재시도
- 1.60 첫 CI 실행(run 263)은 소스 컴파일 전에 WinNFSd 실행 파일 다운로드와 SHA256 검증까지 성공했으나, GNU 공식 사이트에서 GPL-2.0 라이선스 텍스트를 받는 연결이 원격 호스트에 의해 강제 종료되어 실패함.
- 앱 소스 컴파일 단계에는 도달하지 못함. 따라서 1.60 버전은 유지하며 버전 번호를 올리지 않음.
- 빌드 워크플로의 라이선스 다운로드를 SPDX 공식 라이선스 목록의 GitHub 원본을 우선 사용하고 GNU 공식 URL을 대체 경로로 두어 각 URL을 최대 3회 재시도하도록 보완함. 파일 크기도 확인하며, 두 경로 모두 실패하면 명시적으로 실패 처리함.
- 1.60 재빌드 결과: pending.


## 1.61 cache integrity and direct-IP verification
- The 1.60 user log showed WinNFSd `Portmap daemon starts failed` and preflight bind failures (`AddressNotAvailable`, native error 10049) for 192.168.77.1 on TCP/UDP 111, 2049, and 1058. The adapter had no IPv4 address in the captured `netsh interface ipv4 show addresses` output at that time. This does not support the prior port-conflict hypothesis.
- In 1.61, after assigning 192.168.77.1, poll the selected adapter by stable interface ID and require the exact address to appear before starting any PXE service. On timeout, log the adapter's current address configuration and abort safely; normal DHCP restoration remains in place.
- Prepared-image cache manifests now store SHA-256 and byte length for the Linux kernel, initrd, and filesystem.squashfs (and Windows PE boot-critical files). Cache reuse rechecks those files; any missing, size-mismatched, or hash-mismatched file invalidates the cache and triggers a fresh extraction. Other image types hash all prepared files.
- Build version is 1.61 because the 1.60 workflow build completed successfully; only successful builds advance the version.


## 1.62 실제 IP 확인과 NFS 직전 재검증
- 사용자 1.61 로그 `logs/EasyPXE_20261209_061917_301_a079ef2b.txt` 확인: 앱은 이더넷 3에 `192.168.77.1/24`가 적용되었다고 기록했지만, WinNFSd 실패 시점의 `netsh interface ipv4 show addresses`에는 해당 어댑터가 DHCP 사용 안 함으로 표시되면서 IPv4 주소가 전혀 나타나지 않음. 같은 시점 TCP/UDP 111, 2049, 1058 바인딩은 모두 `AddressNotAvailable`(10049). 포트 점유 PID 및 제외 포트 범위 문제는 확인되지 않음.
- 원인 범위를 IP 적용/유지 상태로 좁힘. .NET 네트워크 인터페이스 열거 결과만으로 IP 적용을 판정하지 않도록 변경.
- 1.62에서는 선택 어댑터에 대한 `netsh interface ipv4 show addresses name=...` 결과에서 기대 IP가 정확히 나타나는지 확인하고, 해당 IP에 실제 UDP 소켓 바인딩이 되는지도 검사한다. 실패하면 주소를 한 번 재등록하고 최대 10초 재확인.
- DHCP/TFTP/HTTP 서비스를 열기 직전이 아니라 **NFS 서버를 시작하기 직전에도** 같은 검증을 다시 수행해 IP 유실을 방지/탐지한다. 확인 실패 시 NFS를 시작하지 않고 기존 DHCP 설정 복구.
- 이미지 캐시 무결성 검증은 1.61의 SHA-256 검증 구조를 유지.
- 1.61은 성공 빌드이므로 다음 버전 1.62. CI 및 사용자 PXE 부팅 검증은 별도 기록.


### 1.62 첫 빌드 실패 및 수정
- Actions run #268 (run ID 48243244442), commit 6e96d521b2918aefefb32b8aa3dd17b73352df1d: C# 컴파일 실패. Program.cs의 IP 상태 문자열 분리 코드에서 줄바꿈 문자 리터럴이 잘못 이스케이프되어 CS1012 발생.
- 네트워크 로직 컴파일 단계에서 중단되었으며 정식 버전은 1.62 유지. 문자 리터럴을 올바르게 수정해 같은 1.62로 재빌드.


## 1.63 NFS 준비 완료 판정 개선
- 사용자 1.62 로그 `logs/EasyPXE_20261209_063043_165_ac38c842.txt` 확인: IP 적용 및 실제 UDP 소켓 바인딩, TCP/UDP 111·2049·1058 사전 점검은 모두 성공. DHCP/TFTP/HTTP 시작 후 WinNFSd의 `Listening on` 텍스트를 8초 동안 받지 못해 시간 초과.
- WinNFSd 2.4.0은 리디렉션된 콘솔 출력에서 준비 메시지가 지연/버퍼링될 수 있으므로 해당 문구만을 준비 완료 조건으로 사용하지 않도록 변경.
- 1.63은 WinNFSd 프로세스가 실제로 소유한 netstat TCP LISTENING 및 UDP 바인딩 상태를 확인한다. 서버 IP(또는 wildcard)에 TCP/UDP 111, 2049, 1058 여섯 엔드포인트가 모두 확인될 때 준비 완료로 판정. 15초 내 확인 실패 시 PID와 해당 프로세스 포트 정보를 로그에 남긴다.
- NFS 실제 클라이언트 마운트 및 Bodhi 부팅은 사용자 시험으로 별도 검증한다.


### 1.63 첫 빌드 실패 및 수정
- Actions run #272 (run ID 48244543350)에서 PxeHost.Start() 내부 await 사용으로 CS4033 컴파일 오류 발생.
- PxeHost 시작 메서드를 비동기 Task 반환으로 바꾸고 호출부에서 await하도록 수정. 정식 버전은 1.62 유지, 같은 1.63으로 재빌드.


## 1.64 DHCP/TFTP/HTTP/NFS 단계별 네트워크 진단
- 1.63 사용자 로그에서 WinNFSd의 RPC TCP/UDP 111·2049·1058 실제 수신 준비는 성공했으나, DHCP/TFTP/HTTP/NFS 클라이언트 요청 흔적은 확인되지 않음. 이는 서버 준비와 클라이언트 요청 수신을 분리해 판단해야 함을 의미함.
- 기존 코드에 TFTP RRQ/전송 진행 및 HTTP 파일 요청/전송 기록이 있음을 확인. 1.64에서는 DHCP 수신 UDP 패킷의 출발지, 길이, BOOTP 헤더, XID, MAC, DHCP 메시지 유형과 응답 OFFER/ACK 송신을 명시적으로 기록하도록 보강함. 형식이 맞지 않거나 지원하지 않는 DHCP 패킷도 조용히 버리지 않고 이유를 남김.
- WinNFSd stdout/stderr는 기존 이벤트 로그로 수집되며, NFS 실제 클라이언트 마운트/파일 접근은 WinNFSd 로그에서 별도 확인해야 함. RPC 소켓 준비만으로 NFS 마운트 성공을 주장하지 않음.
- 다음 사용자 시험에서 DHCP 로그가 없으면 DHCP 브로드캐스트가 앱까지 도달하지 않은 단계, DHCP는 있으나 TFTP가 없으면 부트파일 요청 단계, TFTP 이후 HTTP가 없으면 iPXE 스크립트/커널 로드 단계, HTTP 완료 후 NFS 접근이 없으면 initramfs/NFS 마운트 단계를 구분할 수 있음.
- 1.64는 진단 보강 빌드. CI 성공과 물리 클라이언트 부팅 성공은 별도로 기록.


## 1.65 DHCP 미수신 구간 및 Windows 네트워크/방화벽 진단
- 1.64 사용자 로그 `logs/EasyPXE_20261209_065621_006_32fb0090.txt` 확인: 앱 버전 1.64, Windows 10.0.18363.0, Bodhi 7.0.0-64. DHCP/TFTP/HTTP/NFS 서비스 준비는 완료됐으나 DHCP 수신 패킷, TFTP RRQ, HTTP 요청이 모두 없었음. 따라서 DHCP 응답 생성이나 Bodhi 커널/NFS 단계까지 도달한 증거가 없음.
- 1.65는 DHCP 소켓의 실제 LocalEndPoint와 브로드캐스트 수신 설정을 기록하고, 선택한 이더넷 어댑터의 ID/상태/속도/MAC/IPv4 주소·마스크/DHCP 상태/게이트웨이를 수집한다.
- Windows 방화벽 전체 프로필 상태와 EasyPXE UDP 67·69 및 HTTP 8080 허용 규칙의 실제 등록 내용을 로그에 남긴다. 방화벽 명령 결과도 별도로 기록하여 명령 성공과 규칙 적용 상태를 구분한다.
- 네트워크/방화벽 설정은 진단 목적으로 읽기만 하며, 기존 네트워크 정책이나 타사 서비스를 임의 변경/중지하지 않는다.
- 1.65 합격 기준: x64 CI 빌드 성공, 앱/어셈블리/정보창/로그/아티팩트 버전 일치, ZIP 구조 검증. 실제 DHCP 수신 및 클라이언트 PXE 부팅은 사용자 실기동 로그로 별도 판정한다.


## 1.66 network and firewall diagnostic build
- Build from the latest 1.65 source baseline, including the DHCP socket binding/broadcast, selected Ethernet adapter, Windows Firewall profile and EasyPXE inbound-rule diagnostics.
- Keep the existing read-only diagnostic behavior; do not automatically change unrelated network settings or stop third-party services.
- Align the window title, About version, diagnostic log version, assembly/file/informational versions, workflow label, package directory and Actions artifact name to 1.66.
- Target: Windows x64 portable package, one extraction, top-level EasyPXE.exe with BootFiles and Resources folders.
- CI build, artifact/package integrity, and real client DHCP/PXE boot are separate checks. Do not claim client boot success based only on CI.
- Build result: pending.


## 1.67 server-stage wording and Bodhi runtime log
- User selected the next build version as 1.67. Keep this version until the x64 CI build and baseline package validation succeed.
- Replace the old "압축풀기" main action with the three-stage user flow: "서버 준비" (analyze/extract/cache the selected image), "서버 연결" (start PXE services after image preparation), and "서버 해제" (stop services, remove temporary firewall rules, and restore any changed adapter address).
- After server shutdown, return to "서버 연결" when the prepared image is still valid; otherwise return to "서버 준비". Align button text, progress dialog, help text, and activity messages.
- Latest user log logs/EasyPXE_20261209_230313_543_feeeb5b6.txt was found in the repository. It identifies app version 1.66, Windows 10.0.18363.0, Bodhi 7.0.0-64, and shows WinNFSd NFS READ/GETATTR/ACCESS activity against the prepared image, including repeated reads of casper/initrd.gz and reads under .disk and casper. This proves the client reached the NFS service and requested image files; it does not prove the root filesystem mounted or the desktop completed boot. The captured log contains no DHCP/TFTP/HTTP activity entries, so do not infer those stages from this excerpt.
- Keep all visible, assembly, diagnostic-log, workflow, package and artifact version strings aligned at 1.67. Windows x64 only. CI success and physical Bodhi/R60 boot success are separate acceptance checks.
- Build result: pending.


## 1.68 사용자 실기동 실패 및 진단 개선
- 사용자 테스트 결과: 1.67에서도 서버 앱이 다운/응답 불가 상태가 되었고, 삼성 R60 클라이언트는 Bodhi의 이전과 같은 부팅 지점에서 멈춤. 사용자 보고를 실패로 기록하며, NFS/클라이언트 부팅 성공으로 처리하지 않음.
- 로그 `logs/EasyPXE_20261209_231928_011_d4efa493.txt`: App version 1.67, Windows 10.0.18363.0, Bodhi 7.0 ISO. NFS READ는 initrd와 metadata에 대해 기록되었으나 `casper/filesystem.squashfs`에는 GETATTR만 있고 READ는 없음. DHCP/TFTP/HTTP 단계 기록은 최근 100개 활동 항목에서 밀려나 확인 불가하므로, 해당 단계가 성공/실패했다고 추정하지 않음.
- 소스 검토 결과 WinNFSd stdout의 모든 NFS 요청을 UI 이벤트로 전달했고, UI는 항목 추가 때마다 목록 전체의 텍스트 폭을 재측정했다. 요청 로그가 몰릴 경우 UI 큐와 렌더링을 과도하게 점유할 수 있는 구조를 확인.
- 1.68 수정: 일반 NFS 요청은 UI에서 5초 단위 집계로 처리하고 squashfs READ/GETATTR 수를 분리 집계. WinNFSd 비정상 종료 PID/종료 코드 이벤트 추가. 폐기된 readiness 이벤트에 뒤늦은 stdout callback이 접근할 수 있는 경합 제거. 활동 목록 텍스트 폭 계산을 신규 행 1개로 제한.
- 정식 버전은 1.68 유지. CI 성공, 패키지 검증, 사용자 R60 실기동 결과를 각각 별도 기록.
- Build result: pending.


### 1.68 첫 빌드 실패 및 동일 버전 수정
- Actions run #298 (run ID 48432723593), commit f8f9d04daa122ccc48d43f8466e2bbc77f5d5792: 컴파일 단계에서 `TryAggregateNfsOperation` 메서드 누락(CS0103)으로 실패. 의존성 다운로드와 준비 단계는 통과했으나 앱 컴파일이 중단됨.
- 정식 버전은 1.68 유지. PxeHost.cs에 NFS 요청 집계 메서드를 추가하고 같은 1.68로 재빌드한다.
- 첫 시도 실패 artifact는 생성되지 않았으며 사용자에게 배포하지 않는다.

- 1.68 corrected rebuild: SUCCESS (Actions run #299, run ID 48432980284; commit 42bf47290a5474d090f3064c2795037e64de2ebc).
- Artifact: `EasyPXE-1.68-x64`, artifact ID `16347861342`, size 1,387,175 bytes, SHA-256 `c9910616aecf4cc8b74cf4a3f785bda4b4dedfdae7450bd22bb939a194c6942f`.
- ZIP validation: top-level `EasyPXE.exe`, `BootFiles/`, and `Resources/` confirmed; executable strings confirm window title and diagnostic version 1.68. Package contains BIOS/UEFI iPXE, wimboot, WinNFSd and GPL license. CI/package validation passed; client-side NFS/squashfs and R60 boot are not yet validated.


## Easy PXE 2.0 방향 전환 승인 및 아키텍처 기준 (2026-12-10)
- 사용자는 제품 방향을 Ventoy 유사 네트워크 부팅으로 전환하고 다음 정식 개발 버전을 2.0으로 확정했다. Easy PXE 자체가 Ventoy 역할을 하며, 별도 Ventoy 프로그램을 실행하지 않는다.
- 서버 앱은 지정 폴더와 하위 폴더에서 ISO/WIM을 자동 검색하고, PXE 클라이언트에는 Easy PXE 브랜딩의 이미지 선택 메뉴를 표시한다. 클라이언트 메뉴에서 선택한 원본 이미지로 네트워크 부팅을 진행한다.
- 기존의 단일 ISO 선택 → 서버 압축 해제 → 배포판별 커널/initrd 추출 → 단일 이미지 전송 프로파일 방식은 2.0 기본 흐름에서 벗어난다. 원본 ISO는 보존하고 공통 네트워크 부팅 경로를 우선한다.
- 공식 iPXE 문서는 sanboot http://...iso HTTP SAN 부팅 예제를 제공하며 HTTP SAN 서버는 Range 요청을 지원해야 한다. 이를 ISO 직접 부팅의 첫 프로토타입 후보로 삼되, 모든 ISO/BIOS/UEFI에서 동작한다고 가정하지 않는다.
- Windows WIM은 단독 부팅 ISO와 동일하지 않다. Windows PE 부팅 구성요소 및 wimboot 경로를 별도 설계하고, 필수 파일이 없는 WIM은 부팅 가능으로 오표시하지 않는다.
- 필요하면 NBD/iSCSI/NFS/SMB 기반 공통 가상 디스크를 검토하되, 실제 클라이언트 초기화/호환성 근거 없이 프로토콜을 무작정 추가하지 않는다.
- Ventoy/iVentoy의 독점 코드 또는 바이너리는 복사/재배포하지 않는다. 공개 기술 문서와 적법한 오픈소스 구성요소만 참고한다.
- 단계별 검증: 폴더 카탈로그/동적 iPXE 메뉴 → HTTP Range ISO 부팅 → Windows WIM/PE 경로 → 추가 호환성 계층 → 다중 클라이언트 회귀. CI/패키지 검증과 실제 PXE 부팅 성공은 별도 기록한다.
- 1.68은 마지막 1.x 기준 성공 빌드로 보존한다. 2.0 빌드 실패 시 버전 2.0을 유지하고, 성공 및 기본 패키지 검증 이후에만 다음 버전으로 증가시킨다.
- 상세 설계는 EASYPXE_2.0_ARCHITECTURE.md에 기록했다. 이번 커밋은 설계/지침 반영이며, 아직 2.0 실행파일 빌드나 클라이언트 부팅 성공을 의미하지 않는다.


## 2.0 버전 문자열 및 배포 파일명 일괄 정렬 (2026-12-10)
- 2.0 메이저 전환 후 workflow의 portable package 폴더명/artifact명이 이전 1.x 문자열로 남지 않도록 수정한다.
- `.github/workflows/build.yml`의 workflow 표시명 주석, 패키지 폴더 `EasyPXE-2.0-x64`, artifact `EasyPXE-2.0-x64`로 정렬.
- `EasyPXE.csproj`의 Version/FileVersion/InformationalVersion을 2.0으로 정렬.
- `Program.cs`의 창 제목, 정보창 버전, 진단 로그 앱 버전을 2.0으로 정렬.
- README 제목/버전 표기도 2.0으로 정렬.
- 변경 후 Actions run #307 (run ID 48530469717)이 push 이벤트로 queued 상태. 빌드 성공 및 ZIP 내부 파일명/실행파일 버전 검증은 아직 대기 중.


## Easy PXE 2.0 첫 멀티부팅 구현 단계 (2026-12-10)
- 기존 단일 ISO 선택/압축 해제/OS별 커널 추출 흐름을 기본 진입에서 제거하고, 사용자가 지정한 이미지 폴더 및 하위 폴더의 ISO/WIM을 자동 검색하는 카탈로그 UI로 전환했다.
- 카탈로그 항목은 상대 경로·파일 크기·수정 시각 기반 ID를 부여하며 원본 파일을 보존한다. 중복 파일명은 상대 경로로 구분한다.
- DHCP로 받은 iPXE 클라이언트는 TFTP의 boot.ipxe에서 HTTP 동적 메뉴(/boot.ipxe)로 chain-load한다. 메뉴는 서버 카탈로그를 기반으로 ISO/WIM 항목을 표시한다.
- ISO는 /iso/{id}로 원본 파일을 직접 제공하며 HTTP Range/HEAD를 지원하는 기존 파일 전송기를 재사용한다. iPXE HTTP SAN sanboot를 1차 직접 부팅 경로로 사용한다. 모든 ISO에서 호환된다고 간주하지 않는다.
- WIM은 카탈로그 메뉴에 표시하되, 현재 단계에서는 BCD/boot.sdi/wimboot 구성 검증 및 실제 Windows PE 부팅 경로가 완성되지 않았으므로 선택 시 필요한 구성요소 안내를 표시한다. 부팅 가능으로 오표시하지 않는다.
- 서버 앱은 이미지 폴더 선택 → 카탈로그 검색 → 서버 연결 순서로 변경했다. ISO 전체 압축 해제는 수행하지 않는다.
- Windows x64 빌드 run #315 (ID 48532916440, commit d0696828) 성공. 컴파일, portable package 조립, artifact 업로드가 모두 통과했다. Artifact ID 16398652583, SHA-256 61212a09c838bee2d03cd8985f1c8634dfa42fb4599fbbe0c6b2f48912266894. ZIP 내부에 최상위 EasyPXE.exe, BootFiles/, Resources/ 구조가 있음을 다운로드 후 직접 확인했다.
- 현재 CI 성공은 실제 R60 BIOS/UEFI PXE 부팅 및 각 ISO의 SAN 호환성 검증을 의미하지 않는다. 최신 run 성공 후에도 실제 클라이언트에서 DHCP→TFTP→HTTP 메뉴 표시→ISO Range/SAN 요청을 단계별로 확인해야 한다.
- 정식 버전은 2.0 유지. 실패 시 2.0으로 수정/재빌드한다. 성공 빌드 및 기본 패키지 검증 후에만 버전 증가.

## Easy PXE 2.0 UI 전환 시도 — Ventoy형 라이브러리 중심 화면
- 사용자는 기존 다이렉트/공유기 탭 및 단일 이미지 준비 화면이 그대로 남아 있는 것을 지적했다. 2.0의 목적은 화면 문구 변경이 아니라 ISO 원본을 카탈로그화하고 PXE 클라이언트가 선택해 부팅하는 네트워크 멀티부팅이다.
- `src/EasyPXE/Program.cs`: 기존 다이렉트/공유기 탭을 기본 화면에서 제거하고, 이미지 폴더 선택, 부팅 이미지 라이브러리 목록, PXE 서버 상태, 실시간 네트워크 로그를 한 화면에 배치했다. 검색 결과는 화면의 라이브러리 목록에 실제로 표시한다.
- `src/EasyPXE/ImageCatalog.cs`: iPXE 메뉴에서 선택된 원본 ISO를 카탈로그 ID 기반 HTTP 경로로 SAN 부팅하는 안내를 명확히 했다. 실제 SAN 부팅은 아직 실기기 검증 전이다.
- Source commits: 440b228a300459e317e346820009527c8bb31cdd, 0fb6f6ad83c582feff52e21477af15480fde5f98.
- Version remains 2.0. CI compile/package result and artifact verification pending. No physical PXE client boot success is claimed.

- Follow-up build result: SUCCESS (Actions run #320, run ID 48535638101; commit 0fb6f6ad83c582feff52e21477af15480fde5f98). Artifact: EasyPXE-2.0-x64 (artifact ID 16399964174; ZIP size 1,390,904 bytes; SHA-256 1a24abf7ef46fa44d735eb5d79b7d8f0d0e8582d575a65a3ea86e22f6d298ca2).
- Downloaded artifact and verified ZIP integrity and presence of EasyPXE.exe, BIOS undionly.kpxe, UEFI ipxe.efi, wimboot, WinNFSd and team resource. Package contents are at ZIP root with BootFiles/ and Resources/ folders.
- CI compile and package checks passed. No PXE client screen or ISO SAN boot was tested on physical hardware. Do not report Ventoy-equivalent functionality complete.

## Easy PXE 2.0 새 인터페이스 전면 재설계
- 사용자 요청: 지금까지의 인터페이스를 잊고 새롭게 자유롭게 화면 구성하되, Easy PXE 이름과 js_choipd_icon.png 아이콘, "Ryoo Jaesang & 최피디" 표기는 유지.
- Program.cs의 MainForm 기본 화면을 기존 탭/기존 배치 기반이 아닌 새 레이아웃으로 재구성: 상단 브랜드 헤더, 좌측 이미지 라이브러리 경로 및 ISO/WIM 목록, 우측 네트워크 서버 상태와 사용 순서, 하단 실시간 진단 로그/로그 전송.
- 기존 카탈로그 검색, 서버 연결/해제, 로그 업로드 및 정보창 동작을 유지하고 컨트롤 재배치.
- Version remains 2.0. Build and package validation pending. This UI change does not claim universal ISO compatibility or physical PXE boot success.

- 새 인터페이스 빌드 결과: SUCCESS, GitHub Actions #323 (run ID 48536565165), commit ab3b3589eed23093a3e2432105b8576e054743c5.
- Artifact EasyPXE-2.0-x64 (ID 16400794504, ZIP 1,392,030 bytes, SHA-256 c30b00e1c0cd970152760ef3083e5a5bc1f2f5434a3c49334e6fdd4a13794880). Downloaded ZIP integrity test passed; contains EasyPXE.exe, BootFiles/undionly.kpxe, ipxe.efi, wimboot, WinNFSd.exe and Resources/js_choiPD_icon.png.
- This confirms compilation and package integrity only. The new UI has not yet been visually checked on the user's Windows PC, and physical PXE client boot / broad ISO compatibility remain unverified.

## Easy PXE 2.0 GRUB menu language
- Replaced Korean text in the client-side iPXE/GRUB-style menu and status/error prompts with English so the bottom-of-screen messages do not render as garbled characters on firmware environments without a configured Korean Unicode font.
- This is a language compatibility workaround, not a GRUB2 font installation. GRUB2 can display Korean when a suitable Unicode font is loaded and terminal/font support is available; this project currently uses iPXE menu scripts, so the visible menu is not a GRUB2 menu.
- Version remains 2.0. Build and client-screen verification pending.



## Easy PXE 2.0 TFTP legacy BIOS size-probe handling
- Latest Samsung R60 BIOS log logs/EasyPXE_20261210_115623_987_9c784147.txt shows DHCP DISCOVER/REQUEST and boot filename selection are functioning. The client issues separate TFTP RRQs for undionly.kpxe: one RRQ with only tsize=0, followed by a separate RRQ with blksize=1456. The blksize transfer completed all 79,446 bytes, while the standalone tsize probe waited for ACK(0) and logged a timeout. This is a metadata-probe compatibility case, not evidence that the actual file payload transfer failed.
- 2.0 source fix: when an RRQ contains only tsize=0, return the OACK containing the file size and close that metadata-only request without waiting for ACK(0) or starting a DATA stream. Actual RRQs (including blksize negotiation) continue through the normal reliable DATA/ACK transfer path.
- Source commit: 01d51b38ca32ae7795958ddd3653da576cc8c35a. Version remains 2.0. CI build and ZIP validation pending; Samsung R60 client retest is required to verify the repeated timeout is gone and the iPXE chain-load reaches the client menu.
- Build result: pending.

- TFTP compatibility fix build result: SUCCESS (Actions run #331, run ID 48545012134; source commit 01d51b38ca32ae7795958ddd3653da576cc8c35a). Artifact EasyPXE-2.0-x64, artifact ID 16405656495, ZIP size 1,392,384 bytes, SHA-256 32ca2099795aaf294e1f7eaf93ad12a28d1ff1e64f3078743fc311ff792a42b7. Downloaded ZIP validation passed; package contains top-level EasyPXE.exe, BootFiles/ (BIOS undionly.kpxe, UEFI ipxe.efi, wimboot, WinNFSd and license) and Resources/js_choiPD_icon.png. CI build and package integrity passed. Physical Samsung R60 retest is still required; no client-menu or ISO boot success is claimed yet.


## Easy PXE 2.0 TFTP follow-up diagnostics
- Samsung R60 retest logs uploaded at 2026-12-10 12:24:52Z and 12:25:47Z still show `TFTP 옵션 확인(ACK 0) 시간 초과` after the #331 build. They also show successful 79,446-byte `undionly.kpxe` DATA transfer and successful `boot.ipxe` transfer, so multiple RRQ sessions may be overlapping and the status does not identify which session timed out.
- Added targeted diagnostics for each TFTP RRQ client endpoint, server transfer ID (TID), requested options, OACK destination/retry, and every received option-response packet (source endpoint, length, hex bytes). This is diagnostic instrumentation only; do not claim the protocol issue is fixed until a subsequent R60 log confirms the actual OACK/ACK exchange and iPXE chain-load.
- Source commit: 216f5f3a736d4f22b269dfc285f441a1dfaca1a2. Build result pending.


## Easy PXE 2.0 Samsung R60 OS-not-found report (2026-12-10 12:41 UTC)
- User reports that the latest Samsung R60 attempt does not boot and displays an OS-not-found message.
- Uploaded diagnostic log: `logs/EasyPXE_20261210_124127_446_b2f5ce08.txt`, app version 2.0, Windows 10.0.18363.0, client MAC 00:13:77:5B:7A:52, Legacy BIOS x86, leased address 192.168.77.100.
- DHCP successfully supplies `undionly.kpxe`, and the 79,446-byte iPXE payload transfer completes. iPXE then requests the 48-byte TFTP bootstrap script; that script is the expected HTTP chain-load to `/boot.ipxe`.
- The server records delivery of the dynamic HTTP menu containing 11 ISO entries and 0 WIM entries. This confirms the server generated and sent the catalog menu, but does not prove that the R60 displayed it or that an ISO was selected.
- No `클라이언트 ISO 접근` event for `/iso/{id}` appears in this captured activity list. Therefore the log does not show the client reaching the ISO SAN/Range transfer stage. Do not claim that an ISO was fetched or booted.
- Source review: `ImageCatalog.BuildIpxeMenu` emits `sanboot --no-describe ${base}/iso/${selected}`; `PxeHost.HandleHttp` serves the selected original ISO at that route with the HTTP file/range handler. The next investigation must distinguish whether the client menu was displayed/selected and whether iPXE executed the SAN boot request. Do not blindly change ISO boot arguments before that boundary is identified.
- Result: PXE bootstrap and dynamic menu HTTP delivery observed; client menu display, ISO selection, ISO HTTP Range access, SAN attachment, and OS boot all remain unverified. Version remains 2.0; no successful boot is claimed.


## Easy PXE 2.01 iPXE 메뉴 자동 종료 방지 (2026-12-10)
- 2.0 R60 로그에서 DHCP 및 iPXE 로더 전송, 48-byte TFTP chain-load 스크립트 전송, HTTP 동적 카탈로그 메뉴 응답까지 확인됐다. ISO 경로 요청은 기록되지 않았다.
- 소스 검토에서 `ImageCatalog.BuildIpxeMenu`가 메뉴 제한 시간을 8초로 설정하고 기본 선택을 `exit`로 지정한 것을 확인했다. 사용자가 제한 시간 안에 항목을 선택하지 않으면 iPXE가 종료되어 BIOS로 돌아갈 수 있으며, BIOS는 이때 OS not found를 표시할 수 있다. 이는 관찰된 로그와 일치하는 원인 후보이나, ISO 선택 후 SAN 부팅 실패 가능성까지 배제하는 것은 아니다.
- 2.01 수정: 메뉴 제한 시간 및 기본 Exit 동작을 제거하고 `choose selected`로 명시적 선택을 기다린다. 사용자는 기존 Exit 항목을 선택해 직접 나갈 수 있다. ISO SAN 경로와 원본 ISO 제공 방식은 변경하지 않는다.
- 모든 앱 표시/진단/어셈블리/정보창/워크플로/패키지/아티팩트 버전을 2.01로 정렬한다. Windows x64 portable package.
- 검증 기준: CI 성공과 ZIP 구조/실행파일 버전 확인 후에만 배포. 실제 R60에서 ISO 선택 후 `/iso/{id}` HTTP Range 요청 및 OS 부팅 성공은 별도 실기기 검증으로 남긴다.
- Build result: pending.


## Easy PXE 2.02 iPXE chain-load and selection diagnostics (2026-12-10)
- Latest R60 test log contains Win98, Windows PE and Bodhi ISO catalog entries. DHCP and the 79,446-byte BIOS iPXE payload transfer complete; the 48-byte TFTP bootstrap is delivered; the HTTP /boot.ipxe menu response is generated and written. No selected-ISO /iso/{id} request appears, so ISO transfer and OS boot have not started in the captured session.
- 2.02 updates the 48-byte TFTP chain-load script to use an explicit replace-chain to the HTTP menu, with an on-screen retry/error path if the menu script cannot load.
- The dynamic iPXE menu now displays explicit selection and ISO-request status messages, and reports the iPXE error code plus imgstat output if SAN attachment fails. This makes it possible to distinguish menu loading, user selection, SAN request, and SAN failure on the next R60 test.
- HTTP menu delivery diagnostics now record method, client, User-Agent, response status, and exact response byte count.
- Corrected the diagnostic log's hard-coded app version (previously always 2.0) to 2.02 and aligned application, assembly, About, workflow and artifact version labels.
- CI/package validation pending. This is a diagnostic/chain-load improvement; it does not claim that an ISO has booted successfully. Retest on Samsung R60 remains required.


## Easy PXE 2.03 — 2026-12-10 latest Samsung R60 log analysis and compact UI
- Latest user log: `logs/EasyPXE_20261210_213733_952_ad7cdacf.txt`, app version 2.02, Windows 10.0.18363.0, Samsung R60 Legacy BIOS x86, client MAC 00:13:77:5B:7A:52, leased address 192.168.77.100, selected image folder label "windows backup".
- Confirmed DHCP DISCOVER/OFFER/REQUEST/ACK, complete 79,446-byte `undionly.kpxe` transfer, complete 268-byte `boot.ipxe` transfer, HTTP GET /boot.ipxe, and HTTP 200 delivery of the 1,450-byte dynamic menu listing 11 ISO files and 0 WIM files.
- The log contains no `클라이언트 ISO 접근` event and no ISO Range transfer. The client never reached the selected ISO's SAN/HTTP transfer path in this capture. The server-side log alone cannot prove whether the menu was visibly rendered or a selection was made.
- Source root cause found: `ImageCatalog.BuildIpxeMenu` began the dynamically chain-loaded menu script with another `dhcp` command. iPXE already had a DHCP lease and had loaded the bootstrap script; this second DHCP call caused the server to hand out `boot.ipxe` again, restarting the chain-load/menu flow instead of leaving the client at the menu. This matches the repeated DHCP → TFTP boot.ipxe → HTTP menu sequence in the latest log.
- 2.03 fix: remove the redundant DHCP command from the dynamic menu script; keep the existing lease and proceed directly to the interactive menu. If `choose` fails, show the iPXE error and return to the menu instead of silently returning to firmware/BIOS. Keep ISO SAN/Range implementation unchanged until a post-fix log confirms the client reaches `/iso/{id}`.
- 2.03 UI adjustment: reduce default form size from 1180×820 to 900×650 and minimum from 980×700 to 760×560; reduce outer padding and header/log rows so the full app fits smaller laptop displays more readily.
- Align app title, About dialog, diagnostic version, assembly, workflow, portable folder and artifact names to 2.03. Windows x64 only.
- Build trigger: push commit; verify Actions result, artifact ZIP integrity, top-level EasyPXE.exe, BootFiles/ and Resources/, and executable version strings. Physical Samsung R60 retest is still required; no OS boot success is claimed until the log shows menu selection, `/iso/{id}` HTTP access/Range transfer and subsequent boot progress.
- Build result: pending.


## Easy PXE 2.04 최근 로그 전송 파일명 표시
- 사용자 요청: 실시간 진단 로그 패널의 `로그 전송` 버튼 왼쪽에 최근 로그 전송 내용을 표시한다. 한 번도 성공적으로 전송하지 않았으면 `최근 로그: 미전송`, 성공한 경우 최근 성공 파일명을 표시한다.
- 구현: GitHub 업로드가 성공한 응답을 받은 뒤에만 표시와 로컬 기록을 갱신한다. 실패 또는 취소 시 이전 성공 기록을 유지한다. 기록 파일은 `%LOCALAPPDATA%\\EasyPXE\\last-log-upload.txt`이며 앱 재실행 후 복원한다.
- UI는 전송 버튼 바로 왼쪽에 상태 라벨을 두고 파일명이 길면 말줄임 표시한다.
- 버전: 2.04. 앱/어셈블리/정보창/진단 로그/PxeHost 기본 분석 버전/workflow/artifact 명을 2.04로 정렬한다.
- CI 빌드 및 패키지 검증 결과: 대기 중. 실제 PXE 부팅 검증은 이 UI 변경과 별개이며 최신 Samsung R60 로그의 후속 부팅 확인이 필요하다.


## Easy PXE 2.05 — TFTP source-IP binding and DHCP MAC allowlist
- User requested that the latest Samsung R60 diagnostic-log findings be implemented in a testable build, and explicitly reiterated that the MAC-address input field must be present.
- TFTP diagnosis: the uploaded 2.02 log for client 00:13:77:5B:7A:52 showed DHCP working, RRQ for `undionly.kpxe`, an OACK for `blksize=1456` sent from a transfer socket whose local endpoint was logged as `0.0.0.0:<ephemeral>`, followed by a remote connection reset before any DATA block or ACK(0). Source review confirmed `new UdpClient(0)` bound the transfer socket to wildcard rather than the selected server IPv4 address. This is a strong code-based cause candidate, not yet physical proof.
- 2.05 binds each TFTP transfer socket to `new IPEndPoint(serverIp, 0)`, ensuring OACK and DATA originate from the configured server IPv4 address. ACK validation now checks both client IP and client transfer port against the RRQ peer endpoint.
- Added an editable multi-line MAC allowlist field directly below the image-library path. It accepts multiple addresses separated by commas, semicolons, spaces or line breaks, normalizes colon/hyphen/dotted/plain-hex forms, validates 12 hexadecimal digits, and persists to `%LOCALAPPDATA%\\EasyPXE\\allowed-macs.txt`.
- DHCP filters requests by client hardware address when the allowlist is nonempty; an empty list preserves the existing all-client behavior. Excluded client MACs are written to the activity log.
- Retained 2.04's persistent recent-log-upload filename/status label. All app, About, diagnostic, assembly, workflow, portable-folder and artifact version strings are aligned to 2.05.
- Build attempt consumes version 2.05 under the current rule regardless of CI outcome. CI/package validation and physical Samsung R60 retest are reported separately.


## Easy PXE 2.05 build failure and 2.06 correction
- Actions run #358 (run ID 48665187718), commit e7a4d474febd6128ac14ec87a4f52f2ffbdd8f35, attempted Easy PXE 2.05 and failed during C# compilation.
- Exact compiler errors: Program.cs line 231, columns 60/66/72, CS1012 "Too many characters in character literal". Cause: the MAC separator split expression contained double-escaped tab/CR/LF character literals.
- 2.06 corrects the literals to single-character escapes and uses Environment.NewLine in the invalid-MAC message. Retain all 2.05 functional changes; do not roll back the TFTP binding or DHCP allowlist.
- Per user rule, failed build 2.05 consumes its version; the next build attempt is 2.06.


## Easy PXE 2.07 — MAC 주소 입력칸 가독성 및 여섯 칸 분리
- 사용자 요청: MAC 주소 입력 글씨를 현재보다 두 단계 키우고, 긴 입력창 대신 `00:13:77:5B:7A:52` 형식처럼 두 자리씩 여섯 칸으로 나눈다.
- 구현: 각 MAC 주소를 여섯 개의 2자리 16진수 입력칸으로 표시하고 글자 크기를 12.5pt로 확대한다. `+`/`−` 버튼으로 주소 행을 추가/삭제해 다중 MAC 허용 기능을 유지한다.
- 기존 `allowed-macs.txt`의 줄 단위 주소 저장 형식과 기존 주소 복원을 유지한다. 모든 칸이 비어 있으면 전체 허용, 불완전하거나 잘못된 주소는 서버 시작 시 유효성 검사로 거부한다.
- 2.07 빌드 시도는 사용자 규칙에 따라 성공 여부와 무관하게 버전 2.07을 사용한다. 앱/어셈블리/정보창/workflow/artifact 버전을 모두 2.07로 정렬한다. x64 전용.
- Build result: pending.


## Easy PXE 2.08 — 저장 MAC 주소 복원 시 입력 포커스 안정화
- 2.07 코드 검토 중, 기존 저장 MAC 주소를 입력칸에 채울 때 여섯 칸이 모두 만들어지기 전에 자동 포커스 이동 이벤트가 실행될 수 있는 순서 문제를 확인했다.
- 다음 칸 TextBox가 생성된 경우에만 자동 이동하도록 수정했다. 기존에 저장된 MAC 주소가 있는 사용자 환경에서도 시작 시 안전하게 복원되도록 한다.
- 2.07 빌드는 CI 컴파일/패키징 성공(run #362)했으나, 위 초기화 순서 보완을 포함한 후속 2.08 빌드를 진행한다. 실제 UI 동작은 사용자 실행 확인이 필요하다.
- Build result: pending.


## Easy PXE 2.09 — MAC 입력 표시 개선 및 연결 방식 공통화 기반
- 사용자 피드백: 일부 MAC 입력칸 글씨가 보이지 않고 한자처럼 표시됨. 입력칸 안에 콜론이 필요하지 않음. 여러 MAC 입력을 직접 연결과 공유기 연결에 공통 적용할 수 있다는 UX 방향.
- 수정: MAC 입력은 콜론 라벨 없이 여섯 칸을 간격으로 구분하며 각 칸은 48px 너비, Arial 14pt 굵은 글꼴, IME 비활성화, 2자리 16진수 입력으로 제한한다. 저장 주소 복원 중 자동 포커스 이동은 차단한다.
- 현재 공유기 모드는 `SelectMode`에서 "공유기 연결 기능은 다음 단계에서 제공됩니다"라고 표시하고 `StartServerAsync`에서 실행을 중단하는 placeholder다. 따라서 2.09는 공통 MAC 입력 UI 기반만 정비하며, 실제 공유기 DHCP/PXE 동작을 구현했다고 주장하지 않는다. 직접 연결과 공유기 연결의 네트워크 설정·DHCP 충돌 처리·어댑터 선택은 별도 구현 및 실기동 검증이 필요하다.
- 앱 제목/상태/About/진단/어셈블리/workflow/package/artifact 버전을 2.09로 정렬하고 Windows x64만 빌드한다.
- Build result: pending.


## Easy PXE 2.10 — iVentoy 공개 iPXE 소스 기반 부트 파일 전환 (2026-12-11)
- 사용자 결정: iVentoy와 Easy PXE의 기능이 겹치고 공개된 소스가 있으면 iVentoy 공개 코드를 우선 재사용한다. 공개되지 않은 부분만 Easy PXE에서 구현하고, Easy PXE는 인터페이스와 클라이언트별 관리 기능을 담당한다.
- 공식 `ventoy/PXE` 저장소 README는 iVentoy가 부분 공개이며 이 저장소에는 공개된 부분만 포함된다고 명시한다. 서버 핵심/비공개 초기화 도구는 재사용 범위에 포함된다고 가정하지 않는다.
- 2.10에서는 공식 저장소 커밋 `37a7e99816147dd02eb97c49f16997f82d9cc8ee`의 `iPXE/ipxe-bd13697` 소스를 CI에서 직접 빌드해 BIOS `undionly.kpxe`와 x86_64 UEFI `ipxe.efi`를 만든다. 기존 iPXE v2.0.0 사전 빌드 다운로드를 제거한다. GPL/UBDL 라이선스 고지 파일을 BootFiles에 동봉한다.
- 앱/어셈블리/정보창/진단 로그/workflow/portable 폴더/artifact 버전을 2.10으로 정렬한다. 진단 로그의 앱 버전도 2.10으로 바로잡는다.
- 진단 로그 파일명 timestamp와 캡처 시각을 KST로 기록한다.
- 실제 삼성 R60 BIOS 부팅과 ISO 선택 이후 OS 부팅은 CI 빌드만으로 성공 판정하지 않는다. 사용자 실기동 로그로 별도 확인한다.
- Build result: pending.


## Easy PXE 2.10 빌드 실패 및 2.11 재시도
- Actions run #366 (run ID 48719161094), commit `ca015d93789d484ced804c05b08cd84fc832689a`: iVentoy 공개 소스 checkout은 성공했으나 iPXE 컴파일 단계에서 실패. Windows 앱 빌드 단계는 실행되지 않음.
- 로그에서 `CPU_TYPE`가 비어 GRUB 헤더의 `#if (CPU_TYPE == ...)`가 실패했고, `config/local/*.h` 생성 대상 디렉터리가 없어 추가 실패했다. 원인은 iVentoy 저장소의 `src/build.sh`가 사용하는 사용자 정의 빌드 변수(`BIOS_MODE`, `TOY_ARCH`, `CPU_TYPE`)와 초기 디렉터리 준비를 누락한 것.
- 2.11 수정: `config/local`을 미리 생성하고, iVentoy의 build.sh에 적힌 BIOS/UEFI 명령과 동일한 변수 및 정확한 출력 경로를 사용해 각각 빌드한다. 버전 2.10은 실패 시도로 소비하며 다음 시도는 2.11.
- KST 로그 파일명/캡처 시각 및 2.10의 다른 변경 사항은 유지한다.
- Build result: pending.


## Easy PXE 2.11 빌드 실패 및 2.12 재시도
- Actions run #367 (run ID 48719471551), commit `79b8c37ef0e67cc929b2aadd03925cd9a203e3bb`: iVentoy 소스 checkout 및 BIOS/UEFI 아키텍처 변수 적용 후 컴파일이 진행됐으나 최신 GCC 경고가 `-Werror`로 승격되어 `core/sanboot.c`의 ISO9660 문자열 초기화에서 실패했다. `CPU_TYPE` 및 `config/local` 문제는 해결되어 BIOS 개체 파일 컴파일 단계까지 진행됐다.
- iVentoy iPXE Makefile에 `NO_WERROR=1` 옵션이 공식 정의되어 있음을 확인. 2.12에서는 BIOS와 UEFI make 명령에 `NO_WERROR=1`을 추가해 최신 GCC 경고를 치명 오류로 취급하지 않도록 한다.
- 버전 2.11은 실패 시도로 소비했으며 다음 시도는 2.12. 기존 KST 로그 수정은 유지한다.
- Build result: pending.


## Easy PXE 2.12 실패 및 2.13 컴파일러 호환 재시도
- Actions run #368 (run ID 48719666342), commit `b605632e46f383d22d50f13785e74b21ad60c57d`: iVentoy iPXE 소스의 BIOS 컴파일은 상당 부분 진행됐으나, GCC 최신 버전에서 `drivers/net/3c509-eisa.c`의 함수 포인터 타입 불일치를 오류로 처리해 실패했다. `NO_WERROR=1`은 ISO9660 문자열 초기화 경고를 통과시켰지만 GCC의 기본 오류 정책 변경까지 해결하지 못했다.
- 2.13에서는 `build-ipxe` 러너를 Ubuntu 22.04로 고정해 GCC 11 계열의 호환 환경에서 빌드한다. 공개 iVentoy 소스와 BIOS/UEFI 설정은 그대로 유지한다.
- 2.12는 실패 시도로 소비, 다음 버전 2.13.
- Build result: pending.


## Easy PXE 2.13 실기동 로그 분석 및 2.14 수정
- 2026-12-11 KST 사용자 업로드 로그 2건을 확인했다. 14:35:29 캡처에서는 클라이언트 MAC 00:13:77:5B:7A:52가 Legacy BIOS x86으로 감지되고 DHCP OFFER/ACK가 반환됐으며, undionly.kpxe 134,036 bytes가 전송 완료됐다. 같은 캡처의 다른 MAC 64:E5:99:2C:D0:89는 허용 목록에 없어 정상적으로 제외됐다.
- 14:37:21 캡처에서도 동일 클라이언트에 대해 DHCP와 undionly.kpxe 전체 TFTP 전송이 반복 성공했으나, boot.ipxe TFTP 요청/전송 및 HTTP /boot.ipxe 요청은 한 건도 없었다. 이는 이전 단계인 DHCP/TFTP 부트 파일 전달 이후 iPXE 부팅 스크립트 진입이 되지 않은 상태다. 서버가 중단된 14:35:29 로그와 서버가 계속 실행 중인 14:37:21 로그를 구분한다.
- 소스 검토 결과, iVentoy 공개 iPXE 소스로 만든 기본 BIOS/UEFI 바이너리에는 bootstrap 스크립트를 내장하지 않았고, 앱의 DHCP 서버는 iPXE vendor/user class 식별 여부에 따라 boot.ipxe를 후속 부트 파일로 지정하는 구조였다. 현재 로그에서는 iPXE 식별/후속 스크립트 요청이 관찰되지 않았다.
- 2.14 수정: BIOS undionly.kpxe와 UEFI ipxe.efi 모두에 bootstrap 스크립트를 EMBED로 내장한다. 스크립트는 DHCP를 수행하고 DHCP next-server 주소의 TFTP boot.ipxe를 직접 chain-load한다. 이후 기존 HTTP 동적 메뉴 경로를 유지한다.
- 다음 실기동 로그의 필수 확인점은 boot.ipxe RRQ 및 전송 완료, HTTP /boot.ipxe 요청, 메뉴 선택 후 /iso/{id} HTTP Range 접근이다. 이 단계가 확인되기 전에는 ISO/OS 부팅 성공으로 판단하지 않는다.
- 2.13은 성공 빌드였지만 실기동 부팅은 미완료로 기록한다. 다음 빌드 시도는 2.14이며, 사용자 규칙에 따라 모든 시도에서 버전을 +0.01 증가시킨다.


## Easy PXE 2.15 — 기존 PXE 엔진 폐기, 공식 iVentoy 런처 전환
- 사용자 지시: “그냥 iVentoy 그대로 쓰고 화면만 바꿀 수 없니?”에 이어 “그렇게 해서 빌드하자. 원래 우리의 인터페이스화면은 무시해도 되.”라고 승인했다. 이에 따라 Easy PXE 자체의 DHCP/TFTP/iPXE/ISO/NFS/WIM 부팅 경로와 기존 화면을 더 이상 기본 실행 경로로 사용하지 않는다.
- 공식 iVentoy 문서 확인: Windows에서 원본 exe를 실행하면 iVentoy가 시작되고 Web UI는 http://127.0.0.1:26000에서 열린다. Web UI에서 서버 IP와 DHCP 주소 풀을 선택하고 PXE 서비스를 시작한다. 공식 문서는 설치 경로 및 ISO 경로/파일명에 공백이나 Unicode 문자가 없어야 한다고 경고한다.
- 최신 공식 release v1.0.52의 Windows x64 Free archive는 iventoy-1.0.52-win64-free.zip (24,941,214 bytes), SHA-256 5e13c7097b01035346ec440de7da113238fa9ece392cc41c298df6c9f95d75c4로 확인했다.
- iVentoy 서버는 proprietary/closed-source다. Easy PXE artifact에 원본 바이너리를 포함해 재배포하지 않고, 런처가 최초 실행 시 공식 GitHub release에서 직접 다운로드하고 SHA-256을 확인한 후 C:\EasyPXE\iVentoy-1.0.52에 압축 해제하고 원본 exe를 실행하도록 전환한다. 원본 iVentoy UI와 PXE 기능은 변경하지 않는다.
- 이전 Easy PXE 이미지 폴더 설정이 남아 있으면 ASCII-only/no-space 경로와 파일명 조건을 통과한 경우에만 iVentoy iso 폴더 junction 연결을 시도한다. 조건을 통과하지 않으면 원본 iVentoy iso 폴더를 사용자가 열어 파일을 배치할 수 있도록 한다.
- 공식 Free Edition은 비상업적 사용만 허용하고 최대 클라이언트 20대다. 상업적 사용은 Pro가 필요하다. 이 제한을 런처 화면과 README에 표시한다.
- 기존 iPXE build job, WinNFSd/wimboot 다운로드 및 Easy PXE 자체 PXE 패키징을 제거한다. 2.15 artifact는 EasyPXE.exe 런처와 README만 포함한다.
- Build attempt version: 2.15. CI 성공은 런처 빌드/패키징만 의미하며, 공식 iVentoy 실행 및 Samsung R60 실기동 PXE 부팅은 별도 확인한다.
- Build result: pending.


## Easy PXE 2.16 — restore Easy PXE interface and use official iVentoy engine
- User clarified that iPXE/iVentoy functions should be used behind the Easy PXE interface, not replace the interface with iVentoy's page.
- Restored the original 2.14 WinForms UI, including ISO/WIM folder scan/list, MAC entry rows, status panel, log upload, saved settings and branding.
- Replaced custom PXE start with runtime download of official iVentoy Free 1.0.52, SHA-256 verification, extraction, and launch of the original engine. The selected image folder is connected to iVentoy's iso folder using a junction; source ISO files remain unchanged.
- The local iVentoy management page is opened for network-interface and DHCP-pool selection. The undocumented API is not automated in this build.
- MAC values are retained but not applied as per-client filters. WIM-only boot is not supported.
- Build attempt 2.16; CI result pending. Real PXE and Samsung R60 Legacy BIOS boot remain unverified.


## Easy PXE 2.17 — MAC address display and persistence
- User reported existing saved MAC values display with ':' and requested plain letters/numbers only, without re-entering.
- Parser now normalizes existing colon/hyphen/dot-separated addresses to 12 uppercase hexadecimal characters.
- Saved settings now use compact 12-character format; old saved values remain compatible.
- Build attempt 2.17, x64 only.


## Easy PXE 2.18 — version alignment and MAC input regression check
- Corrected the stale WinForms title, status banner, About version and diagnostic log version that still reported 2.16 despite the 2.17 package metadata.
- Align the application assembly, file and informational versions to 2.18. Keep the 2.17 MAC normalization and saved-address compatibility behavior unchanged.
- Build attempt 2.18, Windows x64 only. CI/package success does not establish iVentoy startup or physical PXE boot success.
- Build result: pending.


## 2.19 MAC 영역 버튼 배치
- 초기 화면의 이미지 검색/서버 연결 상태 버튼을 이미지 폴더 선택 줄에서 MAC 주소 입력 줄 오른쪽으로 이동한다. 버튼 하나가 이미지 검색 후 서버 연결로 전환되는 기존 상태 흐름은 유지한다.
- MAC 주소 추가(+) 버튼은 각 MAC 입력 행의 맨 오른쪽에서 맨 왼쪽으로 이동하고, MAC 입력칸은 그 오른쪽에 배치한다. 기존 MAC 저장·복원과 6자리 16진수 입력 동작은 유지한다.
- 창 너비 변경 시 폴더 경로/폴더 선택과 MAC 입력/주 동작 버튼의 위치 및 폭을 다시 계산한다.
- 앱 표시/어셈블리/파일/정보창/workflow/artifact 버전을 2.19로 정렬한다. Windows x64 빌드 및 실제 PXE 부팅 검증은 별도 기록한다.
- Build attempt 2.19: pending.


## Easy PXE 2.20 — iVentoy 설정 대기 상태와 네트워크 진단
- 2.18 사용자 로그 `logs/EasyPXE_20261212_064027_936_a11316c5.txt`에서 iVentoy 관리 서비스 `127.0.0.1:26000` 응답만 확인됐고, 앱 상태에는 서버 IP 및 DHCP 풀 설정이 필요하다고 기록됨. PXE/DHCP 서비스 시작 또는 클라이언트 부팅은 확인되지 않음.
- 2.20에서는 관리 서비스 응답을 PXE 서버 실행 성공으로 표시하지 않는다. 상태를 `관리 설정 대기 · PXE 미시작`으로 표시하고, 관리 화면에서 서버 IP와 DHCP 풀 설정 후 PXE 시작을 눌러야 한다는 안내를 표시한다.
- iVentoy 시작 후 활성 네트워크 어댑터의 IPv4 주소, 서브넷 마스크, 게이트웨이 및 MAC 주소를 진단 로그에 기록해 올바른 서버 인터페이스 선택을 돕는다. APIPA 주소는 후보에서 제외한다.
- 앱의 MAC 입력값은 저장되지만 iVentoy MAC Filter에 자동 전달되지 않는다. 이 제한을 로그와 README에 명시하고, iVentoy MAC Filter에서 허용 목록을 별도로 적용하도록 안내한다. 비공개/미문서 API를 추측해 호출하지 않는다.
- 앱 표시/어셈블리/파일/정보창/진단 로그/workflow/artifact 버전을 2.20으로 정렬한다. Windows x64 빌드.
- CI 성공은 iVentoy 설정 완료나 실제 PXE 클라이언트 부팅 성공을 의미하지 않는다.
- Build attempt 2.20: pending.


## Easy PXE 2.21 — MAC 입력 행 버튼 위치 재수정
- 사용자 재확인 요구사항: MAC 주소 입력 행에서 `+` 추가 버튼은 MAC 입력칸의 맨 왼쪽에 두고, 주 동작 버튼은 MAC 입력칸의 바로 오른쪽에 둔다. 주 동작 버튼은 기존 단일 상태 버튼으로, 이미지 검색 전에는 `이미지 검색`, 검색 완료 후에는 `서버 연결`로 표시한다.
- 2.21에서는 MAC 6개 입력칸 폭을 38px, 간격을 4px로 조정해 MAC 행과 주 동작 버튼이 겹치지 않도록 한다. MAC 행 컨테이너 폭은 주 동작 버튼의 실제 위치를 기준으로 계산하며, 창 크기 변경에도 같은 좌우 배치를 유지한다.
- `+` 버튼은 각 행의 첫 번째 컨트롤로 유지하고 MAC 입력칸은 그 오른쪽에 배치한다. MAC 저장/복원 및 기존 입력 검증 동작은 유지한다.
- 앱 표시/어셈블리/파일/정보창/workflow/artifact 버전을 2.21로 정렬한다. Windows x64 빌드.
- CI 성공은 실제 PXE 클라이언트 부팅 성공을 의미하지 않는다.
- Build attempt 2.21: pending.


## 2.22 MAC 주소 입력칸 간격 보정 및 다이렉트 연결 회귀 확인
- MAC 주소 입력 사각형의 폭 38px은 유지하고 사각형 사이 간격을 6px로 줄여 마지막 사각형이 잘리지 않게 한다. 추가(+) 버튼은 맨 왼쪽에 유지하고, 삭제(−) 버튼은 마지막 입력칸 뒤에 행 폭 안으로 배치한다.
- 사용자는 이전 자체 다이렉트 연결 시 Windows 방화벽 허용 경고창이 표시되었으나 최근 실행에서는 표시되지 않는다고 보고했다. 현재 StartServerAsync 경로는 iVentoy 관리 프로세스를 시작하는 방식이며, 기존 PxeHost 및 방화벽 설정 함수가 남아 있는지와 실제 호출 연결을 확인한다.
- 다이렉트 모드에서 기존 자체 DHCP/TFTP/HTTP/NFS 서버를 사용해야 하는지, iVentoy 실행 경로와 어떻게 분리할지 확인한 뒤 복구한다. 방화벽 경고창 표시 자체를 성공 기준으로 삼지 않고 서버 프로세스 실행, 소켓 바인딩, Windows 방화벽 규칙 적용 결과를 로그로 검증한다.
- 버전/파일/앱/아티팩트 표기는 2.22로 통일한다. 빌드 성공은 실제 클라이언트 PXE 연결 성공과 별개다.


## Easy PXE 2.23 — iVentoy 관리 화면 앱 내부 표시
- 2.18 사용자 로그 logs/EasyPXE_20261212_073521_090_471824f5.txt 확인: ISO 11개 검색 및 iVentoy 관리 서비스 응답은 확인됐지만 PXE/DHCP는 시작되지 않았다. 앱은 관리 주소를 기본 브라우저로 열어 사용자 요구와 다르게 동작했다.
- iVentoy 관리 페이지를 Microsoft Edge WebView2 기반의 Easy PXE 소유 창 안에서 표시한다. 기본 브라우저 실행 호출을 제거하고 iVentoy 엔진은 숨김 실행한다. 앱/엔진 종료 시 내장 창도 정리한다.
- 앱 제목, 상태, 정보창, 진단 로그, assembly/file/informational version, workflow 및 artifact를 2.23으로 정렬한다. Windows x64.
- MAC 주소 입력 행의 6개 칸 간격 보정(2.22)을 유지한다.
- 이 빌드는 관리 화면의 앱 내 표시를 개선한다. PXE 서비스 시작, MAC Filter 자동 적용 및 실제 클라이언트 부팅 성공은 별도 검증 대상이며 성공으로 간주하지 않는다.
- Build attempt 2.23: CI build and portable artifact succeeded (Actions run #415, artifact EasyPXE-2.23-x64, artifact ID 16606197741). The ZIP contains EasyPXE.exe and Resources/js_choiPD_icon.png at the top level. Embedded WebView2 display is compile/package verified; actual WebView2 Runtime availability and physical PXE client boot remain unverified.


## Easy PXE 2.24 — Easy PXE UI only, hidden iVentoy PXE auto-start
- Remove Microsoft WebView2 dependency and the iVentoy management page form entirely. No iVentoy web page is embedded or displayed, and no external browser is intentionally launched by Easy PXE.
- Keep the existing Easy PXE WinForms interface as the only user-facing interface.
- Start the official iVentoy engine with its documented Windows `-R` option to reuse the previously saved iVentoy network configuration and automatically start PXE service.
- Do not treat the management HTTP port 26000 as PXE readiness. Require active UDP 69 (TFTP) and TCP 16000 (PXE HTTP) listeners before showing the server as running.
- If saved iVentoy configuration is unavailable or PXE listeners do not start, fail visibly in Easy PXE rather than opening a browser.
- Align application, assembly, file, informational, workflow and artifact version to 2.24.
- Known limitation: first-time network configuration has to have been saved in iVentoy at least once; the official documentation describes `-R` as reusing the last saved configuration. Real client-side boot remains unverified until tested.
- Build attempt 2.24.


## Easy PXE 2.25 — 2.24 compile-path correction and hidden PXE startup
- Correct the 2.24 refactor by restoring the network-candidate diagnostic method and adding the explicit PXE listener readiness helper.
- Keep WebView2 removed and do not display or launch the iVentoy WebUI.
- Continue using the documented Windows iVentoy `-R` startup path and require UDP 69 plus TCP 16000 listeners before reporting PXE service ready.
- Restore complete failure cleanup and user-visible error reporting in the Easy PXE interface.
- Align all app and artifact version strings to 2.25. Build attempt 2.25.
