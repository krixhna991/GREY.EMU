[Setup]
AppName=GREY.EMU
AppVersion=1.0.0
DefaultDirName={localappdata}\GREY.EMU
DefaultGroupName=GREY.EMU
DisableDirPage=no
DisableProgramGroupPage=yes
OutputDir=D:\GREY.EMU\publish
OutputBaseFilename=GREY.EMU-Setup-v1.0
SetupIconFile=D:\GREY.EMU\Assets\icon.ico
UninstallDisplayIcon={app}\GreyEmu.exe
Compression=lzma2
SolidCompression=yes
PrivilegesRequired=lowest

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional icons:"

[Files]
Source: "D:\GREY.EMU\publish\GREY.EMU-v1.0-win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\GREY.EMU"; Filename: "{app}\GreyEmu.exe"
Name: "{autodesktop}\GREY.EMU"; Filename: "{app}\GreyEmu.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\GreyEmu.exe"; Description: "Launch GREY.EMU"; Flags: nowait postinstall skipifsilent