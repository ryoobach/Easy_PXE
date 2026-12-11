Easy PXE 2.15 - iVentoy Free launcher

This package does not reimplement PXE, DHCP, TFTP, iPXE, ISO boot, or Windows PE boot.
It downloads the official iVentoy Free 1.0.52 Windows x64 package directly from the
official ventoy/PXE GitHub release, verifies its SHA-256, extracts it under C:\EasyPXE,
and launches the original iVentoy executable and its original web interface.

Official package:
https://github.com/ventoy/PXE/releases/tag/v1.0.52

Official Windows x64 archive:
https://github.com/ventoy/PXE/releases/download/v1.0.52/iventoy-1.0.52-win64-free.zip

Expected SHA-256:
5e13c7097b01035346ec440de7da113238fa9ece392cc41c298df6c9f95d75c4

First launch requires Internet access. iVentoy itself is downloaded from the official
publisher; it is not repackaged inside this Easy PXE artifact.

Usage:
1. Run EasyPXE.exe as administrator.
2. On first run it downloads and verifies iVentoy, then starts the original iVentoy app.
3. Use the original iVentoy web UI at http://127.0.0.1:26000.
4. Select the server network interface and configure the DHCP address pool in iVentoy.
5. Put ISO files in the iVentoy iso folder. If the previous Easy PXE image folder has an
   ASCII-only path and its subfolders/file names contain no spaces or non-ASCII characters,
   this launcher attempts to connect it as the iVentoy iso folder.

Important:
- iVentoy Free Edition is for non-commercial use and supports up to 20 clients.
- Commercial use requires iVentoy Pro.
- iVentoy's original web interface and boot menu are intentionally retained; this launcher
  does not rebrand or modify iVentoy.
- iVentoy documentation says its installation path and ISO paths/names must not contain
  spaces or Unicode characters. The launcher installs to C:\EasyPXE to avoid spaces.
- This launcher does not claim that any specific client or ISO has passed a real PXE boot test.

License and notices:
iVentoy is a separate third-party product. All rights, trademarks, notices, and license
terms remain with its original author. This launcher does not modify or redistribute the
iVentoy binary package; it downloads the official release directly at runtime.

Easy PXE launcher branding: Ryoo Jaesang & 최피디
