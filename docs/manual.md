# YT MPx Loader

Full manual. Short version: [README.md](../README.md)

Windows program (WPF, .NET 8) that downloads several videos one after another with
[yt-dlp](https://github.com/yt-dlp/yt-dlp) – as **MP3** (320 kbit/s) or
**MP4** (540p at most) – and puts them into the user's `Downloads` folder or another folder of your choice,
music in the subfolder `Music` and videos in `Videos`.

![Download view: four URLs, two finished, one downloading](images/download.png)
*Downloads: links on the left, progress on the right, the total in the status bar.*

![Playlist view with five MP3 files](images/playlist.png)
*Playlist: all MP3s in the download folder, turned into an `.m3u` playlist for iTunes.*

![The same view in the dark mode](images/dunkel.png)
*Dark mode, colour theme Petrol.*

In a narrow window (below 650 px) the progress moves below the links.

All pictures with demo data.

## Functions

- Paste several links at once (one per line), they are downloaded one after another
- Switch **MP3 / MP4** in the toolbar
- MP4 plays on the PC and on iPhones: always H.264 with AAC, 540p at most. What a source offers only in another form is converted after the download
- Progress per entry and in total; if a download fails, the reason stands below the entry
- File names are cleaned up (only letters, digits and `_`), temporary `.webm` files deleted
- **Save to: Change…** picks another folder for the downloads; the choice is saved and the MCP server uses it too. **Open** shows the folder in Explorer
- MP3 files go to the subfolder `Music`, MP4 files to `Videos`; files that are already in the folder stay where they are
- Tab **Playlist**: create an `.m3u` file for iTunes from all MP3s in the download folder and its subfolder `Music`; **Clean up names** tidies the names of these MP3s
- New versions are offered at startup, downloaded from GitHub and checked against their checksum

## Menu

| Menu | Entries |
|---|---|
| File | Download (`Ctrl+Enter`), Clear links, Open folder (`Ctrl+O`), Change folder, Exit |
| Tools | Create playlist, Clean up MP3 names, Refresh MP3 list (`F5`) |
| View | Downloads, Playlist, Log (`Ctrl+1` to `Ctrl+3`), Zoom 75 to 150 % (`Ctrl` with `+`, `-`, `0`) or fitted to the display |
| Design | Light (default), dark or like Windows, plus seventeen colour themes (`F12`: next one) |
| Help | Manual (`F1`), Check for updates, Check at startup, About |

Zoom is 100 % at first. Zoom, design and folder are saved. The tab **Log** shows every step with its time. The window opens fully visible on every screen.

Please download only content you have the rights to.

## Installation

Download the installer `YT-MPx-Loader-Setup-<version>.exe` from the
[releases](https://github.com/wikischwemler-ops/YtMpXLoader/releases) and run it.

- No administrator rights needed, default folder `%LOCALAPPDATA%\Programs\YT MPx Loader`
- The wizard shows license, info, an animated "How it works" page, target folder, Start menu folder and the options
  desktop symbol and "start with Windows" – also during an update
- `yt-dlp.exe` and `ffmpeg.exe` are installed along with it in the subfolder `externals`
- Uninstall through "Apps" in the Windows settings or the Start menu

## AI connection (MCP)

With the MCP server [`mcp/mcp_server.py`](../mcp/mcp_server.py) an AI program can download videos and
create playlists, e.g. "Download these three links as MP3 and make a playlist from them". It uses yt-dlp and ffmpeg of the
installed app, the window does not have to be open.

1. Install YT MPx Loader (see above) and [uv](https://docs.astral.sh/uv/): `winget install astral-sh.uv`.
2. Register the server (adjust the path).

   The server runs with every AI program that supports MCP over stdio. Most of them take this entry in their MCP configuration:

   ```json
   {"mcpServers": {"ytmpxloader": {"command": "uv", "args": ["run", "--script", "D:\\path\\to\\YtMpXLoader\\mcp\\mcp_server.py"]}}}
   ```

   | Program | Where to enter it |
   |---|---|
   | Claude Desktop | Settings, Developer, Edit config |
   | Gemini CLI | `%USERPROFILE%\.gemini\settings.json` |
   | GitHub Copilot | `%USERPROFILE%\.copilot\mcp-config.json`, with `"type": "stdio", "tools": ["*"]` added to the entry |
   | ChatGPT, Codex | `codex mcp add ytmpxloader -- uv run --script D:\path\to\YtMpXLoader\mcp\mcp_server.py` |
   | Claude Code | `claude mcp add --scope user ytmpxloader -- uv run --script D:\path\to\YtMpXLoader\mcp\mcp_server.py` |

   Other programs: add an MCP server of type "stdio" with the same command there.

   Claude Code recognizes it in the repo folder by itself through `.mcp.json`.

| Tool | What it does |
|---|---|
| `status` | shows whether yt-dlp and ffmpeg were found, and the target folder |
| `herunterladen` | downloads one or more addresses as `mp3` or `mp4`, in the background |
| `download_status` | progress, finished files and errors |
| `abbrechen` | cancels the running job |
| `mp3_liste` | MP3 files in the download folder and its subfolder `Music` |
| `namen_pruefen` | shows untidy MP3 names and renames them on request |
| `playlist_erstellen` | `.m3u` from all or selected MP3s |

Another place for the programs or the downloads: environment variables `YTMPX_EXTERNALS` and `YTMPX_DOWNLOADS` (the window uses the target folder too).

Tests: `uv run --with pytest --with "mcp>=1.10,<2" --with yt-dlp pytest tests` (ffmpeg in the PATH).

## Build it yourself

You need the .NET SDK 8 or newer, and [Inno Setup 6](https://jrsoftware.org/isinfo.php) for the installer.

Put `yt-dlp.exe` ([releases](https://github.com/yt-dlp/yt-dlp/releases)) and `ffmpeg.exe`
(e.g. "essentials build" from [gyan.dev](https://www.gyan.dev/ffmpeg/builds/)) into the folder
`externals\` in the project folder. The folder is not checked in.

Start for testing (the project does not copy `externals` itself):

```powershell
dotnet build
New-Item -ItemType Directory -Force bin\Debug\net8.0-windows\externals | Out-Null
Copy-Item externals\*.exe bin\Debug\net8.0-windows\externals\
dotnet run
```

Tests (window size on common screens, readability of the colour themes): `dotnet test tests`

Build the installer – result `setup\YT-MPx-Loader-Setup-<version>.exe`:

```powershell
powershell -ExecutionPolicy Bypass -File build-installer.ps1
```

The version is in `YtMp3Loader.csproj` (and as a fallback in `packaging/YtMp3Loader.iss`).
Create the wizard graphics and the pictures of the animated page again: `uv run --with pillow python packaging/make_graphics.py`.

## Rebuilding with Claude

[`.claude/skills/ytmp3loader-nachbau`](../.claude/skills/ytmp3loader-nachbau/SKILL.md) holds a
Claude skill with a complete specification and all files, with which the program can be rebuilt
exactly.

## Branch names

New branches have exactly two levels, `<prefix>/<name>`, in lower case, e.g. `feat/installer` or
`fix/dateinamen`. Prefixes: `feat`, `fix`, `docs`, `chore`, `refactor`, `test`, `ci` or the
Windows user name. The hook `.githooks/pre-push` checks this on push; switch it on once per clone
with `tools\git_hooks_einrichten.bat` (or `git config core.hooksPath .githooks`).
Changes come to `main` by pull request.

## License

MIT, see [LICENSE](../LICENSE). yt-dlp (Unlicense) and ffmpeg (GPLv3) are included under
their own licenses; the texts are in `packaging/third-party/`.
