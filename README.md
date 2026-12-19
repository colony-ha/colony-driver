# COLONY DRIVER HUB

COLONY DRIVER HUB is a Windows 10/11 hardware and driver diagnostic service. The website is the customer-facing interface; one Windows installer places the background agent on the PC.

## Current architecture

- Website: Cloudflare Pages at https://colony-driver.pages.dev/
- Windows background agent: C# / .NET 8, packaged inside the single installer.
- The agent listens only on the local PC (127.0.0.1:47831).
- The website calls the local agent when the customer presses **Scan this PC**.
- Scan results are rendered in the website tab. The report is not uploaded to a cloud API by the agent.
- The installer registers the agent to start for the current Windows user and launches it after installation.
- The customer does not need to install a separate agent or open PowerShell.

## Scan data

The scanner reads Windows Plug and Play device names, classes, instance IDs, hardware IDs, status and problem codes, plus available signed-driver provider, version, date and INF metadata. It also reads basic computer and Windows information.

Classification rules:
- Problem code 28: missing driver.
- Other non-zero problem codes: device issue, not automatically "missing".
- Working: only when Windows reports problem code 0 and status OK.
- Missing or inconsistent status: unknown; never guess that it is working.
- A working device does not prove that its driver is the newest available version.

A scan is read-only. It does not install, update, remove, or modify drivers and does not require administrator elevation for its intended inventory scan.

## Driver download recommendations

Official driver links are not implemented yet. A recommendation must not be shown until the hardware ID, Windows version and architecture are matched to a verified manufacturer or trusted official source. No generic or guessed download links.

## Build and release status

GitHub Actions publishes a self-contained Windows x64 agent and builds a single per-user installer using Inno Setup. The installer is currently unsigned; do not ask customers to bypass SmartScreen or other Windows security warnings.

This is still a development build. Compilation, installer behavior, browser-to-local-agent connectivity and scan accuracy must be validated on physical Windows 10/11 PCs before public release. The website download button remains disabled until a tested release is ready.

## Project structure

- `index.html` — website and in-browser scan results.
- `app/ColonyDriverHub/` — Windows scanner and hidden local agent.
- `installer/COLONY-DRIVER-HUB.iss` — single Windows installer.
- `.github/workflows/build-windows-app.yml` — automated build and installer workflow.
- `scanner/Scan-ColonyDrivers.ps1` — legacy prototype only; not the customer workflow.
