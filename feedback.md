# Build feedback

## 0.01 initial CI
- Fresh source project created; no prior Easy Boot application code reused.
- Upstream engine: erwan2212/tinypxeserver pxesrv.zip.
- CI: Windows x64, .NET 8 WinForms, portable ZIP artifact.
- Build result: success (GitHub Actions run 47713278484).
- Artifact: EasyPXE-0.01-x64.
- PXE boot verification: not performed; no isolated LAN/client test available.

## 0.02 interface and branding candidate
- Replaced the placeholder launcher screen with the repository's two-mode Easy PXE Boot layout.
- Added the repository's js_choiPD_icon.png as the app identity and window branding.
- Direct tab: S1/C1 layout, boot image picker, connect/disconnect controls and direct-link help.
- Router tab is present but deliberately deferred; its network implementation is not part of this candidate.
- The current connect action only starts the TinyPXE engine. Selected-image-to-iPXE configuration and zero-configuration direct-link networking are NOT complete or verified.
- Build candidate: 0.02. This version is not considered released until CI succeeds and package checks pass.
