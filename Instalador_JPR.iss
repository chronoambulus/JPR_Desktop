; Script do Instalador — JPR Desktop
#define MyAppName "JPR Desktop"
#define MyAppVersion "1.1.0"
#define MyAppPublisher "Prof. Fausto Henrique Moraes Vieira da Silva"
#define MyAppURL "https://matematica-ivosilveira.blogspot.com"
#define MyAppExeName "JPR_Desktop.exe"

#define PastaPublicacao "C:\Users\Fausto\Documents\documentos mesmo\Programação\JPR_Desktop_solucao\JPR_Desktop\bin\Release\net10.0-windows\publish\win-x64"
#define CaminhoIcone "C:\Users\Fausto\Documents\documentos mesmo\Programação\JPR_Desktop_solucao\JPR_Desktop\Midias\icone.ico"

[Setup]
AppId={{8F3B7A2C-4D9E-4B1F-9A6C-2E5D8C1F0A94}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
UninstallDisplayName=Jogo de Perguntas e Respostas - Matemática Ivo Silveira (JPR Desktop v{#MyAppVersion})
UninstallDisplayIcon={app}\{#MyAppExeName}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL=https://github.com/chronoambulus/JPR_Desktop/releases
; Instala na pasta do usuário: não pede senha de Administrador em PCs de escola e permite gravar o SQLite e áudios
DefaultDirName={localappdata}\JPR_Desktop
PrivilegesRequired=lowest
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=Output_Instalador
OutputBaseFilename=JPR_Desktop_Setup_v{#MyAppVersion}
SetupIconFile={#CaminhoIcone}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
//Source: "{#PastaPublicacao}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#PastaPublicacao}\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PastaPublicacao}\Midias\*"; DestDir: "{app}\Midias"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Jogo de Perguntas e Respostas - Matemática Ivo Silveira"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"
Name: "{group}\Desinstalar {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\Jogo de Perguntas e Respostas - Matemática Ivo Silveira"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent