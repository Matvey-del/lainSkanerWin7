# Nova Installer
Windows 7 SP1 x64 compatible WinForms application targeting .NET Framework 4.8.

## Current build
- Lists installed applications from Windows uninstall registry keys.
- Launches EXE/MSI installers with UAC elevation.
- Maintains a simple install queue.
- Reads embedded Authenticode certificate metadata when available.
- Starts the registered uninstall command for a selected application.

## Important limitations
This initial build does not yet implement silent/unattended installs, robust signature-chain/revocation validation, automatic dependency resolution, application updates, transactional rollback, or the .nova package runtime. The .nova extension is reserved and currently not installable. Do not treat the presence of a certificate as proof that a file is safe.

## Requirements
Windows 7 SP1 x64 and .NET Framework 4.8. The app is built by GitHub Actions on Windows Server 2022 and uploaded as a workflow artifact.


Build workflow: `.github/workflows/build.yml` (push to main or manual dispatch).
