Erster MCP-Server für YT MPx Loader: KI-Programme können MP3/MP4 laden, den Fortschritt abfragen, Namen prüfen und Playlists erstellen. Er nutzt die Programme der installierten App.

1. uv installieren: `winget install astral-sh.uv`
2. `YtMpXLoader-MCP-1.0.0.zip` entpacken und eintragen (Pfad anpassen).

Der Server läuft mit jedem KI-Programm, das MCP über stdio unterstützt. Die meisten nehmen diesen Eintrag in ihrer MCP-Konfiguration:

```json
{"mcpServers": {"ytmpxloader": {"command": "uv", "args": ["run", "--script", "C:\\Tools\\YtMpXLoader-MCP\\mcp\\mcp_server.py"]}}}
```

| Programm | Wo eintragen |
|---|---|
| Claude Desktop | Einstellungen, Entwickler, Konfiguration bearbeiten |
| Gemini CLI | `%USERPROFILE%\.gemini\settings.json` |
| GitHub Copilot | `%USERPROFILE%\.copilot\mcp-config.json`, im Eintrag zusätzlich `"type": "stdio", "tools": ["*"]` |
| ChatGPT, Codex | `codex mcp add ytmpxloader -- uv run --script C:\Tools\YtMpXLoader-MCP\mcp\mcp_server.py` |
| Claude Code | `claude mcp add --scope user ytmpxloader -- uv run --script C:\Tools\YtMpXLoader-MCP\mcp\mcp_server.py` |

Andere Programme: dort einen MCP-Server vom Typ „stdio“ mit demselben Befehl anlegen.

Unter Windows mit YouTube getestet (MP3 und MP4).
