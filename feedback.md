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
