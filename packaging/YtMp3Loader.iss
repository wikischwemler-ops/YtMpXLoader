; YT MPx Loader - Installer (Inno Setup 6)
; Installation pro Benutzer, ohne Administratorrechte.
; Bauen: build-installer.ps1 (übergibt die Version aus YtMp3Loader.csproj)

#ifndef AppVersion
  #define AppVersion "2.2.0"
#endif
#define AppName "YT MPx Loader"
#define AppExe "YtMp3Loader.exe"

[Setup]
; AppId nie ändern: sonst werden bestehende Installationen nicht aktualisiert
AppId={{B4BBA4C1-3D95-4BD1-9A26-4C50A7E4E0D7}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=wikischwemler-ops
AppPublisherURL=https://github.com/wikischwemler-ops/YtMpXLoader
AppSupportURL=https://github.com/wikischwemler-ops/YtMpXLoader/issues
VersionInfoVersion={#AppVersion}
DefaultDirName={localappdata}\Programs\{#AppName}
DefaultGroupName={#AppName}
UsePreviousAppDir=yes
UsePreviousGroup=yes
UsePreviousTasks=yes
; Alle Seiten zeigen, auch beim Update
DisableWelcomePage=no
DisableDirPage=no
DisableProgramGroupPage=no
DisableReadyPage=no
DisableFinishedPage=no
AlwaysShowDirOnReadyPage=yes
AlwaysShowGroupOnReadyPage=yes
ShowLanguageDialog=auto
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\setup
OutputBaseFilename=YT-MPx-Loader-Setup-{#AppVersion}
SetupIconFile=..\Assets\YtMp3Loader.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
WizardSizePercent=110
WizardImageFile=wizard-large-100.bmp,wizard-large-200.bmp
WizardSmallImageFile=wizard-small-100.bmp,wizard-small-200.bmp
WizardImageStretch=no
CloseApplications=yes
LicenseFile=..\LICENSE
InfoBeforeFile=info.txt

[Languages]
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[Messages]
de.WelcomeLabel2=Dieser Assistent installiert [name/ver] auf Ihrem Computer.%n%nYT MPx Loader lädt mehrere Videos nacheinander als MP3 (320 kbit/s) oder MP4 (bis 540p) in Ihren Downloads-Ordner. yt-dlp und ffmpeg sind dabei.%n%nEs werden keine Administratorrechte benötigt.
en.WelcomeLabel2=This will install [name/ver] on your computer.%n%nYT MPx Loader downloads several videos one after another as MP3 (320 kbit/s) or MP4 (up to 540p) into your Downloads folder. yt-dlp and ffmpeg are included.%n%nNo administrator rights are required.

[CustomMessages]
de.AutostartTask=Mit Windows starten
en.AutostartTask=Start with Windows
de.StartOptions=Start:
en.StartOptions=Startup:

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "autostart"; Description: "{cm:AutostartTask}"; GroupDescription: "{cm:StartOptions}"; Flags: unchecked

[InstallDelete]
; Alte Installationen enthielten den ganzen ffmpeg-Ordner (rund 300 MB); er wird nicht mehr gebraucht.
Type: filesandordirs; Name: "{app}\externals\ffmpeg-*_build"
Type: files; Name: "{app}\setup.exe"
; Verknüpfung der alten Installer-Version im Startmenü
Type: files; Name: "{group}\YtMp3Loader.lnk"

[Files]
Source: "..\publish\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon
Name: "{userstartup}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: autostart

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
