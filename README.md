# YT MPx Loader (WPF)

Dieses Projekt startet `yt-dlp.exe` (extern) und nutzt `ffmpeg.exe` für die MP3-Konvertierung. Das UI erlaubt mehrere URLs einzufügen und startet die sequentielle Verarbeitung mit einzelner und globaler Fortschrittsanzeige.

Wichtig: Lege `yt-dlp.exe` und `ffmpeg.exe` in den Ordner `externals` neben der ausführbaren Anwendung (z.B. `bin/Debug/net8.0-windows/externals`).

Build & Run (falls `dotnet` installiert):

```powershell
dotnet build
dotnet run --project YtMp3Loader\YtMp3Loader.csproj
```
