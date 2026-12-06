# Build feedback

## 0.01 initial CI
- Fresh source project created; no prior Easy Boot application code reused.
- Upstream engine: erwan2212/tinypxeserver pxesrv.zip.
- CI: Windows x64, .NET 8 WinForms, portable ZIP artifact.
- Build result: pending GitHub Actions.
- PXE boot verification: pending isolated LAN test.

## CI correction
- Compile error for STAThread namespace fixed; nullable context enabled.
- Rebuild is triggered by the source correction commit.
