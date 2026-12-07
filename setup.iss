[Setup]
AppId={{AE94081C-E5BF-4E18-B876-11529D24EC97}
AppName=Human Intelligence Engineering
AppVersion=0.14.0
SetupIconFile=Content\Artwork\learning-mark.ico
ArchitecturesAllowed=x64compatible
DefaultDirName={localappdata}\Programs\Human Intelligence Engineering
PrivilegesRequired=lowest
DefaultGroupName=Human Intelligence Engineering
DisableProgramGroupPage=yes
DisableWelcomePage=no
OutputDir=release
OutputBaseFilename=Human-Intelligence-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
MinVersion=10.0.19041
UninstallDisplayIcon={app}\HumanIntelligence.exe
CloseApplications=yes
RestartApplications=no

[Files]
Source: "LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "THIRD-PARTY-NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "build\HumanIntelligence.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "Content\*"; DestDir: "{app}\Content"; Flags: ignoreversion recursesubdirs
Source: "vendor\pdfium\pdfium.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "vendor\pdfium\BUILD_LICENSES\*"; DestDir: "{app}\Licenses\PDFium"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{userprograms}\Human Intelligence Engineering"; Filename: "{app}\HumanIntelligence.exe"; IconFilename: "{app}\Content\Artwork\learning-mark.ico"

[Run]
Filename: "{app}\HumanIntelligence.exe"; Description: "Open Human Intelligence Engineering"; Flags: postinstall nowait skipifsilent
