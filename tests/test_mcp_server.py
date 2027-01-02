"""Tests des MCP-Servers mit echtem yt-dlp und ffmpeg. Die Videos kommen von einem Webserver auf diesem Rechner.

    uv run --with pytest --with "mcp>=1.10,<2" --with yt-dlp pytest tests      (ffmpeg muss im PATH liegen)
"""
import asyncio
import functools
import http.server
import json
import os
import shutil
import subprocess
import sys
import threading
import time
from pathlib import Path

import pytest
from mcp import ClientSession, StdioServerParameters
from mcp.client.stdio import stdio_client

SERVER = Path(__file__).resolve().parents[1] / "mcp" / "mcp_server.py"
sys.path.insert(0, str(SERVER.parent))
import mcp_server as srv  # noqa: E402

braucht_programme = pytest.mark.skipif(not (shutil.which("yt-dlp") and shutil.which("ffmpeg")), reason="yt-dlp oder ffmpeg fehlt")


@pytest.fixture(autouse=True)
def ordner(tmp_path, monkeypatch):
    ziel = tmp_path / "Meine Downloads"
    ziel.mkdir()
    monkeypatch.setenv("YTMPX_DOWNLOADS", str(ziel))
    srv._auftraege.clear()
    return ziel


@pytest.fixture(scope="module")
def web(tmp_path_factory):
    """Webserver mit einem kurzen Testvideo; /langsam.mp4 liefert nur tröpfchenweise."""
    quelle = tmp_path_factory.mktemp("web")
    subprocess.run(["ffmpeg", "-v", "error", "-f", "lavfi", "-i", "testsrc=size=320x240:rate=10", "-f", "lavfi", "-i", "sine=440",
                    "-t", "2", "-pix_fmt", "yuv420p", str(quelle / "Mein Test-Video.mp4")], check=True)
    subprocess.run(["ffmpeg", "-v", "error", "-f", "lavfi", "-i", "testsrc=size=1280x720:rate=10", "-f", "lavfi", "-i", "sine=440",
                    "-t", "2", "-pix_fmt", "yuv420p", str(quelle / "gross.mp4")], check=True)
    subprocess.run(["ffmpeg", "-v", "error", "-f", "lavfi", "-i", "testsrc=size=320x240:rate=10", "-f", "lavfi", "-i", "sine=440",
                    "-t", "2", "-c:v", "libvpx-vp9", "-pix_fmt", "yuv420p", "-c:a", "libopus", str(quelle / "vp9.webm")], check=True)

    class Antwort(http.server.SimpleHTTPRequestHandler):
        def log_message(self, *a):
            pass

        def do_GET(self):
            if self.path != "/langsam.mp4":
                return super().do_GET()
            self.send_response(200)
            self.send_header("Content-Type", "video/mp4")
            self.send_header("Content-Length", "100000000")
            self.end_headers()
            try:
                while True:
                    self.wfile.write(b"\0" * 1000)
                    time.sleep(0.05)
            except OSError:
                pass

    s = http.server.ThreadingHTTPServer(("127.0.0.1", 0), functools.partial(Antwort, directory=str(quelle)))
    s.daemon_threads = True
    threading.Thread(target=s.serve_forever, daemon=True).start()
    yield f"http://127.0.0.1:{s.server_port}"
    s.shutdown()


def test_zielordner_aus_dem_programm(tmp_path, monkeypatch, ordner):
    """YTMPX_DOWNLOADS geht vor, dann der im Programm gewaehlte Ordner, dann Downloads."""
    datei = tmp_path / "settings.json"
    monkeypatch.setenv("YTMPX_SETTINGS", str(datei))
    datei.write_text(json.dumps({"Mode": "light", "Folder": str(tmp_path / "Müsik")}), "utf-8")
    assert srv._downloads() == ordner
    monkeypatch.delenv("YTMPX_DOWNLOADS")
    assert srv._downloads() == tmp_path / "Müsik"
    for inhalt in ('{"Mode": "light", "Folder": null}', '{"Folder": "relativ"}', "kaputt", "[]"):
        datei.write_text(inhalt, "utf-8")
        assert srv._downloads() == Path.home() / "Downloads"


def codecs(datei: str) -> str:
    return subprocess.run(["ffmpeg", "-hide_banner", "-i", datei], capture_output=True, text=True).stderr


@braucht_programme
def test_mp3_und_fehler(web, ordner):
    a = srv.herunterladen([f"{web}/fehlt.mp4", f"{web}/Mein%20Test-Video.mp4"])
    assert a["fertig"] is False
    e = srv.download_status(warten_s=50)
    assert e["fertig"]
    kaputt, gut = e["eintraege"]
    assert kaputt["zustand"] == "fehler" and "404" in kaputt["fehler"]
    assert gut["zustand"] == "fertig" and gut["prozent"] == 100
    datei = Path(gut["datei"])
    assert datei == ordner / "Musik" / "Mein_Test_Video.mp3"
    assert "Audio: mp3" in codecs(str(datei)) and "320 kb/s" in codecs(str(datei))
    assert [p.name for p in datei.parent.iterdir()] == ["Mein_Test_Video.mp3"] and [p.name for p in ordner.iterdir()] == ["Musik"]


@braucht_programme
def test_mp4_ueberschreibt_nichts(web, ordner):
    ordner = ordner / "Videos"
    ordner.mkdir()
    (ordner / "Mein_Test_Video.mp4").write_bytes(b"alt")
    srv.herunterladen([f"{web}/Mein%20Test-Video.mp4"], "mp4")
    e = srv.download_status(warten_s=50)["eintraege"][0]
    assert Path(e["datei"]).name == "Mein_Test_Video_2.mp4" and "Video: h264" in codecs(e["datei"])
    assert (ordner / "Mein_Test_Video.mp4").read_bytes() == b"alt"


@braucht_programme
def test_abbrechen(web):
    srv.herunterladen([f"{web}/langsam.mp4", f"{web}/Mein%20Test-Video.mp4"], "mp4")
    with pytest.raises(RuntimeError, match="laeuft noch"):
        srv.herunterladen([f"{web}/Mein%20Test-Video.mp4"])
    time.sleep(3)
    e = srv.abbrechen()
    assert e["fertig"] and [x["zustand"] for x in e["eintraege"]] == ["abgebrochen", "abgebrochen"]


def test_nur_webadressen(monkeypatch):
    for u in ("--exec=calc", "file:///C:/Windows/win.ini", "video", "https://"):
        with pytest.raises(ValueError):
            srv.herunterladen([u])
    with pytest.raises(ValueError):
        srv.herunterladen([" "])
    with pytest.raises(ValueError):
        srv.download_status()


def test_fehlende_programme(monkeypatch, tmp_path):
    monkeypatch.setenv("PATH", str(tmp_path))
    monkeypatch.setenv("LOCALAPPDATA", str(tmp_path))
    monkeypatch.delenv("YTMPX_EXTERNALS", raising=False)
    monkeypatch.setattr(srv, "DEINSTALLATION", r"Software\YtMpXLoader-gibt-es-nicht")
    assert srv.status()["bereit"] is False
    with pytest.raises(RuntimeError, match="yt-dlp und ffmpeg"):
        srv.herunterladen(["https://example.com/v"])
    # Ordner der Installation
    ext = tmp_path / "Programs" / "YT MPx Loader" / "externals"
    ext.mkdir(parents=True)
    for n in ("yt-dlp.exe", "ffmpeg.exe"):
        (ext / n).touch()
    assert srv._programme() == (ext / "yt-dlp.exe", ext / "ffmpeg.exe")


def test_namen_und_playlist(ordner):
    for n in ("Lied Ä 1.mp3", "a_b.mp3", "a b.mp3", "Notiz.txt"):
        (ordner / n).write_bytes(b"x")
    assert srv.namen_pruefen()["betroffen"] == ["a b.mp3", "Lied Ä 1.mp3"]
    assert (ordner / "a b.mp3").exists()
    assert {d["alt"]: d["neu"] for d in srv.namen_pruefen(False)["dateien"]} == {"a b.mp3": "a_b_2.mp3", "Lied Ä 1.mp3": "Lied_1.mp3"}
    assert srv.namen_pruefen()["betroffen"] == []
    assert [d["name"] for d in srv.mp3_liste()["dateien"]] == ["a_b.mp3", "a_b_2.mp3", "Lied_1.mp3"]

    p = srv.playlist_erstellen("Mein Mix")
    assert p["titel"] == 3
    assert (ordner / "Mein_Mix.m3u").read_bytes().startswith(b"\xef\xbb\xbf#EXTM3U\r\n#EXTINF:-1,a_b\r\na_b.mp3\r\n")
    srv.playlist_erstellen("../../x", ["Lied_1.mp3", "a_b.mp3"])
    assert (ordner / "x.m3u").read_text("utf-8-sig").splitlines()[2::2] == ["Lied_1.mp3", "a_b.mp3"]
    with pytest.raises(ValueError):
        srv.playlist_erstellen("y", ["fehlt.mp3"])


def test_playlist_mit_unterordner(ordner):
    """Neue MP3s liegen in Musik, aeltere direkt im Zielordner: Beide zaehlen, die Playlist nennt den Weg."""
    (ordner / "Musik").mkdir()
    for n in ("alt.mp3", "doppelt.mp3", "Musik/doppelt.mp3", "Musik/neu.mp3"):
        (ordner / n).write_bytes(b"x")
    neu, doppelt = os.path.join("Musik", "neu.mp3"), os.path.join("Musik", "doppelt.mp3")
    srv.playlist_erstellen("alle")
    assert (ordner / "alle.m3u").read_text("utf-8-sig").splitlines()[2::2] == ["alt.mp3", doppelt, "doppelt.mp3", neu]
    srv.playlist_erstellen("wahl", ["neu.mp3", "doppelt.mp3"])
    assert (ordner / "wahl.m3u").read_text("utf-8-sig").splitlines()[2::2] == [neu, doppelt]


def test_ueber_mcp(ordner):
    async def lauf():
        start = StdioServerParameters(command=sys.executable, args=[str(SERVER)], env=dict(os.environ))
        async with stdio_client(start) as (r, w), ClientSession(r, w) as s:
            await s.initialize()
            namen = {t.name for t in (await s.list_tools()).tools}
            assert namen == {"status", "herunterladen", "download_status", "abbrechen", "mp3_liste", "namen_pruefen", "playlist_erstellen"}
            st = await s.call_tool("status", {})
            assert json.loads(st.content[0].text)["downloads"] == str(ordner)
            assert (await s.call_tool("herunterladen", {"urls": ["file:///etc/passwd"]})).isError
            assert (await s.call_tool("herunterladen", {"urls": ["https://example.com"], "format": "exe"})).isError
    asyncio.run(lauf())


@pytest.mark.skipif(os.name != "nt", reason="nur Windows")
def test_findet_app_in_eigenem_ordner(monkeypatch, tmp_path):
    """Der Installer erlaubt jeden Ordner, z. B. C:\\tools; der Ort steht in der Registry."""
    import winreg
    schluessel = r"Software\YtMpXLoader-Test"
    ext = tmp_path / "externals"
    ext.mkdir()
    for n in ("yt-dlp.exe", "ffmpeg.exe"):
        (ext / n).touch()
    monkeypatch.delenv("YTMPX_EXTERNALS", raising=False)
    monkeypatch.setattr(srv, "DEINSTALLATION", schluessel)
    with winreg.CreateKey(winreg.HKEY_CURRENT_USER, schluessel) as k:
        winreg.SetValueEx(k, "InstallLocation", 0, winreg.REG_SZ, str(tmp_path) + "\\")
    try:
        assert srv._programme() == (ext / "yt-dlp.exe", ext / "ffmpeg.exe")
    finally:
        winreg.DeleteKey(winreg.HKEY_CURRENT_USER, schluessel)
    assert srv._installationsordner() is None


@braucht_programme
def test_mp4_hoechstens_540p(web, ordner):
    """Ein direkter Link bietet nur eine Groesse an: Die Grenze gilt trotzdem."""
    srv.herunterladen([f"{web}/gross.mp4", f"{web}/Mein%20Test-Video.mp4"], "mp4")
    gross, klein = srv.download_status(warten_s=50)["eintraege"]
    assert gross["zustand"] == klein["zustand"] == "fertig", (gross, klein)
    assert " 960x540" in codecs(gross["datei"]) and "Audio: aac" in codecs(gross["datei"])
    assert " 320x240" in codecs(klein["datei"])
    assert sorted(p.name for p in (ordner / "Videos").iterdir()) == ["Mein_Test_Video.mp4", "gross.mp4"]


@braucht_programme
def test_mp4_laeuft_auf_iphones(web, ordner):
    """VP9 mit Opus wird zu H.264 mit AAC."""
    srv.herunterladen([f"{web}/vp9.webm"], "mp4")
    e = srv.download_status(warten_s=50)["eintraege"][0]
    assert e["zustand"] == "fertig" and e["datei"].endswith("vp9.mp4"), e
    assert "Video: h264" in codecs(e["datei"]) and "Audio: aac" in codecs(e["datei"]) and " 320x240" in codecs(e["datei"])
    assert [p.name for p in (ordner / "Videos").iterdir()] == ["vp9.mp4"]


@braucht_programme
def test_vorhandene_datei_bleibt(web, ordner):
    """Liegt eine Datei mit dem Namen schon da, wird sie nicht umgewandelt."""
    ordner = ordner / "Videos"
    ordner.mkdir()
    subprocess.run(["ffmpeg", "-v", "error", "-f", "lavfi", "-i", "testsrc=size=1280x720:rate=10", "-t", "1", str(ordner / "gross.mp4")], check=True)
    vorher = (ordner / "gross.mp4").read_bytes()
    srv.herunterladen([f"{web}/gross.mp4"], "mp4")
    srv.download_status(warten_s=50)
    assert (ordner / "gross.mp4").read_bytes() == vorher


def test_zweiter_versuch_bei_403(ordner, monkeypatch):
    rufe = []

    def ytdlp(self, befehl, e):
        rufe.append(1)
        if len(rufe) == 1:
            return 1, None, "unable to download video data: HTTP Error 403: Forbidden"
        datei = ordner / "lied.mp3"
        datei.write_bytes(b"x")
        return 0, datei, ""

    monkeypatch.setattr(srv, "_programme", lambda: (Path("yt-dlp"), Path("ffmpeg")))
    monkeypatch.setattr(srv.Auftrag, "_ytdlp", ytdlp)
    srv.herunterladen(["https://example.org/x"])
    assert srv.download_status(warten_s=10)["eintraege"][0]["zustand"] == "fertig" and len(rufe) == 2
