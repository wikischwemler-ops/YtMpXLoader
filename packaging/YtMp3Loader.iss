; YT MPx Loader - Installer (Inno Setup 6)
; Installation pro Benutzer, ohne Administratorrechte.
; Bauen: build-installer.ps1 (übergibt die Version aus YtMp3Loader.csproj)

#ifndef AppVersion
  #define AppVersion "2.4.0"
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
ShowLanguageDialog=no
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
Name: "en"; MessagesFile: "compiler:Default.isl"

[Messages]
WelcomeLabel2=This will install [name/ver] on your computer.%n%nYT MPx Loader downloads several videos one after another as MP3 (320 kbit/s) or MP4 (540p at most, for PC and iPhone). yt-dlp and ffmpeg are included.%n%nNo administrator rights are required.

[CustomMessages]
AutostartTask=Start with Windows
StartOptions=Startup:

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

; Bilder der animierten Seite, entstehen mit packaging/make_graphics.py
Source: "howto\frame-*.bmp"; Flags: dontcopy

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon
Name: "{userstartup}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: autostart

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[Code]
const
  FrameCount = 40;
  FramesPerStep = 10;
  FrameMs = 110;
  HoldTicks = 18;   { the last frame of each step stays for about 2 seconds }

var
  HowPage: TWizardPage;
  HowImage: TBitmapImage;
  Frame, Hold: Integer;
  TimerId: LongWord;

function SetTimer(hWnd, nIDEvent, uElapse, lpTimerFunc: LongWord): LongWord;
  external 'SetTimer@user32.dll stdcall';
function KillTimer(hWnd, nIDEvent: LongWord): BOOL;
  external 'KillTimer@user32.dll stdcall';

function FrameFile(N: Integer): String;
begin
  Result := Format('frame-%.3d.bmp', [N]);
end;

procedure ShowFrame;
begin
  HowImage.Bitmap.LoadFromFile(ExpandConstant('{tmp}\') + FrameFile(Frame));
end;

procedure OnTick(Wnd, Msg, IdEvent, Time: LongWord);
begin
  if ((Frame + 1) mod FramesPerStep = 0) and (Hold < HoldTicks) then
  begin
    Hold := Hold + 1;
    Exit;
  end;
  Hold := 0;
  Frame := (Frame + 1) mod FrameCount;
  ShowFrame;
end;

procedure StopAnimation;
begin
  if TimerId <> 0 then
  begin
    KillTimer(0, TimerId);
    TimerId := 0;
  end;
end;

procedure InitializeWizard;
var
  I, W, H: Integer;
begin
  for I := 0 to FrameCount - 1 do
    ExtractTemporaryFile(FrameFile(I));
  HowPage := CreateCustomPage(wpInfoBefore, 'How it works', 'YT MPx Loader in four steps');
  HowImage := TBitmapImage.Create(HowPage);
  HowImage.Parent := HowPage.Surface;
  W := HowPage.SurfaceWidth;
  H := W * 500 div 960;
  if H > HowPage.SurfaceHeight then
  begin
    H := HowPage.SurfaceHeight;
    W := H * 960 div 500;
  end;
  HowImage.SetBounds((HowPage.SurfaceWidth - W) div 2, 0, W, H);
  HowImage.Stretch := True;
  ShowFrame;
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if CurPageID = HowPage.ID then
  begin
    Frame := 0;
    Hold := 0;
    ShowFrame;
    if TimerId = 0 then
      TimerId := SetTimer(0, 0, FrameMs, CreateCallback(@OnTick));
  end
  else
    StopAnimation;
end;

procedure DeinitializeSetup;
begin
  StopAnimation;
end;
