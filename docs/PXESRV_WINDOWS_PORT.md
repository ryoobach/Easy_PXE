# pxesrv Windows integration

## Approved direction

Use the MIT-licensed source from https://github.com/DongJeremy/pxesrv as the PXE service engine, and retain the Easy PXE user experience. Do not launch a separate pxesrv.exe process. The intended release remains one EasyPXE application.

## Source review

- Upstream commit: master at review time (2026-12-07).
- Language: Go; module declares Go 1.14.
- License: MIT; preserve the upstream copyright and license notice when redistributing source or substantial portions.
- Services: DHCP, TFTP, HTTP, and iPXE.
- The upstream Makefile already contains a Windows amd64 build target.
- README nevertheless lists Linux distributions as the supported runtime platforms. A Windows compile is not proof of correct Windows networking behavior.

## Integration constraints

The upstream project is a command-line daemon configured by YAML, not a desktop UI. Its core currently starts DHCP/TFTP/HTTP listeners in goroutines and waits for a service error or shutdown. Easy PXE must own the UI and lifecycle. The implementation must not spawn an external server process.

Investigate an in-process bridge between the existing .NET WinForms UI and the Go service (for example, a native Go shared library packaged as an embedded native dependency), or another single-application integration that does not launch a child executable. Verify whether the bridge can start and stop services cleanly and surface logs/status to the UI.

Before replacing the existing PXE host, test Windows x64 behavior for:
- UDP DHCP bind and DHCP Discover/Offer/Request/Ack on the selected adapter
- TFTP RRQ, option negotiation, large-file transfer, and timeout/retry behavior
- HTTP large ISO transfer, byte ranges, and correct content headers
- BIOS and x64 UEFI iPXE chainloading
- clean start/stop and repeated start/stop without leaked listeners

## Current work

- Added a Windows runner compatibility workflow that checks upstream Go packages and compiles the original source for Windows amd64.
- This is a compile compatibility gate only. It does not yet integrate the server into Easy PXE and does not establish successful PXE boot behavior.
- Do not remove the current Easy PXE host until the in-process integration and real network tests pass.
