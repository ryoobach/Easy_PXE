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
