# Spezifikation „YT MPx Loader“ v2.2.0

Vollständige Beschreibung des Verhaltens. Maßgeblich für jedes Detail ist der Code in `../vorlage/`.
Wo diese Datei und die Vorlage sich widersprechen, gilt die Vorlage.

## 1. Technik

| Punkt | Wert |
|---|---|
| Typ | WPF-Desktop-App, `OutputType=WinExe` |
| Framework | `net8.0-windows`, `UseWPF=true`, `Nullable=enable`, `ImplicitUsings=enable` |
| SDK-Zeile | `<Project Sdk="Microsoft.NET.Sdk.WindowsDesktop">` (alt, aber so im Original; erzeugt nur eine Warnung) |
| Version | `2.2.0` (csproj `<Version>`, Fenstertitel, `.iss`) |
| Namespace | `YtMp3Loader` (file-scoped `namespace YtMp3Loader;`) |
| Exe-Name | `YtMp3Loader.exe` |
| Icon | `Assets\YtMp3Loader.ico` (`ApplicationIcon`) |
| NuGet-Pakete | keine |
| Externe Programme | `yt-dlp.exe` und `ffmpeg.exe` im Unterordner `externals\` neben der Exe |
| Getestet mit | yt-dlp 2026.08.19, ffmpeg 9.0.1 essentials (gyan.dev) |

Dateien: `App.xaml`, `App.xaml.cs`, `MainWindow.xaml`, `MainWindow.xaml.cs`, `YtMp3Loader.csproj`,
`YtMp3Loader.iss`, `build-installer.ps1`, `README.md`, `Assets/YtMp3Loader.ico`.

## 2. App.xaml / App.xaml.cs

- `StartupUri="MainWindow.xaml"`, leere `Application.Resources`.
- `DispatcherUnhandledException="Application_DispatcherUnhandledException"`:
  Ist `MainWindow` ein `YtMp3Loader.MainWindow`, dann
  `window.Log($"UNBEHANDELTER ERROR:{NewLine}{e.Exception}")` und `e.Handled = true`.
  Sonst nichts (App stürzt dann normal ab).

## 3. Fenster (MainWindow.xaml)

Fenster: Titel `YT MPx Loader v2.2.0`, 900 × 560, Min 360 × 360, Hintergrund `#1E1E1E`,
Vordergrund `#D4D4D4`, Schrift `Segoe UI`, Ereignis `SizeChanged="Window_SizeChanged"`.
Optik angelehnt an einen dunklen Code-Editor.

### 3.1 Globale Styles (Window.Resources)

- **TextBox**: Hintergrund `#252526`, Text `#D4D4D4`, Rand `#3E3E42` 1 px, Padding 10, Cursor `#FFFFFF`.
- **Button**: Hintergrund `#0E639C`, Text Weiß, Rand `#1177BB` 1 px, Padding `12,6`, SemiBold, Hand-Cursor.
  Hover → Hintergrund `#1177BB`. Deaktiviert → Opacity 0.55.
- **ScrollViewer**: Hintergrund `#252526`, Rand `#3E3E42` 1 px.
- **ProgressBar**: Vordergrund `#0E639C`, Hintergrund `#3E3E42`.
- **FormatSwitchStyle** (ToggleButton, Schiebeschalter mit eigenem Template):
  Spur 54 × 28, CornerRadius 14, Hintergrund `#3E3E42`, Rand `#5A5A5F`;
  Knopf 22 × 22, CornerRadius 11, Weiß, Margin 3, links.
  Checked → Spur `#0E639C` / Rand `#1177BB`, Knopf rechts.
  Hover → Spur Opacity 0.9. Deaktiviert → Spur und Knopf Opacity 0.55.

### 3.2 Raster `ShellGrid`

Spalten: `ActivityColumn` 46 | `ExplorerColumn` 190 | `*`.
Zeilen: `Auto` | `*` | `Auto`.

1. **Activity-Leiste** (Spalte 0, über alle 3 Zeilen), Hintergrund `#333333`, StackPanel mit Texten
   `Y` (Weiß, 20, Bold, Margin `0,16,0,24`), `[ ]` (Weiß, 14, Margin `0,0,0,20`),
   `</>` (`#858585`, 12, Margin `0,0,0,20`), `...` (`#858585`, 16). Alle zentriert. Reine Deko.
2. **Explorer** (Spalte 1, über alle 3 Zeilen), Hintergrund `#252526`, rechter Rand 1 px `#3E3E42`.
   Zeile 42 px: `EXPLORER` (`#BBBBBB`, 11, Margin `16,16,0,0`).
   Darunter StackPanel (Margin `12,10,8,0`): `v  YT MPx Loader` (`#D4D4D4`, SemiBold, unten 10),
   `    MainWindow.xaml` (`#9CDCFE`), `    MainWindow.xaml.cs` (`#DCDCAA`), `    Downloads/` (`#CE9178`),
   `    externals/` (`#CE9178`); je unten 6 außer dem letzten. Reine Deko, nicht klickbar.
3. **Kopfleiste** (Zeile 0, Spalte 2), Margin `12,0,12,10`, Hintergrund `#252526`,
   zwei Spalten 190 | `*`:
   - Links `YT MPx LOADER` (`#569CD6`, Bold, 15, Margin links 14, vertikal zentriert).
   - Rechts horizontales StackPanel:
     - `FormatToggle` (54 × 28, FormatSwitchStyle, `IsChecked=False`, Tooltip `Format: MP3 / MP4`,
       Checked und Unchecked → `FormatToggle_Changed`) + `FormatLabel` `MP3` (Breite 28, Margin links 6,
       `#BBBBBB`, SemiBold). Gruppe mit Margin rechts 8.
     - `StartButton` 130 × 30, Inhalt `▶  Start` (`&#9654;` + zwei Leerzeichen).
     - `OpenDownloadsButton` 150 × 30, Margin links 8, `📂  Downloads` (`&#128194;`).
     - `CheckNamesButton` 130 × 30, Margin links 8, `✓  Namen prüfen` (`&#10003;`).
     - Hinweis `yt-dlp.exe + ffmpeg.exe erforderlich in externals\` (`#858585`, Wrap, Margin links 12).
4. **Inhalt** `MainContentGrid` (Zeile 1, Spalte 2), Margin `12,0,12,0`, ein `TabControl` (Standard-Optik):
   - Tab **Download**: Grid mit Spalten `UrlsColumn` 2* | `ItemsColumn` 3*, Zeilen `UrlsRow` * | `ItemsRow` 0.
     - `UrlsTextBox` (Spalte 0, Margin rechts 6, `AcceptsReturn`, Wrap, vertikale Scrollbar Auto) – eine URL pro Zeile.
     - `ItemsScrollViewer` (Spalte 1, Margin links 6) mit `ItemsPanel` (StackPanel) – Fortschritt je URL.
   - Tab **Playlist**: Zeilen * | Auto | Auto | Auto.
     - `Mp3ListBox` (Hintergrund `#252526`, Rand `#3E3E42`, Text `#D4D4D4`, Margin unten 12).
     - Label `Playlist-Name:` (`#BBBBBB`, 12, unten 4).
     - `PlaylistNameTextBox` Höhe 40, Padding 8, Schrift 14, Vorgabe `Downloads`, unten 10.
     - `CreatePlaylistButton` Höhe 36, Schrift 12, Inhalt `📋  iTunes Playlist erstellen`.
5. **Fußbereich** (Zeile 2, Spalte 2), Margin `12,10,12,0`, Zeilen 110 | Auto:
   - `LogTextBox` ReadOnly, `Consolas` 12, Text `#9CDCFE`, Wrap, beide Scrollbars Auto.
   - StackPanel (Margin oben 8): `OverallStatusText` `Idle` (`#858585`), `OverallProgress` Höhe 18, 0–100.

### 3.3 Responsives Verhalten (`UpdateResponsiveLayout(width)`)

Aufruf im Konstruktor mit `ActualWidth` und bei jedem `SizeChanged` mit `e.NewSize.Width`.
Kompakt, wenn Breite **< 650**:
- Kompakt: Activity- und Explorer-Spalte Breite 0; `UrlsColumn` 1*, `ItemsColumn` 0;
  `UrlsRow` 1*, `ItemsRow` 1*; `ItemsScrollViewer` nach Zeile 1 / Spalte 0 (unter die URLs).
- Normal: 46 / 190; 2* / 3*; `UrlsRow` 1*, `ItemsRow` 0; `ItemsScrollViewer` Zeile 0 / Spalte 1.

## 4. Verhalten (MainWindow.xaml.cs)

Zielordner überall: `Path.Combine(Environment.GetFolderPath(SpecialFolder.UserProfile), "Downloads")`.
Feld `_items` = `List<PerItemUI>`; `PerItemUI` ist private verschachtelte Klasse mit `Url`, `ProgressBar`, `StatusText`.

### 4.1 Konstruktor
`InitializeComponent()`, `UpdateResponsiveLayout(ActualWidth)`, `RefreshMp3List()`.

### 4.2 Log(string message) – public
Eintrag `[HH:mm:ss] {message}{NewLine}`. Nicht im UI-Thread → `Dispatcher.BeginInvoke(() => Log(message))`.
Sonst `LogTextBox.AppendText` + `ScrollToEnd()`.

### 4.3 Formatschalter
`FormatLabel.Text = IsChecked == true ? "MP4" : "MP3"`.

### 4.4 Start (`async void StartButton_Click`)
Ganzer Ablauf in einem äußeren try/catch (catch: Status `Error`, Log `UNERWARTETER ERROR:`+Exception, Button an).
1. Button aus, Log `Start gedrückt. Eingaben werden geprüft.`
2. `ItemsPanel` und `_items` leeren.
3. Zeilen = Text an `\r` und `\n` getrennt, leere entfernt (keine Trim-/URL-Prüfung).
   Keine Zeile → MessageBox `Bitte mindestens eine URL eintragen.` / Titel `Info` / Information; Button an; Ende.
4. Je Zeile: StackPanel (vertikal, Margin 2) mit TextBlock URL (Wrap), TextBlock `Pending`,
   ProgressBar 0–100, Höhe 14. In `ItemsPanel` und `_items`.
5. `OverallStatusText` = `Running`. MP4 = Schalter an. Log `Format: MP4, maximal 540p` bzw. `Format: MP3, 320 kbit/s`.
6. `externals` = `AppDomain.CurrentDomain.BaseDirectory\externals`; Downloads-Ordner anlegen; Log `Download-Ordner: …`.
7. Fehlt `yt-dlp.exe` oder `ffmpeg.exe`: Log `Fehlende Datei in: …`, MessageBox
   `Bitte kopiere yt-dlp.exe und ffmpeg.exe nach:\n{externals}` / `Fehlende Dateien` / Warning; Button an, Status `Idle`; Ende.
8. **Nacheinander** je Eintrag: Status `Starting`, Log `Download {i+1}/{n} startet: {url}`.
   Vorher Mengen der vorhandenen `*.webm`, `*.mp3`, `*.mp4` im Downloads-Ordner merken (OrdinalIgnoreCase).
   `await ProcessUrl(...)`, danach `DeleteTemporaryWebmFiles`, `SanitizeMp3Files(…, vorhandeneMp3)`,
   `SanitizeMp4Files(…, vorhandeneMp4)`; Status `Completed`, Balken 100, Gesamtfortschritt, Log `Download {i+1}/{n} abgeschlossen.`
   Fehler: Status `Error: {ex.Message}`, Log `ERROR bei Download {i+1}:`+Exception; weiter mit nächstem.
   Nach jedem Eintrag `UpdateOverallProgress()`.
9. Status `Finished`, Log `Alle Downloads wurden verarbeitet.`, `RefreshMp3List()`, Button an.

### 4.5 ProcessUrl → yt-dlp-Aufruf
Exakte Argumente (eine Zeile):
```
--newline --no-playlist --restrict-filenames --windows-filenames {FORMAT} -o "{Downloads}\%(title)s.%(ext)s" "{url}"
```
- MP3: `-f "ba/b" --extract-audio --audio-format mp3 --audio-quality 320K`
- MP4: `-f "bv*[height<=540]+ba/b[height<=540]/b" --merge-output-format mp4`

ffmpeg wird nicht direkt aufgerufen; yt-dlp findet es, weil es im selben Ordner liegt.
`ProcessStartInfo`: stdout und stderr umgeleitet, `UseShellExecute=false`, `CreateNoWindow=true`.
`TaskCompletionSource<bool>`; `EnableRaisingEvents=true`.
- Jede nicht leere Zeile aus stdout **und** stderr: loggen; Regex `\b(\d{1,3}(?:\.\d+)?)%` (Compiled);
  Treffer mit InvariantCulture parsen → im UI-Thread `pb.Value = Max(pb.Value, Min(100, p))`,
  Status `Downloading {p:0.##}%`, Gesamtfortschritt.
- `Exited`: im UI-Thread Balken auf 100 falls kleiner, Gesamtfortschritt; Exit-Code 0 → Erfolg, sonst
  `InvalidOperationException("yt-dlp wurde mit Exit-Code {code} beendet. Siehe Log für Details.")`; Prozess `Dispose`.
- Fehler bei `Start` → Exception in den Task.

### 4.6 Gesamtfortschritt
Mittelwert aller Einzelbalken; bei 0 Einträgen nichts tun.

### 4.7 Aufräumen nach jedem Download
- `DeleteTemporaryWebmFiles`: jede `*.webm`, die vorher nicht da war, löschen; Log `Temporäre WEBM-Datei gelöscht: {name}`
  bzw. bei Fehler `WEBM-Datei konnte nicht gelöscht werden: {pfad}`+Exception.
- `SanitizeMp3Files(ordner, skip?)` / `SanitizeMp4Files(ordner, skip)`: für jede Datei, die nicht in `skip` ist:
  Name ohne Endung → Regex `[^A-Za-z0-9]+` durch `_` ersetzen, `_` an Rändern trimmen, leer → `download`.
  Ziel `{name}.mp3`; existiert ein anderes Ziel, dann `{name}_2`, `_3`, … Ist Ziel = Quelle (ohne Groß/Klein) → nichts.
  Sonst `File.Move`; Log `MP3-Dateiname bereinigt: {neu}` bzw. `MP4-…`; Fehler `MP3-Datei konnte nicht umbenannt werden: …`.

### 4.8 Button „Downloads“
Ordner anlegen. Zuerst ein schon offenes Explorer-Fenster dieses Ordners suchen (COM `Shell.Application`,
`shell.Windows()`, nur sichtbare, `LocationURL` → lokaler Pfad, Vergleich ohne Groß/Klein und ohne End-Backslash);
gefunden → `ShowWindow(hwnd, 9)` + `SetForegroundWindow(hwnd)` (user32 P/Invoke). Sonst
`explorer.exe "{ordner}"` mit `UseShellExecute=true`. Jeder Fehler beim Suchen → stiller Rückfall.
Log `Downloads-Ordner geöffnet: …`, Fehler `Downloads-Ordner konnte nicht geöffnet werden:`+Exception.

### 4.9 Button „Namen prüfen“
Ordner anlegen, `SanitizeMp3Files(ordner)` für **alle** MP3s (ohne Skip-Liste), Log `MP3-Namen geprüft: …`.
Fehler: `MP3-Namen konnten nicht geprüft werden:`+Exception. MP4 werden hier nicht behandelt.

### 4.10 Tab Playlist
- `RefreshMp3List()`: ListBox leeren, `*.mp3` nach Dateiname sortiert, Dateinamen eintragen,
  Log `MP3-Liste aktualisiert: {n} Dateien`. Fehler → Log. Aufruf beim Start und nach allen Downloads.
- „iTunes Playlist erstellen“: Name aus Textfeld (Trim, leer → `Downloads`), bereinigt wie 4.7 (leer → `Downloads`).
  Datei `{Downloads}\{name}.m3u`, UTF-8 (mit BOM, `StreamWriter(..., false, Encoding.UTF8)`), überschreibt.
  Inhalt: `#EXTM3U`, dann je MP3 (sortiert) `#EXTINF:-1,{name ohne Endung}` und `{dateiname}` (relativ).
  Log `iTunes-Playlist erstellt: {name}.m3u ({n} Titel)`, MessageBox `Playlist erstellt: {name}.m3u\n\n{n} MP3-Dateien` / `Erfolg`.
  Fehler: Log + MessageBox `Fehler: {msg}` / `Fehler` / Error.

## 5. Build und Installer

`build-installer.ps1` (mit `$ErrorActionPreference='Stop'`):
1. `ISCC.exe` von Inno Setup 6 suchen in `%ProgramFiles(x86)%`, `%LOCALAPPDATA%\Programs`, `%ProgramFiles%`; nicht gefunden → Abbruch.
2. `dotnet publish YtMp3Loader.csproj -c Release -r win-x64 --self-contained true --no-restore -o publish`
   (wegen `--no-restore` vorher einmal `dotnet restore -r win-x64` ausführen).
3. Ordner `setup` anlegen, `ISCC YtMp3Loader.iss` → `setup\setup.exe`.

**Wichtig:** Das csproj kopiert `externals` **nicht**. `yt-dlp.exe` und `ffmpeg.exe` müssen von Hand nach
`publish\externals\` (für den Installer) bzw. `bin\Debug\net8.0-windows\externals\` (zum Testen) gelegt werden.

`YtMp3Loader.iss`: AppName `YT MPx Loader`, Version `2.2.0`, Publisher `YT MPx Loader`,
AppId `{B4BBA4C1-3D95-4BD1-9A26-4C50A7E4E0D7}` (im Skript mit doppelter `{{`), Ziel `{localappdata}\Programs\YT MPx Loader`,
`PrivilegesRequired=lowest` (keine Admin-Rechte), `lzma2` solid, `WizardStyle=modern`, Sprachen Deutsch + Englisch,
optionale Aufgabe Desktop-Verknüpfung, kopiert `publish\*` rekursiv ohne `setup.exe`, Startmenü-Eintrag, Start nach Installation.

## 6. Bekannte Eigenheiten (absichtlich so lassen, sonst ist es kein exakter Nachbau)

- Kopfleiste zeigt „Namen prüfen“ nur für MP3; MP4 werden nur direkt nach einem Download bereinigt.
- URLs werden nicht geprüft; Playlists werden durch `--no-playlist` nicht aufgelöst.
- Der Prozentwert springt bei MP4 (Video + Audio getrennt) nicht zurück, weil `Max` verwendet wird.
- Activity-Leiste und Explorer sind nur Dekoration.
- Kein Abbrechen-Button; Downloads laufen strikt nacheinander.
- In `StartButton_Click` ist der Inhalt des äußeren `try` nicht eingerückt (Formatierung des Originals).
