# Easy PXE Build Guidelines

Last updated: 2026-12-14

This document is the source of truth for every Easy PXE change and build. Read it and `feedback.md` before editing source, changing the interface, or starting a build. Do not ask the user to repeat requirements already recorded here.

## 1. Project purpose and scope

- Easy PXE is a Windows application for network-based Windows installation and recovery, including Windows PE.
- Windows XP, 7, 10, 11 and PE are the target compatibility range. Validate legacy BIOS and UEFI paths separately where applicable.
- Windows boot/install/recovery is the first milestone. Linux support is deferred until Windows boot works reliably.
- Do not claim that arbitrary ISO files are PXE-bootable merely because they appear in the file list.
- Do not load an entire ISO into client RAM. Serve the required boot files and installation payload over the network.

## 2. Mandatory reference files

- Follow the repository's `interface.png` for the main window. Do not redesign or rearrange the interface independently.
- Follow `info.png` for the information/about presentation.
- Keep the Easy PXE name and supplied app/team branding assets. Do not substitute unrelated artwork.
- The header text “Network Multiboot” must be fully visible; no clipping or truncation.
- The About dialog branding line must be exactly: `Ryoo Jaesang & 최피디`. Do not write “공동제작”.
- Use a small circular information (“i”) control. Do not add a separate Help window.

## 3. Versioning

- The new version sequence starts at `0.01`.
- Increase the target version by exactly `0.01` for every build attempt, whether the attempt succeeds or fails. The next target after `0.02` is `0.03`.
- Keep the app display version, assembly version, file version, informational version, ZIP filename, artifact name, and About dialog version consistent.
- Do not advance twice for a single build attempt. Record the attempted version and outcome in `feedback.md`.

## 4. Interface behavior

- The UI must retain the Direct connection and Router/network modes shown in the reference.
- Image workflow: select the folder containing images, scan that folder locally, show the discovered ISO/WIM candidates, select an image, then change the action button to “서버 실행...”.
- “이미지 검색” means scanning the selected local folder; it is not an internet search.
- MAC entry must support both manual entry and discovery. “찾기” uses a magnifier icon; “추가” uses a plus icon.
- Discovery must target the relevant wired network adapter, not accidentally use the server's Wi-Fi connection. A discovered MAC is not proof that a PXE client has connected.
- Add a new MAC row when the user chooses Add; retain the ability to enter a MAC manually.
- Keep the application responsive while services are running. Show server state, client activity, transfer/progress status, and a readable live log.
- The app must not open an iVentoy browser page or expose a separate iVentoy web UI. The Easy PXE interface remains the user-facing interface.

## 5. Networking requirements

- Direct mode must work with the server connected directly to a client over Ethernet; a router must not be required.
- Router mode must support multiple wired clients on the existing LAN.
- The user's test topology may have the server connected to the router over Wi-Fi and the PXE client connected to a separate wired Ethernet adapter. Keep the two interfaces distinct.
- Detect and validate the selected interface, subnet, DHCP situation, and address conflicts before providing network services.
- Do not change router settings or start a competing DHCP service on an existing LAN without an explicit, safe design.
- Requested address convention for router-mode planning: server ending in .200 and clients from .201 onward. Treat these as preferences, not unconditional assignments; validate subnet, DHCP pool, and conflicts first.
- Per-client image assignment must be supported for multi-client operation.

## 6. Logging and log upload

- Keep runtime, adapter, image selection, server, client connection/boot, transfer, and error events in the diagnostic log.
- Provide an in-app “로그 전송” action. The user should not need to copy log text manually.
- Prefer Windows Credential Manager for the GitHub fine-grained token. Never embed the token in source, settings, or logs. On first use, prompt with a masked field and save it to the current Windows user's credential store.
- Upload logs to the repository's `Logs/` directory with a unique timestamped filename, for example `EasyPXE_20261214_162530.log`, using Korean local time (KST) for the filename.
- Never put a real GitHub token in source code, a committed settings file, or a log. Use a secure credential mechanism and minimum required repository permissions.
- Do not report upload success until GitHub confirms the upload. Show a clear failure message if authentication or upload fails.
- Avoid logging secrets, access tokens, or unnecessary personal data.

## 7. Packaging and release

- Deliver one ZIP that extracts once and contains the runnable `EasyPXE.exe` at the top level.
- Do not put another ZIP inside the ZIP.
- Do not expose loose PNG/resource files in the extraction root; embed resources or place necessary resources in an orderly internal folder.
- Keep the package compact by avoiding unnecessary files and redundant dependencies, without sacrificing required runtime components.
- The ZIP name and GitHub Actions artifact name must use the same target version and architecture, e.g. `EasyPXE_0.02_win-x64.zip`.
- Confirm the workflow uploads the exact ZIP it created. Check paths and filenames for version mismatches.
- Preserve build logs and make the workflow result/artifact easy to inspect.

## 8. Build and acceptance checks

Before a build:
1. Read this file and `feedback.md`.
2. Inspect the current source, project file, and workflow. Do not assume a feature exists because it is listed as a requirement.
3. Set every version field and release filename to the same next target.
4. Check the UI against `interface.png` and `info.png`.

After a build:
1. Confirm GitHub Actions completed and inspect the actual result.
2. Confirm the expected artifact exists and is downloadable.
3. Confirm the ZIP opens and contains exactly the intended one-level package.
4. Check that the executable starts and the About version matches the ZIP/artifact version.
5. Report clearly which functions are implemented, which were tested, and which remain incomplete.
6. Do not describe an interface-only placeholder as a working PXE server.

## 9. Current known state at 2026-12-14

- The project targets .NET 8 Windows Forms and publishes for Windows x64.
- The current source presents the UI, scans the selected folder for top-level ISO/WIM files, supports manual MAC entry and an ARP-table picker, and has a GitHub log-upload attempt.
- The current source explicitly states that the DHCP/TFTP and Windows network-boot engine is not connected. Therefore the current application is not yet capable of booting a client over PXE.
- The current workflow file contains a ZIP/artifact filename mismatch: it creates `EasyPXE_0.02_win-x64.zip` but currently points the artifact upload step at `EasyPXE_0.01_win-x64.zip`. Correct this before relying on the artifact.
- The current workflow publish command also sets `SelfContained` inconsistently in two places. Resolve the publish settings deliberately and verify the resulting executable/package size and startup behavior.
