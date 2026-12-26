Erster MCP-Server für YT MPx Loader: Claude und andere KI-Programme können MP3/MP4 laden, den Fortschritt abfragen, Namen prüfen und Playlists erstellen. Er nutzt die Programme der installierten App.

1. uv installieren: `winget install astral-sh.uv`
2. `YtMpXLoader-MCP-1.0.0.zip` entpacken und eintragen (Pfad anpassen):

```
claude mcp add --scope user ytmpxloader -- uv run --script C:\Tools\YtMpXLoader-MCP\mcp\mcp_server.py
```

Mit einem örtlichen Webserver getestet, noch nicht mit YouTube selbst.
