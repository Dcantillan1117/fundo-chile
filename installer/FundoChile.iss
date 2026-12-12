; Instalador de Fundo Chile para Windows (Inno Setup 6).
; No lo compiles a mano: usa  installer\crear-instalador.ps1  (compila el juego y después esto).
; Resultado: Build\Instalador\FundoChile-Setup-<versión>.exe

#ifndef AppVersion
  #define AppVersion "1.0"
#endif

[Setup]
AppId={{86D9C8C5-C47F-4C21-BCFC-794C2C2F6A5A}
AppName=Fundo Chile
AppVersion={#AppVersion}
AppVerName=Fundo Chile {#AppVersion}
AppPublisher=Osito & Seon
AppPublisherURL=https://github.com/Dcantillan1117/fundo-chile
DefaultDirName={autopf}\Fundo Chile
DefaultGroupName=Fundo Chile
DisableProgramGroupPage=yes
; se instala sin pedir permisos de administrador (en la carpeta del usuario);
; quien quiera instalarlo para todos puede elegirlo en el primer paso
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
OutputDir=..\Build\Instalador
OutputBaseFilename=FundoChile-Setup-{#AppVersion}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\FundoChile.exe
UninstallDisplayName=Fundo Chile

[Languages]
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "escritorio"; Description: "Crear un acceso directo en el escritorio"; GroupDescription: "Accesos directos:"

[Files]
Source: "..\Build\Windows\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "*_BurstDebugInformation_DoNotShip\*,*_BackUpThisFolder_ButDontShipItWithYourGame\*"

[Icons]
Name: "{group}\Fundo Chile"; Filename: "{app}\FundoChile.exe"
Name: "{group}\Desinstalar Fundo Chile"; Filename: "{uninstallexe}"
Name: "{autodesktop}\Fundo Chile"; Filename: "{app}\FundoChile.exe"; Tasks: escritorio

[Run]
Filename: "{app}\FundoChile.exe"; Description: "Jugar Fundo Chile ahora"; Flags: nowait postinstall skipifsilent
