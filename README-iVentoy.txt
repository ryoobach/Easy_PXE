Easy PXE 2.22 — restored Easy PXE interface with official iVentoy Free engine

This build restores the original Easy PXE interface, ISO/WIM library search/list, MAC entry rows,
status panel, diagnostic log panel and branding.

The app downloads official iVentoy Free 1.0.52 on first use, verifies SHA-256, extracts it under
C:\EasyPXE, and starts the original iVentoy executable. The selected image folder is linked to
iVentoy's iso directory with a Windows junction; original ISO files are not copied or modified.
ISO relative paths containing spaces or non-ASCII characters are rejected.

The original iVentoy management page opens for network-interface and DHCP-pool selection. Easy PXE logs active IPv4 adapters and clearly reports that the PXE service is not started until the user starts it in iVentoy. The undocumented management API is not automated.

Limitations:
- MAC rows are preserved, but per-MAC filtering is not automatically applied. Configure the allowed addresses in iVentoy's MAC Filter page.
- WIM-only boot is not implemented by this ISO-folder integration.
- CI success is not proof of PXE boot. Samsung R60 Legacy BIOS testing is still required.
- iVentoy Free is for non-commercial use and supports up to 20 clients.

Official release: https://github.com/ventoy/PXE/releases/tag/v1.0.52
SHA-256: 5e13c7097b01035346ec440de7da113238fa9ece392cc41c298df6c9f95d75c4
Branding: Ryoo Jaesang & 최피디
