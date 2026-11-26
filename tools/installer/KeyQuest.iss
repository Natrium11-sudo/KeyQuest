; Inno Setup-Skript fuer KeyQuest (unpackaged, self-contained, x64).
; Version und Quellordner werden von der CI per Kommandozeile gesetzt:
;   iscc "/dMyAppVersion=1.0.0" "/dMySourceDir=...\publish" tools\installer\KeyQuest.iss
; Ohne Parameter funktioniert der lokale Build mit den Defaults unten.

#ifndef MyAppVersion
  #define MyAppVersion "0.0.0-dev"
#endif

#ifndef MySourceDir
  #define MySourceDir "publish"
#endif

#define MyAppName "KeyQuest"
#define MyAppPublisher "KeyQuest"
#define MyAppExeName "KeyQuest.exe"

[Setup]
; Geschweifte Klammern in der GUID muessen fuer Inno Setup verdoppelt werden.
AppId={{7CDF9019-440C-4ECF-946A-7FFBD4D010C6}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL=https://github.com/Natrium11-sudo/KeyQuest
AppSupportURL=https://github.com/Natrium11-sudo/KeyQuest/issues
AppUpdatesURL=https://github.com/Natrium11-sudo/KeyQuest/releases
DefaultDirName={autopf}\{#MyAppName}
DisableProgramGroupPage=yes
LicenseFile=..\..\LICENSE
OutputBaseFilename=KeyQuest-{#MyAppVersion}-win-x64-setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
MinVersion=10.0.17763
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
UninstallDisplayName={#MyAppName} {#MyAppVersion}
UninstallDisplayIcon={app}\{#MyAppExeName}

[Languages]
Name: "german"; MessagesFile: "compiler:Languages\German.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Desktop-Verknuepfung erstellen"; GroupDescription: "Zusaetzliche Verknuepfungen:"; Flags: unchecked

[Files]
; Der gesamte publish-Ordner muss installiert werden: KeyQuest.exe braucht
; resources.pri und die Windows-App-SDK-DLLs direkt nebeneinander.
Source: "{#MySourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "KeyQuest jetzt starten"; Flags: nowait postinstall skipifsilent
