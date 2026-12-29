#define AppName "LEOPARD"
#define AppVersion "1.0.0"
#ifndef PublishDir
  #define PublishDir "..\..\artifacts\installer\publish"
#endif
#ifndef InstallerOutput
  #define InstallerOutput "..\..\artifacts\installer"
#endif

[Setup]
AppId={{B2CB76F4-7D27-4428-8F1A-4289622BA044}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=LEOPARD
DefaultDirName={autopf}\LEOPARD
DefaultGroupName=LEOPARD
DisableProgramGroupPage=yes
OutputDir={#InstallerOutput}
OutputBaseFilename=LEOPARD-Setup-x64
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
UninstallDisplayIcon={app}\LEOPARD.exe
WizardStyle=modern
Compression=lzma2
SolidCompression=yes
RestartApplications=no

[Tasks]
Name: "desktopicon"; Description: "Створити ярлик на робочому столі"; GroupDescription: "Додаткові ярлики:"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\LEOPARD"; Filename: "{app}\LEOPARD.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\LEOPARD"; Filename: "{app}\LEOPARD.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\LEOPARD.exe"; Description: "Запустити LEOPARD"; Flags: nowait postinstall skipifsilent
