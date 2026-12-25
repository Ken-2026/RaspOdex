[Setup]
AppId=KenThepin.RaspOdex.Desktop
AppName=RaspOdex
AppVersion=1.5.0-beta.3
AppPublisher=Ken Thepin
AppPublisherURL=https://github.com/Ken-2026/RaspOdex
AppSupportURL=https://github.com/Ken-2026/RaspOdex/issues
VersionInfoVersion=1.5.0.3
DefaultDirName={localappdata}\Programs\RaspOdex
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
UninstallDisplayIcon={app}\RaspOdex.exe
SetupIconFile=..\src\Renombra\RaspOdex.ico
WizardStyle=modern
OutputDir={#BuildRoot}\output
OutputBaseFilename=RaspOdex-1.5.0-beta.3-Windows-x64
Compression=lzma2/fast
SolidCompression=yes
ChangesAssociations=yes
CloseApplicationsFilter=RaspOdex.exe,RaspOdexMenu.exe,llama-server.exe
RestartApplications=no
DisableWelcomePage=no
[Languages]
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
[Messages]
es.WelcomeLabel1=Instalar RaspOdex
es.WelcomeLabel2=Renombra fotos y documentos en tu equipo. Esta beta incluye el motor de IA local y la base de datos geográfica.%n%nSe instalará solo para tu cuenta. Antes de empezar, guarda los lotes abiertos y cierra RaspOdex.%n%nPrueba primero con copias y revisa los nombres antes de aplicar los cambios.
[Tasks]
Name: "desktop"; Description: "Crear un acceso directo en el escritorio"; Check: CanCreateDesktop
Name: "menu"; Description: "Añadir «Renombrar con RaspOdex» al menú clásico del Explorador"; Check: CanCreateMenu
[Files]
Source: "{#BuildRoot}\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs
[Icons]
Name: "{userprograms}\RaspOdex"; Filename: "{app}\RaspOdex.exe"; WorkingDir: "{app}"
Name: "{userdesktop}\RaspOdex"; Filename: "{app}\RaspOdex.exe"; WorkingDir: "{app}"; Tasks: desktop
[Registry]
Root: HKCU; Subkey: "Software\Classes\*\shell\RaspOdex.Desktop"; ValueType: string; ValueName: "MUIVerb"; ValueData: "Renombrar con RaspOdex"; Flags: uninsdeletekey; Tasks: menu
Root: HKCU; Subkey: "Software\Classes\*\shell\RaspOdex.Desktop"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\RaspOdex.exe"",0"; Tasks: menu
Root: HKCU; Subkey: "Software\Classes\*\shell\RaspOdex.Desktop"; ValueType: string; ValueName: "MultiSelectModel"; ValueData: "Player"; Tasks: menu
Root: HKCU; Subkey: "Software\Classes\*\shell\RaspOdex.Desktop\command"; ValueType: string; ValueData: """{app}\RaspOdexMenu.exe"" ""%1"""; Tasks: menu
[Run]
Filename: "{app}\RaspOdex.exe"; Description: "Abrir RaspOdex"; Flags: nowait postinstall skipifsilent
[Code]
function CanCreateDesktop: Boolean;
begin
  Result := not FileExists(ExpandConstant('{userdesktop}\RaspOdex.lnk'));
end;
function CanCreateMenu: Boolean;
begin
  Result := not RegKeyExists(HKCU, 'Software\Classes\*\shell\RaspOdex.Rename');
end;
