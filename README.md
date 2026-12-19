# COLONY DRIVER HUB

COLONY DRIVER HUB is a Windows 10/11 device and driver diagnostic project. The customer-facing direction is a native Windows desktop app: the customer opens the app and presses **Scan this PC**. They are not asked to open PowerShell, type commands, or manually create a report.

## Current development status

- [x] Initial read-only Windows scanner prototype.
- [x] Native Windows desktop app foundation (C# / .NET 8 WinForms).
- [x] Reads Plug and Play device names, classes, instance IDs, hardware IDs, status and problem codes through Windows management data.
- [x] Reads available signed-driver provider, version, date and INF metadata.
- [x] Distinguishes an explicit missing-driver code (28), other device errors, confirmed working status (code 0 + status OK), and unclear status.
- [x] Re-scan reads the current Windows state again; it does not assume that a download or installation succeeded.
- [x] Local JSON report export.
- [x] GitHub Actions workflow to publish a self-contained Windows x64 build artifact.
- [ ] Validate compilation and behavior on physical Windows 10/11 PCs.
- [ ] Add verified, hardware-ID-matched official driver source links.
- [ ] Add signed installer / trusted code-signing identity before public customer distribution.
- [ ] Replace the website's manual JSON import flow with a clear app download and report handoff.

## Customer experience target

1. Download and install/open the COLONY DRIVER HUB app.
2. Press **Scan this PC**.
3. Review the computer details and device results.
4. Install a driver only from a verified manufacturer or trusted official source.
5. Press **Scan again**. The app queries Windows again and reflects the actual current device state.

The scanner is read-only. It does not install, update, remove, or modify drivers. It does not require administrator elevation for its intended inventory scan. It does not upload the scan report.

## Accuracy rules

- Windows problem code 28 is classified as missing.
- Other non-zero problem codes are classified as device issues, not as a missing driver.
- Working is used only when Windows reports problem code 0 and status OK.
- Missing or inconsistent status data is shown as unknown, not guessed to be working.
- A working device does not prove that its driver is the newest available version.
- No driver recommendation should be shown unless its hardware ID, Windows version and architecture are matched to a verified official source.
- A new scan reads current Windows data. The app must never mark a driver as fixed just because a file was downloaded.

## Build

The GitHub Actions workflow builds a self-contained Windows x64 executable and uploads it as a workflow artifact. This is a development build, not yet a signed public installer. Windows SmartScreen may warn about unsigned development builds; do not instruct customers to bypass Windows security warnings.

## Project structure

- index.html — Cloudflare Pages website (the existing report viewer is a prototype).
- app/ColonyDriverHub/ — native Windows desktop application.
- scanner/Scan-ColonyDrivers.ps1 — legacy prototype scanner; not the intended customer workflow.
- .github/workflows/build-windows-app.yml — automated Windows build.

## Important

This project is still under development and has not yet been validated on multiple physical PCs. Do not describe it as production-ready until the build succeeds and hardware tests are completed.
