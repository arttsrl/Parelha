; Instalador do Parelha (Inno Setup 6). Compilar com: ISCC.exe installer\Parelha.iss
; Antes: dotnet publish ... -o publish  (veja o README)
; O instalador NAO altera o Chrome nem o Windows alem de instalar o programa: so ENSINA, na ultima tela.

#define MyAppName "Parelha"
#define MyAppVersion "0.1.0"
#define MyAppPublisher "artts"
#define MyAppExeName "Parelha.exe"

[Setup]
AppId={{CA90ADBC-0FE8-4C5F-827E-27D8C8EDA027}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
; Pasta padrao: C:\Program Files\Parelha (Arquivos de Programas). Pede permissao de administrador, como a maioria dos instaladores.
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=commandline
LicenseFile=..\LICENSE
InfoAfterFile=aviso-oclusao.txt
OutputDir=..\dist
OutputBaseFilename=Parelha-Setup-{#MyAppVersion}
SetupIconFile=..\src\Parelha\Assets\parelha.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.18362

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\publish\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\THIRD-PARTY-NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Abrir o Parelha agora"; Flags: nowait postinstall skipifsilent

; A configuracao do usuario (%APPDATA%\Parelha\config.json) NAO e apagada ao desinstalar.