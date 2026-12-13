; ============================================================
;  MiniMarket Pro 1.0 - Instalador profesional (Setup.exe)
;  Para compilarlo necesitas Inno Setup (gratis): https://jrsoftware.org/isdl.php
;  1. Instala Inno Setup
;  2. Abre este archivo con Inno Setup
;  3. Menú "Build" → "Compile"  (o Ctrl+F9)
;  4. El resultado queda en .\Output\MiniMarketPro-1.0-Setup.exe
; ============================================================

#define MyAppName "MiniMarket Pro"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "MiniMarket Pro"
#define MyAppExeName "MiniMarketPro.exe"

[Setup]
AppId={{7A2C4E5D-9B3F-4E1A-8C6D-MiniMarketPro01}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
OutputDir=Output
OutputBaseFilename=MiniMarketPro-1.0-Setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesOverridesAllowed=dialog
; Instalación por usuario (no requiere administrador) si el usuario elige "solo para mí"
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "desktopicon"; Description: "Crear acceso directo en el Escritorio"; GroupDescription: "Accesos directos:"

[Files]
; Copia todo el programa (build autocontenido: incluye .NET, no requiere instalar nada)
Source: "MiniMarketPro-portable\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Desinstalar {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Iniciar {#MyAppName}"; Flags: nowait postinstall skipifsilent