#ifndef MyAppVersion
  #define MyAppVersion "1.4.0"
#endif
#ifndef MyAppArch
  #define MyAppArch "x64compatible"
#endif
#ifndef MyOutputBaseFilename
  #define MyOutputBaseFilename "CampusMate-1.4.0-win-x64-setup"
#endif
#ifndef MyRepoRoot
  #define MyRepoRoot ".."
#endif
#ifndef MyAppSourceDir
  #define MyAppSourceDir "..\releases\publish-win-x64"
#endif
#ifndef MyOutputDir
  #define MyOutputDir "..\releases"
#endif

[Setup]
AppId={{8C7F94E2-3B1A-4D7E-9A41-2A774011E901}
AppMutex=CampusMateDesktopSingleMutex
CloseApplications=yes
AppName=CampusMate
AppVersion={#MyAppVersion}
AppVerName=CampusMate v{#MyAppVersion}
AppPublisher=CampusMate Student Project
AppPublisherURL=https://github.com/ta-syn/CampusMate
AppSupportURL=https://github.com/ta-syn/CampusMate/issues
AppUpdatesURL=https://github.com/ta-syn/CampusMate/releases
DefaultDirName={autopf}\CampusMate
DefaultGroupName=CampusMate
AllowNoIcons=yes
LicenseFile={#MyRepoRoot}\LICENSE
OutputDir={#MyOutputDir}
OutputBaseFilename={#MyOutputBaseFilename}
SetupIconFile={#MyRepoRoot}\CampusMate\Assets\campusmate.ico
UninstallDisplayIcon={app}\CampusMate.exe
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed={#MyAppArch}
ArchitecturesInstallIn64BitMode={#MyAppArch}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#MyAppSourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\CampusMate"; Filename: "{app}\CampusMate.exe"
Name: "{group}\{cm:UninstallProgram,CampusMate}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\CampusMate"; Filename: "{app}\CampusMate.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\CampusMate.exe"; Description: "{cm:LaunchProgram,CampusMate}"; Flags: nowait postinstall skipifsilent
