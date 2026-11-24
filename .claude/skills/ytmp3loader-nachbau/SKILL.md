---
name: ytmp3loader-nachbau
description: Baut die Windows-App „YT MPx Loader“ v2.2.0 (WPF, .NET 8) exakt nach – eine App, die mehrere YouTube-URLs nacheinander per yt-dlp als MP3 (320 kbit/s) oder MP4 (max. 540p) in den Downloads-Ordner lädt, Dateinamen bereinigt und M3U-Playlists für iTunes erstellt, samt Inno-Setup-Installer. Nutze diesen Skill, wenn jemand den YtMp3Loader / YT MPx Loader nachprogrammieren, neu aufsetzen, wiederherstellen, auf einem anderen PC bauen oder als Grundlage für eine neue Version verwenden will. Auslöser: "YtMp3Loader", "YT MPx Loader", "MP3-Loader nachbauen", "yt-dlp WPF App".
---

# YT MPx Loader exakt nachbauen

Sprache: Deutsch.

Ziel ist ein Nachbau, der sich **genau wie das Original v2.2.0** verhält und aussieht.
Nichts verbessern, umbenennen oder aufräumen, solange der Nutzer das nicht ausdrücklich will.

## Inhalt dieses Skills

- `vorlage/` – die Originaldateien 1:1 (Quelle: `D:\workspace\YtMp3Loader`, Stand v2.2.0):
  `App.xaml`, `App.xaml.cs`, `MainWindow.xaml`, `MainWindow.xaml.cs`, `YtMp3Loader.csproj`,
  `YtMp3Loader.iss`, `build-installer.ps1`, `README.md`, `Assets/YtMp3Loader.ico`.
- `references/spezifikation.md` – jedes Detail in Worten: Farben, Maße, Texte, Abläufe,
  yt-dlp-Argumente, Log-Meldungen, Eigenheiten. Lesen, bevor du etwas abweichend schreibst.

## Vorgehen

1. **Zielordner klären.** Neuer, leerer Ordner (z. B. `D:\workspace\YtMp3Loader`). Nichts überschreiben,
   ohne vorher hinzuschauen und zu fragen.
2. **Voraussetzungen prüfen:**
   - .NET SDK 8 oder neuer: `dotnet --version`
   - Für den Installer: Inno Setup 6 (`ISCC.exe`)
   - `yt-dlp.exe` (https://github.com/yt-dlp/yt-dlp/releases) und `ffmpeg.exe`
     (z. B. „essentials build“ von https://www.gyan.dev/ffmpeg/builds/). Beides lädt der Nutzer selbst
     herunter oder bestätigt den Download ausdrücklich.
3. **Dateien anlegen.** Exakter Nachbau: alle Dateien aus `vorlage/` unverändert in den Zielordner kopieren
   (gleiche Struktur, `Assets/` als Unterordner). Wer selbst nachprogrammiert, hält sich an
   `references/spezifikation.md` und vergleicht am Ende mit `vorlage/`.
4. **Bauen:**
   ```powershell
   dotnet restore -r win-x64
   dotnet build
   ```
5. **Externe Programme ablegen** – das Projekt kopiert sie nicht automatisch:
   `bin\Debug\net8.0-windows\externals\yt-dlp.exe` und `...\externals\ffmpeg.exe`.
6. **Starten und abnehmen** (siehe Prüfliste unten): `dotnet run`
7. **Installer** (optional): `yt-dlp.exe` und `ffmpeg.exe` zusätzlich nach `publish\externals\`,
   dann `powershell -ExecutionPolicy Bypass -File build-installer.ps1` → `setup\setup.exe`.
   Achtung: Das Skript publiziert in `publish\`; `externals` dort vorher anlegen oder nach dem Publish
   hineinkopieren und `ISCC.exe YtMp3Loader.iss` erneut ausführen.

## Prüfliste für die Abnahme

- [ ] Fenstertitel `YT MPx Loader v2.2.0`, dunkles Editor-Design, links Activity-Leiste und „EXPLORER“.
- [ ] Fenster schmaler als 650 px → Seitenleisten verschwinden, Fortschrittsliste rutscht unter das URL-Feld.
- [ ] Schalter links neben „Start“ wechselt die Beschriftung `MP3` ↔ `MP4`.
- [ ] „Start“ ohne URL → Hinweis „Bitte mindestens eine URL eintragen.“
- [ ] Ohne `externals` → Warnung „Fehlende Dateien“ mit dem Pfad.
- [ ] Zwei URLs (eine pro Zeile) → laufen nacheinander, je Zeile Status + Balken, unten Gesamtbalken, Log mit Uhrzeit.
- [ ] MP3 landet in `%USERPROFILE%\Downloads`, Name nur aus `A–Z a–z 0–9 _`, keine `.webm` bleibt übrig.
- [ ] MP4-Modus: Video höchstens 540p, `.mp4`.
- [ ] „Downloads“ öffnet den Ordner oder holt ein schon offenes Explorer-Fenster nach vorn.
- [ ] „Namen prüfen“ bereinigt alle MP3-Namen im Downloads-Ordner.
- [ ] Tab „Playlist“ listet alle MP3s; „iTunes Playlist erstellen“ schreibt `{Name}.m3u` in Downloads.
- [ ] Installer installiert ohne Admin-Rechte nach `%LOCALAPPDATA%\Programs\YT MPx Loader`.

## Exaktheit prüfen

Bei einem Kopier-Nachbau müssen die SHA-256-Werte mit dem Original übereinstimmen:

| Datei | SHA-256 |
|---|---|
| App.xaml | fb94c0653bbc8c67ee8befb67b07f4bf5d91105e905312e1f9e4bd555ee0b4f3 |
| App.xaml.cs | 1b6210400831a50ed4fa28e66356d4f990419c2751c2ca2b29884dfc89b25c57 |
| MainWindow.xaml | 951b8ae429f7930040afa77b573d8faab117cdcb91f6eb6114afa3adce44249d |
| MainWindow.xaml.cs | 6365467fc6e01fadb5ea53c9306b071cc87c647cdc44408f2dfb6f161afb874b |
| YtMp3Loader.csproj | 9eef6ca6882b301db7a155dd4b11d0500f79699a19aff93afae3ddf658a0779c |
| YtMp3Loader.iss | bd045361335eea7b259937ae3ee3bacb244df74c0ea2c26b2e705f1d5bd130b8 |
| build-installer.ps1 | 8d23872580980d76429219f05eca2c284d6979f7969f0b4598344f334d3fa300 |
| README.md | 10990c72abb766031633c9f9600df006e9bad4bd7bd299792e5a199aa05fd6db |
| Assets/YtMp3Loader.ico | c7049019cd94ccceb80aeb87150dfac183f892b35cd4f4218723f9b0f0631128 |

```powershell
Get-FileHash -Algorithm SHA256 *.xaml, *.cs, *.csproj, *.iss, *.ps1, README.md, Assets\*.ico
```

## Hinweise

- Neue Version gewünscht? Erst exakt nachbauen und abnehmen, dann Änderungen getrennt davon machen.
  Version an drei Stellen anpassen: `YtMp3Loader.csproj`, Fenstertitel in `MainWindow.xaml`, `MyAppVersion` in `.iss`.
- Downloads nur von Inhalten, an denen der Nutzer die Rechte hat oder die frei verfügbar sind.
