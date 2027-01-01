#define AppName "PopQuiz"
#define AppVersion "1.1.0"
#define AppExeName "PopQuiz.exe"
#define PublishDir AddBackslash(SourcePath) + "..\obj\installer\publish"

[Setup]
AppId={{B8079F7D-D907-4B78-9759-27F5C318ECC2}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=PopQuiz
DefaultDirName={localappdata}\Programs\PopQuiz
DefaultGroupName=PopQuiz
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayName={#AppName}
UninstallDisplayIcon={app}\{#AppExeName}
OutputDir=output
OutputBaseFilename=PopQuiz-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "french"; MessagesFile: "compiler:Languages\French.isl"

[Tasks]
Name: "desktopicon"; Description: "Créer un raccourci sur le Bureau"; GroupDescription: "Raccourcis supplémentaires :"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExeName}"; WorkingDir: "{app}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExeName}"; Description: "Lancer PopQuiz"; Flags: postinstall nowait skipifsilent
