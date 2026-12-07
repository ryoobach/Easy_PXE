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
