; Inno Setup script for the Windows installer of Team To Do.
; Built by .github/workflows/release.yml after the self-contained Windows publish.

#if GetEnv("APP_VERSION") != ""
  #define MyAppVersion GetEnv("APP_VERSION")
#else
  #define MyAppVersion "1.0.0"
#endif

#define MyAppName "Team To Do"
#define MyAppExeName "TeamToDo.App.exe"
#define MyAppPublisher "Graphene Lab"
#define MyAppURL "https://github.com/Graphene-Lab/team-to-do"

[Setup]
AppId={{6F1C2B7A-4D8E-4A51-9C3F-2E7B5D0A9F14}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL=https://graphenelab.it/
AppSupportURL={#MyAppURL}/issues
AppUpdatesURL={#MyAppURL}/releases
DefaultDirName={localappdata}\Programs\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
MinVersion=10.0.17763
OutputDir=..\publish
OutputBaseFilename=TeamToDo-windows-x64-setup
SetupIconFile=TeamToDo.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "italian"; MessagesFile: "compiler:Languages\Italian.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: checkedonce

[Files]
Source: "..\publish\windows\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{userprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Comment: "{#MyAppName}"
Name: "{userdesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon; Comment: "{#MyAppName}"

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent
