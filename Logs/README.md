# Easy PXE Diagnostic Logs

The application uploads diagnostic logs here when the user selects “로그 전송”.

- Filename format: `EasyPXE_YYYYMMDD_HHMMSS.log`
- Timestamp convention: Korean Standard Time (KST).
- Logs should include application startup, adapter selection/status, image scan and selection, server lifecycle, client PXE connection/boot, transfer progress, and errors.
- Do not include GitHub tokens, passwords, or other secrets.
- Each uploaded log should be a separate file; do not overwrite an earlier diagnostic log.

This README keeps the directory in Git even before the first diagnostic log is uploaded.
