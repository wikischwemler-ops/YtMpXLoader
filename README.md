# YT MPx Loader

Windows-Programm, das mehrere Videos nacheinander mit [yt-dlp](https://github.com/yt-dlp/yt-dlp) lädt, als MP3 (320 kbit/s) oder MP4 (höchstens 540p). Die Dateien landen mit bereinigten Namen im Ordner `Downloads`; aus den MP3s erstellt es auf Wunsch eine Playlist für iTunes.

![YT MPx Loader: Download mit Fortschritt je Eintrag](docs/images/download.png)

![YT MPx Loader: Playlist aus allen MP3s](docs/images/playlist.png)

*Bilder mit Demo-Daten.*

## Kurz gesagt

- Eine URL pro Zeile einfügen, MP3 oder MP4 wählen, **Start**
- Fortschritt je Eintrag und gesamt, dazu ein Protokoll
- Playlist-Datei (`.m3u`) aus allen MP3s
- yt-dlp und ffmpeg werden mitinstalliert

Bitte nur Inhalte herunterladen, für die du die Rechte hast.

## Installation

`YT-MPx-Loader-Setup-<Version>.exe` aus den [Releases](https://github.com/wikischwemler-ops/YtMpXLoader/releases) laden und starten, ohne Administratorrechte.

## KI-Anbindung (MCP)

Mit [`mcp/mcp_server.py`](mcp/mcp_server.py) kann ein KI-Programm Videos laden und Playlists erstellen. Nötig sind die installierte App und [uv](https://docs.astral.sh/uv/). Eintrag für die MCP-Konfiguration (Pfad anpassen):

```json
{"mcpServers": {"ytmpxloader": {"command": "uv", "args": ["run", "--script", "D:\\Pfad\\zu\\YtMpXLoader\\mcp\\mcp_server.py"]}}}
```

Einträge für einzelne KI-Programme, Bauen und Nachbau: [Handbuch](https://github.com/wikischwemler-ops/YtMpXLoader/blob/main/docs/handbuch.md). Lizenz: [MIT](LICENSE).
