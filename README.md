# YT MPx Loader

Windows program that downloads several videos one after another with [yt-dlp](https://github.com/yt-dlp/yt-dlp), as MP3 (320 kbit/s) or MP4 (540p at most). The files land in the `Downloads` folder or one of your choice, with cleaned-up names; on request it turns the MP3s into a playlist for iTunes.

![YT MPx Loader: download with progress per entry](docs/images/download.png)

![YT MPx Loader: playlist made from all MP3s](docs/images/playlist.png)

*Pictures with demo data.*

## Key points

- Paste one link per line, choose MP3 or MP4, press **Download**
- MP4 files play on the PC and on iPhones (H.264 with AAC)
- Choose the folder for the downloads; music and videos go to separate subfolders
- Progress per entry and in total
- Zoom from 75 to 150 %, set in the menu
- Offers new versions at startup
- Playlist file (`.m3u`) made from all MP3s
- Seventeen colour themes, each light and dark
- yt-dlp and ffmpeg are installed along with it

Please download only content you have the rights to.

## Install

Download `YT-MPx-Loader-Setup-<version>.exe` from the [releases](https://github.com/wikischwemler-ops/YtMpXLoader/releases) and run it, no administrator rights needed.

## AI connection (MCP)

With [`mcp/mcp_server.py`](mcp/mcp_server.py) an AI program can download videos and create playlists. It needs the installed app and [uv](https://docs.astral.sh/uv/). Entry for the MCP configuration (adjust the path):

```json
{"mcpServers": {"ytmpxloader": {"command": "uv", "args": ["run", "--script", "D:\\path\\to\\YtMpXLoader\\mcp\\mcp_server.py"]}}}
```

Entries for individual AI programs, building and rebuilding: [manual](https://github.com/wikischwemler-ops/YtMpXLoader/blob/main/docs/manual.md). License: [MIT](LICENSE).
