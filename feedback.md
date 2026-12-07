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


## 1.01 새 버전 체계 및 pxesrv 기반 재출발
- 사용자 결정에 따라 기존 0.xx 버전 흐름을 종료하고 새 버전 체계를 1.01부터 시작한다.
- 새 기준 버전 1.01을 프로젝트/파일/정보창/배포 폴더 및 GitHub Actions artifact 이름에 반영했다.
- 작업 브랜치: `pxesrv-windows-port`.
- 기반 엔진 후보: `DongJeremy/pxesrv` (MIT).
- 목표: 공개 pxesrv 소스를 기반으로 Easy_PXE 화면을 유지·교체하고, 외부 서버 프로세스 없이 단일 EasyPXE 앱으로 제공한다.
- Windows x64 호환성 검사는 별도 GitHub Actions에서 진행한다.
- 1.01은 새 개발 기준 버전이며, 성공적인 빌드 및 기본 검증 전까지 정식 성공 빌드로 간주하지 않는다.
- 실제 DHCP/TFTP/HTTP, 대용량 ISO 전송, BIOS/UEFI 네트워크 부팅은 별도 실장비 검증이 필요하다.


## 1.02 DHCP lease collision and Windows TFTP UDP reset handling
- New physical-test log: `logs/EasyPXE_20261207_133955_443_8c1840de.txt`.
- Confirmed server adapter IP and DHCP client lease were both `192.168.77.100`. The previous DHCP lease calculation always selected network + 100 and did not exclude the server address, creating an IP address conflict.
- Corrected DHCP lease selection to calculate the IPv4 subnet range, exclude network/broadcast/server addresses, prefer host offset 100, and scan for another valid address when it collides. With server `192.168.77.100/24`, the client lease will now be `192.168.77.101`.
- Hardened Windows TFTP UDP transfer sockets by disabling WSAECONNRESET delivery for ICMP Port Unreachable notifications and handling any remaining UDP connection-reset notifications inside the normal TFTP retry loops.
- Updated app title, About version, diagnostic version, assembly/file/informational versions, and artifact folder/name to 1.02.
- Build and package validation pending. No claim of successful physical PXE boot until the user retests the 1.02 package.


## 1.03 DHCP/PXE handoff diagnostics
- User tested 1.02 on an existing Windows XP laptop; the PXE attempt exited and the machine continued to its installed Windows XP, so network boot was not achieved.
- Retain the 1.02 DHCP lease collision correction and add clearer DHCP request diagnostics for client MAC, DHCP message type, requested IP, requested server identifier, assigned lease IP, architecture, and selected boot filename.
- Update application title, diagnostic version, assembly/file/informational versions, and artifact name to 1.03.
- This is a diagnostic follow-up build, not proof that the XP laptop has network-booted. The next physical test log is required to identify whether the firmware receives DHCP, fetches the BIOS iPXE loader, and reaches the iPXE script.
