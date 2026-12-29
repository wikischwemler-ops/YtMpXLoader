# YT MPx Loader

Windows-Programm (WPF, .NET 8), das mehrere Videos nacheinander mit
[yt-dlp](https://github.com/yt-dlp/yt-dlp) herunterlädt – als **MP3** (320 kbit/s) oder
**MP4** (höchstens 540p) – und im Ordner `Downloads` des Benutzers ablegt.

![Download-Ansicht: vier URLs, zwei fertig, eine lädt gerade](docs/images/download.png)
*Download: eine URL pro Zeile, Fortschritt je Eintrag und gesamt, unten das Protokoll.*

![Playlist-Ansicht mit fünf MP3-Dateien](docs/images/playlist.png)
*Playlist: alle MP3s im Downloads-Ordner, daraus eine `.m3u`-Playlist für iTunes erstellen.*

<img src="docs/images/schmal.png" alt="Schmales Fenster: Fortschritt unter den URLs" width="320">

*Schmales Fenster (unter 650 px): Seitenleisten verschwinden, der Fortschritt rutscht unter die URLs.*

![Dieselbe Ansicht im dunklen Modus](docs/images/dunkel.png)
*Dunkler Modus, Farbthema Petrol.*

Alle Bilder mit Demo-Daten.

## Funktionen

- Mehrere URLs auf einmal einfügen (eine pro Zeile), sie werden nacheinander geladen
- Schalter **MP3 / MP4** neben „Start“
- Fortschrittsbalken je Eintrag und gesamt, Protokoll mit Uhrzeit
- Dateinamen werden bereinigt (nur Buchstaben, Ziffern und `_`), temporäre `.webm` gelöscht
- **Darstellung** unten rechts: Hell (Standard), Dunkel oder wie Windows, dazu sechs Farbthemen (Graphit, Messgerät, Stahlblau, Windows 11, Monochrom, Petrol); die Wahl wird gespeichert
- **Downloads** öffnet den Ordner oder holt ein schon offenes Explorer-Fenster nach vorn
- **Namen prüfen** bereinigt alle MP3-Namen im Downloads-Ordner
- Tab **Playlist**: `.m3u`-Datei für iTunes aus allen MP3s erstellen
- Das Fenster öffnet auf jedem Bildschirm (13 bis 27 Zoll) vollständig sichtbar, der Inhalt wächst und schrumpft im Verhältnis mit; nach einem Bildschirmwechsel kommt das Fenster von selbst zurück

Bitte nur Inhalte herunterladen, für die du die Rechte hast.

## Installation

Den Installer `YT-MPx-Loader-Setup-<Version>.exe` unter
[Releases](https://github.com/wikischwemler-ops/YtMpXLoader/releases) laden und starten.

- Keine Administratorrechte nötig, Vorgabe-Ordner `%LOCALAPPDATA%\Programs\YT MPx Loader`
- Der Assistent zeigt Lizenz, Info, Zielordner, Startmenü-Ordner und die Optionen
  Desktop-Symbol und „Mit Windows starten“ – auch beim Update
- `yt-dlp.exe` und `ffmpeg.exe` werden im Unterordner `externals` mitinstalliert
- Deinstallieren über „Apps“ in den Windows-Einstellungen oder das Startmenü

## KI-Anbindung (MCP)

Mit dem MCP-Server [`mcp/mcp_server.py`](mcp/mcp_server.py) kann ein KI-Programm Videos laden und
Playlists erstellen, z. B. „Lade diese drei Links als MP3 und mach daraus eine Playlist“. Er nutzt yt-dlp und ffmpeg der
installierten App, das Fenster muss dafür nicht offen sein.

1. YT MPx Loader installieren (siehe oben) und [uv](https://docs.astral.sh/uv/): `winget install astral-sh.uv`.
2. Den Server eintragen (Pfad anpassen).

   Der Server läuft mit jedem KI-Programm, das MCP über stdio unterstützt. Die meisten nehmen diesen Eintrag in ihrer MCP-Konfiguration:

   ```json
   {"mcpServers": {"ytmpxloader": {"command": "uv", "args": ["run", "--script", "D:\\Pfad\\zu\\YtMpXLoader\\mcp\\mcp_server.py"]}}}
   ```

   | Programm | Wo eintragen |
   |---|---|
   | Claude Desktop | Einstellungen, Entwickler, Konfiguration bearbeiten |
   | Gemini CLI | `%USERPROFILE%\.gemini\settings.json` |
   | GitHub Copilot | `%USERPROFILE%\.copilot\mcp-config.json`, im Eintrag zusätzlich `"type": "stdio", "tools": ["*"]` |
   | ChatGPT, Codex | `codex mcp add ytmpxloader -- uv run --script D:\Pfad\zu\YtMpXLoader\mcp\mcp_server.py` |
   | Claude Code | `claude mcp add --scope user ytmpxloader -- uv run --script D:\Pfad\zu\YtMpXLoader\mcp\mcp_server.py` |

   Andere Programme: dort einen MCP-Server vom Typ „stdio“ mit demselben Befehl anlegen.

   Claude Code erkennt ihn im Repo-Ordner selbst über `.mcp.json`.

| Werkzeug | Was es tut |
|---|---|
| `status` | zeigt, ob yt-dlp und ffmpeg gefunden wurden, und den Zielordner |
| `herunterladen` | lädt eine oder mehrere Adressen als `mp3` oder `mp4`, im Hintergrund |
| `download_status` | Fortschritt, fertige Dateien und Fehler |
| `abbrechen` | bricht den laufenden Auftrag ab |
| `mp3_liste` | MP3-Dateien im Downloads-Ordner |
| `namen_pruefen` | zeigt unsaubere MP3-Namen und benennt sie auf Wunsch um |
| `playlist_erstellen` | `.m3u` aus allen oder ausgewählten MP3s |

Anderer Ort für die Programme oder die Downloads: Umgebungsvariablen `YTMPX_EXTERNALS` und `YTMPX_DOWNLOADS` (den Zielordner beachtet auch das Fenster).

Tests: `uv run --with pytest --with "mcp>=1.10,<2" --with yt-dlp pytest tests` (ffmpeg im PATH).

## Selbst bauen

Voraussetzungen: .NET SDK 8 oder neuer, für den Installer [Inno Setup 6](https://jrsoftware.org/isinfo.php).

`yt-dlp.exe` ([Releases](https://github.com/yt-dlp/yt-dlp/releases)) und `ffmpeg.exe`
(z. B. „essentials build“ von [gyan.dev](https://www.gyan.dev/ffmpeg/builds/)) in den Ordner
`externals\` im Projektordner legen. Der Ordner wird nicht eingecheckt.

Starten zum Testen (das Projekt kopiert `externals` nicht selbst):

```powershell
dotnet build
New-Item -ItemType Directory -Force bin\Debug\net8.0-windows\externals | Out-Null
Copy-Item externals\*.exe bin\Debug\net8.0-windows\externals\
dotnet run
```

Tests (Fenstergröße auf üblichen Bildschirmen, Lesbarkeit der Farbthemen): `dotnet test tests`

Installer bauen – Ergebnis `setup\YT-MPx-Loader-Setup-<Version>.exe`:

```powershell
powershell -ExecutionPolicy Bypass -File build-installer.ps1
```

Die Version steht nur in `YtMp3Loader.csproj` (und im Fenstertitel in `MainWindow.xaml`).
Assistenten-Grafiken neu erzeugen: `uv run --with pillow python packaging/make_graphics.py`.

## Nachbau mit Claude

Unter [`.claude/skills/ytmp3loader-nachbau`](.claude/skills/ytmp3loader-nachbau/SKILL.md) liegt ein
Claude-Skill mit vollständiger Spezifikation und allen Dateien, mit dem sich das Programm exakt
nachbauen lässt.

## Branch-Namen

Neue Branches nur zweistufig `<präfix>/<name>`, klein geschrieben, z. B. `feat/installer` oder
`fix/dateinamen`. Präfixe: `feat`, `fix`, `docs`, `chore`, `refactor`, `test`, `ci` oder der
Windows-Benutzername. Geprüft wird beim Push durch den Hook `.githooks/pre-push`; einmal je Klon
einschalten mit `tools\git_hooks_einrichten.bat` (oder `git config core.hooksPath .githooks`).
Änderungen kommen über Pull Request nach `main`.

## Lizenz

MIT, siehe [LICENSE](LICENSE). Mitgeliefert werden yt-dlp (Unlicense) und ffmpeg (GPLv3) unter
ihren eigenen Lizenzen; die Texte liegen in `packaging/third-party/`.
