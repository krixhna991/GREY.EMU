[Setup]
AppName=GREY.EMU
AppVersion=2.1.0
DefaultDirName={localappdata}\GREY.EMU
DefaultGroupName=GREY.EMU
DisableDirPage=no
DisableProgramGroupPage=yes
OutputDir=D:\GREY.EMUproj\publish
OutputBaseFilename=GREY.EMU-Setup-v2.1.0
SetupIconFile=D:\GREY.EMUproj\Assets\icon.ico
UninstallDisplayIcon={app}\GreyEmu.exe
Compression=lzma2
SolidCompression=yes
PrivilegesRequired=lowest

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional icons:"

[Files]
Source: "D:\GREY.EMUproj\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\GREY.EMU"; Filename: "{app}\GreyEmu.exe"
Name: "{autodesktop}\GREY.EMU"; Filename: "{app}\GreyEmu.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\GreyEmu.exe"; Description: "Launch GREY.EMU"; Flags: nowait postinstall skipifsilent