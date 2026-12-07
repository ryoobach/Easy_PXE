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
