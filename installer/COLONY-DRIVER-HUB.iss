#define AppName "COLONY DRIVER HUB"
#define AppVersion "0.2.0"
#define AppPublisher "COLONY"
#define AppExeName "COLONY-DRIVER-HUB.exe"

[Setup]
AppId={{C2E28E4F-89A4-4CF7-9F2D-2D4E7D68A271}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={localappdata}\Programs\COLONY DRIVER HUB
DefaultGroupName=COLONY DRIVER HUB
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=..\installer-output
OutputBaseFilename=COLONY-DRIVER-HUB-Setup-x64
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
SetupIconFile=..\app\ColonyDriverHub\colony-driver-hub.ico
UninstallDisplayName={#AppName}
ArchitecturesInstallIn64BitMode=x64
Uninstallable=yes

[Files]
Source: "..\publish\{#AppExeName}"; DestDir: "{app}"; Flags: ignoreversion

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "COLONY DRIVER HUB"; ValueData: """{app}\{#AppExeName}"""; Flags: uninsdeletevalue

[Run]
Filename: "{app}\{#AppExeName}"; Description: "Start COLONY DRIVER HUB background agent"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{sys}\taskkill.exe"; Parameters: "/F /IM {#AppExeName}"; Flags: runhidden; RunOnceId: "StopColonyDriverHub"
