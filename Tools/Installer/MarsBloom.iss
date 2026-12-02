; Mars Bloom — Windows installer (Inno Setup 6).
; 1. In Unity: Mars Bloom > Build > Jeu complet (Windows)  ->  Builds\Full
; 2. Compile this script:  ISCC.exe Tools\Installer\MarsBloom.iss  ->  Builds\Installer\MarsBloom_Setup.exe
; Installs for the current user (no administrator rights), Start menu shortcut, optional desktop shortcut,
; uninstaller in Windows' "Installed apps". The game's saves live in the user's AppData\LocalLow and are kept
; on uninstall.

#define AppName "Mars Bloom"
#define AppVersion "1.0"
#define BuildDir "..\..\Builds\Full"

[Setup]
AppId={{5C39F132-75C5-49C0-B648-A562ED8E476E}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\..\Builds\Installer
OutputBaseFilename=MarsBloom_Setup
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\MarsBloom.exe
UninstallDisplayName={#AppName}

[Languages]
Name: "french"; MessagesFile: "compiler:Languages\French.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
; the whole build, without the folders Unity marks as not to be shipped (debug symbols, backups)
Source: "{#BuildDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs; Excludes: "\MarsBloom_BackUpThisFolder_ButDontShipItWithYourGame\*,\MarsBloom_BurstDebugInformation_DoNotShip\*"

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\MarsBloom.exe"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\MarsBloom.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\MarsBloom.exe"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
