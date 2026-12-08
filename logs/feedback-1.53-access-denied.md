# EasyPXE 1.53 image preparation access-denied follow-up

- User reported: image preparation failed with Windows `Access to the path 'C:\\Documents ...' is denied`.
- Updated ISO content enumeration to avoid descending into Windows-managed `System Volume Information` and `$RECYCLE.BIN` folders on mounted media.
- Other access-denied failures now identify the exact directory being enumerated instead of presenting an ambiguous path-only exception.
- Added full exception details to the app activity log for diagnosis; the dialog remains concise.
- Version remains 1.53 until a successful x64 build is confirmed. Physical image preparation and PXE boot still require user-side retest.
