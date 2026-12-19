# COLONY DRIVER HUB

COLONY DRIVER HUB is a Windows device and driver diagnostic project. Its first prototype uses a **read-only local PowerShell scanner** and a static website that displays the resulting JSON report.

## Current prototype

- Reads Windows Plug and Play device status.
- Collects device names, classes, instance IDs, hardware IDs, problem codes, and available signed-driver provider/version/INF details.
- Classifies devices as:
  - `working`: Windows reports status OK and problem code 0.
  - `missing`: Windows reports problem code 28 (driver not installed).
  - `problem`: another non-zero problem code or a non-OK device status.
- Exports a JSON report locally.
- Website imports and displays the report in the browser. The report is not uploaded.

## Run the scanner (Windows 10/11)

1. Download `scanner/Scan-ColonyDrivers.ps1` from this repository.
2. Open PowerShell in the downloaded file's folder.
3. Run:

   ```powershell
   powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Scan-ColonyDrivers.ps1
   ```

4. The scanner creates `colony-driver-report.json` in the current folder.
5. Open the COLONY DRIVER HUB website and import that JSON file.

To choose another output location:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Scan-ColonyDrivers.ps1 -OutputPath "$env:USERPROFILE\Desktop\colony-driver-report.json"
```

## Important accuracy limits

- This prototype does not install, update, remove, or modify drivers.
- A problem code other than 28 is **not** labelled as a missing driver. It is shown as a device issue.
- A working status means Windows currently reports the device as OK; it does not prove the driver is the newest available version.
- Driver update recommendations and download links are not implemented yet. They must be matched against hardware IDs, Windows version, and architecture, and should prefer the device manufacturer's official support source.
- A fresh scan creates a new report. Import the new report after installing a driver to see the updated Windows state.
- The scanner has not yet been validated on multiple physical PCs. Treat this as an early prototype, not a production diagnostic utility.

## Project files

- `index.html` — static report viewer for Cloudflare Pages.
- `scanner/Scan-ColonyDrivers.ps1` — local read-only Windows scanner.
