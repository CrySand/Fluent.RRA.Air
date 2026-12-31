; Fluent.RRA Air installer (Inno Setup 7).
; Per-user install; no administrator prompt and no browser/HTML auto-open.

#define MyAppName "Fluent.RRA Air"
#define MyAppVersion "0.1.1"
#define MyAppPublisher "Fluent.RRA Air Project"
#define MyAppExeName "Fluent.RRA.Air.exe"
#define MyPayloadDir "..\dist\Fluent.RRA.Air-v0.1.1-win-x64-portable"

#if !FileExists(AddBackslash(MyPayloadDir) + "Fluent.RRA.Air.exe")
  #error Air portable payload is missing; stage the portable directory first.
#endif

[Setup]
AppId=6E7A1B8C-4D2F-4A7B-9C1D-2F8E5A6B7C9D
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} v{#MyAppVersion}
AppPublisher={#MyAppPublisher}
VersionInfoVersion=0.1.1.0
VersionInfoProductVersion=0.1.1
VersionInfoProductName=Fluent.RRA Air
VersionInfoDescription=Fluent.RRA Air Setup
VersionInfoCompany=Fluent.RRA Air Project
DefaultDirName={localappdata}\Programs\Fluent.RRA.Air
DefaultGroupName=Fluent.RRA Air
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
OutputDir=..\dist
OutputBaseFilename=Fluent.RRA.Air-Setup-v{#MyAppVersion}-win-x64
SetupIconFile=..\Assets\Icons\Fluent.RRA.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}
Compression=lzma2/fast
SolidCompression=yes
WizardStyle=modern
WizardSizePercent=110
UsePreviousAppDir=yes
CloseApplications=yes
RestartApplications=no
RestartIfNeededByRun=no
SetupLogging=yes
AllowNoIcons=yes
ShowLanguageDialog=no

[Languages]
Name: "chinesesimp"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"

[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式"; GroupDescription: "附加任务："; Flags: unchecked

[Files]
Source: "{#MyPayloadDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Fluent.RRA Air"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\Fluent.RRA Air"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "启动 Fluent.RRA Air"; Flags: nowait postinstall skipifsilent
