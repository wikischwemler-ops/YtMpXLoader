---
name: ytmp3loader-nachbau
description: Baut die Windows-App „YT MPx Loader“ v2.2.0 (WPF, .NET 8) exakt nach – eine App, die mehrere YouTube-URLs nacheinander per yt-dlp als MP3 (320 kbit/s) oder MP4 (max. 540p) in den Downloads-Ordner lädt, Dateinamen bereinigt und M3U-Playlists für iTunes erstellt, samt Inno-Setup-Installer. Nutze diesen Skill, wenn jemand den YtMp3Loader / YT MPx Loader nachprogrammieren, neu aufsetzen, wiederherstellen, auf einem anderen PC bauen oder als Grundlage für eine neue Version verwenden will. Auslöser: "YtMp3Loader", "YT MPx Loader", "MP3-Loader nachbauen", "yt-dlp WPF App".
---

# YT MPx Loader exakt nachbauen

Sprache: Deutsch.

Ziel ist ein Nachbau, der sich **genau wie das Original v2.2.0** verhält und aussieht.
Nichts verbessern, umbenennen oder aufräumen, solange der Nutzer das nicht ausdrücklich will.

## Inhalt dieses Skills

- `vorlage/` – die Originaldateien 1:1 (Repo `wikischwemler-ops/YtMpXLoader`, Stand v2.2.0):
  `App.xaml`, `App.xaml.cs`, `MainWindow.xaml`, `MainWindow.xaml.cs`, `YtMp3Loader.csproj`,
  `build-installer.ps1`, `README.md`, `LICENSE`, `Assets/YtMp3Loader.ico` und der Installer unter
  `packaging/` (`YtMp3Loader.iss`, `info.txt`, `make_graphics.py`, `wizard-*.bmp`, `third-party/`),
  `docs/images/` (Screenshots für die README).
- `references/spezifikation.md` – jedes Detail in Worten: Farben, Maße, Texte, Abläufe,
  yt-dlp-Argumente, Log-Meldungen, Eigenheiten. Lesen, bevor du etwas abweichend schreibst.

## Vorgehen

1. **Zielordner klären.** Neuer, leerer Ordner (z. B. `D:\workspace\wikischwemler-github\YtMpXLoader`). Nichts überschreiben,
   ohne vorher hinzuschauen und zu fragen.
2. **Voraussetzungen prüfen:**
   - .NET SDK 8 oder neuer: `dotnet --version`
   - Für den Installer: Inno Setup 6 (`ISCC.exe`)
   - `yt-dlp.exe` (https://github.com/yt-dlp/yt-dlp/releases) und `ffmpeg.exe`
     (z. B. „essentials build“ von https://www.gyan.dev/ffmpeg/builds/). Beides lädt der Nutzer selbst
     herunter oder bestätigt den Download ausdrücklich.
3. **Dateien anlegen.** Exakter Nachbau: alle Dateien aus `vorlage/` unverändert in den Zielordner kopieren
   (gleiche Struktur, `Assets/` und `packaging/` als Unterordner). Wer selbst nachprogrammiert, hält sich an
   `references/spezifikation.md` und vergleicht am Ende mit `vorlage/`.
4. **Bauen:**
   ```powershell
   dotnet restore -r win-x64
   dotnet build
   ```
5. **Externe Programme ablegen** – das Projekt kopiert sie nicht automatisch:
   `bin\Debug\net8.0-windows\externals\yt-dlp.exe` und `...\externals\ffmpeg.exe`.
6. **Starten und abnehmen** (siehe Prüfliste unten): `dotnet run`
7. **Installer** (optional): `yt-dlp.exe` und `ffmpeg.exe` in den Ordner `externals\` im Projektordner legen
   (nicht eingecheckt), dann `powershell -ExecutionPolicy Bypass -File build-installer.ps1`
   → `setup\YT-MPx-Loader-Setup-<Version>.exe`. Das Skript liest die Version aus dem csproj,
   baut neu, kopiert die beiden Programme samt Lizenzdateien nach `publish\externals\` und bricht ab,
   wenn eines fehlt. Assistenten-Grafiken neu erzeugen: `uv run --with pillow python packaging/make_graphics.py`.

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
- [ ] Installer zeigt nacheinander: Willkommen (mit Bild links), Lizenz (MIT + Fremdprogramme), Info,
      Zielordner, Startmenü-Ordner, Optionen (Desktop-Symbol, „Mit Windows starten“), Zusammenfassung,
      Abschluss mit „YT MPx Loader starten“. Ordner- und Startmenü-Seite erscheinen auch beim Update.
- [ ] Installation ohne Admin-Rechte, Vorgabe `%LOCALAPPDATA%\Programs\YT MPx Loader`,
      Deinstallationseintrag „YT MPx Loader“ mit Symbol.

## Exaktheit prüfen

Bei einem Kopier-Nachbau müssen die SHA-256-Werte mit dem Original übereinstimmen:

| Datei | SHA-256 |
|---|---|
| App.xaml | fb94c0653bbc8c67ee8befb67b07f4bf5d91105e905312e1f9e4bd555ee0b4f3 |
| App.xaml.cs | 1b6210400831a50ed4fa28e66356d4f990419c2751c2ca2b29884dfc89b25c57 |
| Assets/YtMp3Loader.ico | c7049019cd94ccceb80aeb87150dfac183f892b35cd4f4218723f9b0f0631128 |
| build-installer.ps1 | c9b9f218ec3050062569dd217b8c5cf2a8aa15f5f3b44be9df19b8b04646618a |
| docs/images/download.png | ddf5adb85cc1c87afa0cab1d2dd923ba64666e4effdbcfd5da6ec23e244e761b |
| docs/images/playlist.png | c56a4a835ac0cf8348b546c00a83a60a3e7f404e9dbcaefb1f8ab85049493822 |
| docs/images/schmal.png | 2c39534d7c3fa716bc250d96d9ba93a4463ce841dc82663a34fcb75955a727a4 |
| LICENSE | d0f87d46b9ce430cc8319db0b7d093a53629c35f8738bd1aa4b5d838a80045aa |
| MainWindow.xaml | 951b8ae429f7930040afa77b573d8faab117cdcb91f6eb6114afa3adce44249d |
| MainWindow.xaml.cs | 6365467fc6e01fadb5ea53c9306b071cc87c647cdc44408f2dfb6f161afb874b |
| packaging/info.txt | 48584ac987146855d279d324499b14540dc924defeb67bf22853b316f7632d1c |
| packaging/make_graphics.py | 8d29d9d49ed7d7cbab5dc3a4556a5bf47560290bc12a931ce9f71875f0d3eab7 |
| packaging/third-party/ffmpeg-LICENSE.txt | 8ceb4b9ee5adedde47b31e975c1d90c73ad27b6b165a1dcd80c7c545eb65b903 |
| packaging/third-party/ffmpeg-README.txt | 1c8c50e4df1623673ec236bafe774f3c4ee41a1e6b0cde05e31b7d89b31efa06 |
| packaging/third-party/yt-dlp-LICENSE.txt | 4c149409755870d78258868b5d84bf799125964718411fc1bf80a7d273feb9fe |
| packaging/wizard-large-100.bmp | e911f5f02b514c016540c376ed8be9415b692c8213acb05b3191e1b90d518734 |
| packaging/wizard-large-200.bmp | 36879ce3855a3383f63301e729e729de174071f12d2301fee0ad1293d05ce209 |
| packaging/wizard-small-100.bmp | 7a47c0731baa14cab8d9ec2be5bb9d2c27e51ea1ff017627cb73f5fe346c9c7a |
| packaging/wizard-small-200.bmp | 049cd4c22a6885411d7effb19106d21a0e9c1d2554cd6e171736acfba4d2c537 |
| packaging/YtMp3Loader.iss | bd3e7ce27631bb1ce572f14f17788109ad12969f4592de9c232e5746c93c19f9 |
| README.md | 74ec622ddc998af1953a879878fe0ad7ef057d7363a8c60645c6abe30b258871 |
| YtMp3Loader.csproj | 9eef6ca6882b301db7a155dd4b11d0500f79699a19aff93afae3ddf658a0779c |

```powershell
Get-ChildItem -Recurse -File -Exclude *.exe | Where-Object FullName -notmatch '\\(bin|obj|publish|setup|externals|\.git|\.claude)\\' | Get-FileHash -Algorithm SHA256
```

## Hinweise

- Neue Version gewünscht? Erst exakt nachbauen und abnehmen, dann Änderungen getrennt davon machen.
  Version an zwei Stellen anpassen: `YtMp3Loader.csproj` und Fenstertitel in `MainWindow.xaml`
  (der Installer übernimmt sie aus dem csproj).
- Downloads nur von Inhalten, an denen der Nutzer die Rechte hat oder die frei verfügbar sind.
