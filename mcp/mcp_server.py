# /// script
# requires-python = ">=3.10"
# dependencies = ["mcp>=1.10,<2"]
# ///
"""MCP-Server fuer YT MPx Loader: Videos als MP3 oder MP4 laden und Playlists erstellen.

Arbeitet wie das Programm (gleiche Formate, bereinigte Namen, Ordner Downloads) und nutzt dessen yt-dlp und ffmpeg.

Umgebung (alles optional):
  YTMPX_EXTERNALS  Ordner mit yt-dlp.exe und ffmpeg.exe; Standard: Ordner der Installation (aus der Registry), sonst PATH
  YTMPX_DOWNLOADS  Zielordner; Standard: der im Programm gewaehlte Ordner, sonst Downloads des Benutzers
  YTMPX_SETTINGS   Einstellungen des Programms; Standard: %APPDATA%\\YT MPx Loader\\settings.json
Start: uv run --script mcp/mcp_server.py
"""
from __future__ import annotations

import atexit
import json
import os
import re
import shutil
import subprocess
import threading
import time
from pathlib import Path
from typing import Literal
from urllib.parse import urlsplit

from mcp.server.fastmcp import FastMCP
from mcp.types import ToolAnnotations

MAX_URLS = 50
MAX_WARTEN_S = 50
LESEN = ToolAnnotations(readOnlyHint=True)
FORMATE = {
    "mp3": ["-f", "ba/b", "--extract-audio", "--audio-format", "mp3", "--audio-quality", "320K"],
    "mp4": ["-f", "bv*[height<=540][vcodec^=avc1]+ba[acodec^=mp4a]/b[height<=540][vcodec^=avc1][acodec^=mp4a]/bv*[height<=540]+ba/b[height<=540]/b", "--merge-output-format", "mp4"],
}
# Eintrag des Installers, AppId aus packaging/YtMp3Loader.iss
DEINSTALLATION = r"Software\Microsoft\Windows\CurrentVersion\Uninstall\{B4BBA4C1-3D95-4BD1-9A26-4C50A7E4E0D7}_is1"
MAX_HOEHE = 540
UNTERORDNER = {"mp3": "Music", "mp4": "Videos"}  # im Zielordner, wie im Programm
OHNE_FENSTER = getattr(subprocess, "CREATE_NO_WINDOW", 0)

mcp = FastMCP("ytmpxloader", instructions=(
    "Laedt Videos ueber yt-dlp als MP3 (320 kbit/s) oder MP4 (H.264 mit AAC, hoechstens 540p, laeuft auch auf iPhones). herunterladen startet im Hintergrund; "
    "mit download_status verfolgen, bis fertig true ist. Nur Inhalte laden, fuer die der Nutzer die Rechte hat."))


def _downloads() -> Path:
    return Path(os.environ.get("YTMPX_DOWNLOADS") or _gewaehlter_ordner() or Path.home() / "Downloads")


def _gewaehlter_ordner() -> str | None:
    """Zielordner, den der Nutzer im Programm eingestellt hat."""
    datei = os.environ.get("YTMPX_SETTINGS") or Path(os.environ.get("APPDATA", "")) / "YT MPx Loader" / "settings.json"
    try:
        ordner = json.loads(Path(datei).read_text("utf-8-sig")).get("Folder")
    except (OSError, ValueError, AttributeError):
        return None
    return ordner if isinstance(ordner, str) and os.path.isabs(ordner) else None


def _installationsordner() -> Path | None:
    """externals der installierten App; den Ordner kann der Nutzer im Installer frei waehlen."""
    try:
        import winreg
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER, DEINSTALLATION) as k:
            return Path(winreg.QueryValueEx(k, "InstallLocation")[0]) / "externals"
    except (ImportError, OSError):
        return None


def _programm(name: str) -> Path | None:
    ordner = [os.environ.get("YTMPX_EXTERNALS"),
              Path(__file__).resolve().parents[1] / "externals",
              _installationsordner(),
              Path(os.environ.get("LOCALAPPDATA", "")) / "Programs" / "YT MPx Loader" / "externals"]
    for o in ordner:
        for datei in (f"{name}.exe", name):
            if o and (Path(o) / datei).is_file():
                return Path(o) / datei
    gefunden = shutil.which(name)
    return Path(gefunden) if gefunden else None


def _programme() -> tuple[Path, Path]:
    ytdlp, ffmpeg = _programm("yt-dlp"), _programm("ffmpeg")
    if not ytdlp or not ffmpeg:
        fehlt = " und ".join(n for n, p in (("yt-dlp", ytdlp), ("ffmpeg", ffmpeg)) if not p)
        raise RuntimeError(f"{fehlt} nicht gefunden. YT MPx Loader installieren oder YTMPX_EXTERNALS auf den Ordner mit beiden Programmen setzen.")
    return ytdlp, ffmpeg


def _sauber(name: str, ersatz: str) -> str:
    return re.sub(r"[^A-Za-z0-9]+", "_", name).strip("_") or ersatz


def _bereinigen(datei: Path) -> Path:
    """Benennt eine Datei wie das Programm um: nur Buchstaben, Ziffern und _; bei Gleichstand mit _2, _3 …"""
    name = _sauber(datei.stem, "download")
    ziel, nr = datei.with_name(name + datei.suffix.lower()), 2
    while ziel.name.lower() != datei.name.lower() and ziel.exists():
        ziel, nr = datei.with_name(f"{name}_{nr}{datei.suffix.lower()}"), nr + 1
    if ziel.name.lower() == datei.name.lower():
        return datei
    return datei.rename(ziel)


def _mp3s() -> list[Path]:
    """Alle MP3s im Unterordner Music und, von frueher, direkt im Zielordner."""
    return sorted((p for ordner in (_downloads() / UNTERORDNER["mp3"], _downloads()) if ordner.is_dir()
                   for p in ordner.iterdir() if p.is_file() and p.suffix.lower() == ".mp3"), key=lambda p: p.name.lower())


def _info(ffmpeg: Path, datei: Path) -> tuple[int, bool, bool]:
    """Bildhoehe (0 ohne Bild) und ob Bild und Ton schon so vorliegen, wie iPhones sie abspielen: H.264 und AAC."""
    p = subprocess.run([str(ffmpeg), "-hide_banner", "-i", str(datei)], stdin=subprocess.DEVNULL, capture_output=True,
                       encoding="utf-8", errors="replace", creationflags=OHNE_FENSTER)
    bild = re.search(r"Video: (\w+).*?\b\d{2,5}x(\d{2,5})\b", p.stderr)
    ton = re.search(r"Audio: (\w+)", p.stderr)
    return (int(bild[2]) if bild else 0, bool(bild and bild[1] == "h264" and re.search(r" yuv420p\b", bild[0])), not ton or ton[1] == "aac")


class Auftrag:
    """Eine Liste von Adressen, die nacheinander geladen wird."""

    def __init__(self, nr: int, urls: list[str], fmt: str):
        self.nr, self.fmt = nr, fmt
        self.eintraege = [{"url": u, "zustand": "wartet", "prozent": 0.0, "datei": None, "fehler": None} for u in urls]
        self.abbruch = threading.Event()
        self.fertig = threading.Event()
        self.prozess: subprocess.Popen | None = None

    def lauf(self) -> None:
        try:
            for e in self.eintraege:
                if self.abbruch.is_set():
                    e["zustand"] = "abgebrochen"
                    continue
                try:
                    self._laden(e)
                except Exception as fehler:  # ein Fehler darf die uebrigen Downloads nicht aufhalten
                    e.update(zustand="fehler", fehler=str(fehler))
        finally:
            self.fertig.set()

    def _laden(self, e: dict) -> None:
        ytdlp, ffmpeg = _programme()
        ordner = _downloads() / UNTERORDNER[self.fmt]
        ordner.mkdir(parents=True, exist_ok=True)
        vorher = {p.name.lower() for p in ordner.iterdir()}
        befehl = [str(ytdlp), "--ignore-config", "--newline", "--no-playlist", "--restrict-filenames", "--windows-filenames",
                  "--encoding", "utf-8", "--ffmpeg-location", str(ffmpeg), *FORMATE[self.fmt],
                  "--no-simulate", "--no-quiet", "--progress", "--print", "after_move:DATEI=%(filepath)s",
                  "-o", str(ordner / "%(title)s.%(ext)s"), "--", e["url"]]
        e["zustand"] = "laedt"
        code, datei, meldung = self._ytdlp(befehl, e)
        if code and "HTTP Error 403" in meldung and not self.abbruch.is_set():
            # YouTube lehnt einzelne Anfragen ab; mit neu geholten Adressen klappt es meist.
            code, datei, meldung = self._ytdlp(befehl, e)
        if not self.abbruch.is_set() and (code or datei is None or not datei.is_file()):
            e.update(zustand="fehler", fehler=meldung or f"yt-dlp endete mit Code {code} ohne Datei")
            return
        # Eine Datei, die schon vorher da war, gehoert dem Benutzer und bleibt, wie sie ist.
        if self.fmt == "mp4" and not self.abbruch.is_set() and datei.name.lower() not in vorher:
            datei = self._anpassen(ffmpeg, datei, e)
        if self.abbruch.is_set():
            e["zustand"] = "abgebrochen"
        else:
            e.update(zustand="fertig", prozent=100.0, datei=str(_bereinigen(datei)))

    def _ytdlp(self, befehl: list[str], e: dict) -> tuple[int, Path | None, str]:
        datei, meldung = None, ""
        with subprocess.Popen(befehl, stdin=subprocess.DEVNULL, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                              encoding="utf-8", errors="replace", creationflags=OHNE_FENSTER) as p:
            self.prozess = p
            if self.abbruch.is_set():
                p.kill()
            for zeile in p.stdout:
                zeile = zeile.strip()
                if zeile.startswith("DATEI="):
                    datei = Path(zeile[6:])
                elif zeile.startswith("ERROR:"):
                    meldung = zeile[6:].strip()
                elif m := re.search(r"\b(\d{1,3}(?:\.\d+)?)%", zeile):
                    e["prozent"] = max(e["prozent"], min(100.0, float(m[1])))
        self.prozess = None
        return p.returncode, datei, meldung

    def _anpassen(self, ffmpeg: Path, datei: Path, e: dict) -> Path:
        """Sorgt fuer hoechstens 540p und fuer H.264 mit AAC: AV1, VP9 und Opus spielen viele iPhones nicht ab.
        Gewandelt wird nur, was noch nicht passt; YouTube liefert meist schon das Richtige."""
        hoehe, bild_passt, ton_passt = _info(ffmpeg, datei)
        bild_passt = bild_passt and hoehe <= MAX_HOEHE
        if not hoehe or (bild_passt and ton_passt and datei.suffix.lower() == ".mp4"):
            return datei
        e["zustand"] = "wandelt"
        neu = datei.with_name(f"{datei.stem}.neu.mp4")
        bild = ["copy"] if bild_passt else ["libx264", "-vf", f"scale=-2:{min(MAX_HOEHE, hoehe // 2 * 2)}", "-preset", "veryfast", "-crf", "20",
                                            "-pix_fmt", "yuv420p"]
        ton = ["copy"] if ton_passt else ["aac", "-b:a", "192k"]
        with subprocess.Popen([str(ffmpeg), "-v", "error", "-y", "-i", str(datei), "-map", "0:v:0", "-map", "0:a:0?", "-c:v", *bild, "-c:a", *ton,
                               "-movflags", "+faststart", str(neu)], stdin=subprocess.DEVNULL, stdout=subprocess.PIPE,
                              stderr=subprocess.STDOUT, encoding="utf-8", errors="replace", creationflags=OHNE_FENSTER) as p:
            self.prozess = p
            if self.abbruch.is_set():
                p.kill()
            ausgabe = p.stdout.read().strip()
        self.prozess = None
        if p.returncode:
            neu.unlink(missing_ok=True)
            if self.abbruch.is_set():
                return datei
            raise RuntimeError(f"Umwandeln fehlgeschlagen, {datei.name} bleibt unveraendert: {ausgabe[-300:]}")
        datei.unlink()
        ziel = datei.with_suffix(".mp4")
        return neu if ziel.exists() else neu.rename(ziel)

    def stoppen(self) -> None:
        self.abbruch.set()
        if p := self.prozess:
            if os.name == "nt":  # yt-dlp.exe startet sich selbst und ffmpeg als Kindprozesse
                subprocess.run(["taskkill", "/T", "/F", "/PID", str(p.pid)], capture_output=True, creationflags=OHNE_FENSTER)
            else:
                p.kill()

    def bericht(self) -> dict:
        return {"auftrag": self.nr, "format": self.fmt, "fertig": self.fertig.is_set(),
                "eintraege": [dict(e) for e in self.eintraege]}


_auftraege: dict[int, Auftrag] = {}
_sperre = threading.Lock()


@atexit.register
def _aufraeumen() -> None:
    for a in _auftraege.values():
        if not a.fertig.is_set():
            a.stoppen()


def _auftrag(nr: int | None) -> Auftrag:
    if not _auftraege:
        raise ValueError("Es wurde noch kein Download gestartet.")
    nr = max(_auftraege) if nr is None else nr
    if nr not in _auftraege:
        raise ValueError(f"Auftrag {nr} gibt es nicht (vorhanden: {', '.join(map(str, _auftraege))})")
    return _auftraege[nr]


@mcp.tool(annotations=LESEN)
def status() -> dict:
    """Zeigt, ob yt-dlp und ffmpeg gefunden wurden, deren Ordner, den Zielordner und laufende Auftraege."""
    ytdlp, ffmpeg = _programm("yt-dlp"), _programm("ffmpeg")
    version = None
    if ytdlp:
        try:
            version = subprocess.run([str(ytdlp), "--version"], capture_output=True, text=True, timeout=30, stdin=subprocess.DEVNULL,
                                     creationflags=OHNE_FENSTER).stdout.strip() or None
        except (OSError, subprocess.TimeoutExpired):
            pass
    return {"bereit": bool(ytdlp and ffmpeg and version), "yt_dlp": str(ytdlp) if ytdlp else None, "yt_dlp_version": version,
            "ffmpeg": str(ffmpeg) if ffmpeg else None, "downloads": str(_downloads()), "mp3_dateien": len(_mp3s()),
            "laufende_auftraege": [a.nr for a in _auftraege.values() if not a.fertig.is_set()]}


@mcp.tool(annotations=ToolAnnotations(readOnlyHint=False, destructiveHint=False, openWorldHint=True))
def herunterladen(urls: list[str], format: Literal["mp3", "mp4"] = "mp3") -> dict:
    """Laedt eine oder mehrere Adressen nacheinander in den Zielordner: mp3 (320 kbit/s) in dessen Unterordner Music oder mp4 in Videos (H.264 mit AAC, hoechstens 540p, laeuft auch auf iPhones).
    Playlist-Adressen laden nur das einzelne Video. Kehrt sofort zurueck; den Fortschritt liefert download_status."""
    urls = [u.strip() for u in urls if u.strip()]
    if not urls:
        raise ValueError("Mindestens eine Adresse angeben")
    if len(urls) > MAX_URLS:
        raise ValueError(f"Hoechstens {MAX_URLS} Adressen auf einmal")
    for u in urls:
        if urlsplit(u).scheme not in ("http", "https") or not urlsplit(u).netloc:
            raise ValueError(f"Keine Webadresse: {u}")
    _programme()
    with _sperre:
        if laufend := [a.nr for a in _auftraege.values() if not a.fertig.is_set()]:
            raise RuntimeError(f"Auftrag {laufend[0]} laeuft noch. Erst abwarten oder abbrechen.")
        a = Auftrag(len(_auftraege) + 1, urls, format)
        _auftraege[a.nr] = a
    threading.Thread(target=a.lauf, daemon=True).start()
    return a.bericht()


@mcp.tool(annotations=LESEN)
def download_status(auftrag: int | None = None, warten_s: float = 20) -> dict:
    """Fortschritt eines Auftrags (ohne Angabe der letzte): Zustand, Prozent, fertige Datei oder Fehler je Adresse.
    Wartet bis zu warten_s Sekunden (0 bis 50) auf das Ende und kehrt frueher zurueck, wenn alles fertig ist."""
    a = _auftrag(auftrag)
    a.fertig.wait(max(0.0, min(MAX_WARTEN_S, warten_s)))
    return a.bericht()


@mcp.tool(annotations=ToolAnnotations(readOnlyHint=False, destructiveHint=False))
def abbrechen(auftrag: int | None = None) -> dict:
    """Bricht einen laufenden Auftrag ab (ohne Angabe den letzten). Fertige Dateien bleiben."""
    a = _auftrag(auftrag)
    a.stoppen()
    a.fertig.wait(10)
    return a.bericht()


@mcp.tool(annotations=LESEN)
def mp3_liste() -> dict:
    """Alle MP3-Dateien im Zielordner und dessen Unterordner Music mit Groesse in MB und Aenderungszeit."""
    return {"ordner": str(_downloads()), "dateien": [
        {"name": p.name, "mb": round((st := p.stat()).st_size / 1e6, 1),
         "geaendert": time.strftime("%Y-%m-%d %H:%M", time.localtime(st.st_mtime))} for p in _mp3s()]}


@mcp.tool(annotations=ToolAnnotations(readOnlyHint=False, destructiveHint=False, idempotentHint=True))
def namen_pruefen(nur_anzeigen: bool = True) -> dict:
    """Bereinigt die Namen aller MP3-Dateien im Zielordner und dessen Unterordner Music (nur Buchstaben, Ziffern und _), auch solcher, die nicht
    von diesem Programm stammen. nur_anzeigen=true nennt nur die betroffenen Dateien, erst false benennt um."""
    betroffen = [p for p in _mp3s() if _sauber(p.stem, "download").lower() != p.stem.lower()]
    if nur_anzeigen:
        return {"umbenannt": False, "betroffen": [p.name for p in betroffen]}
    return {"umbenannt": True, "dateien": [{"alt": p.name, "neu": _bereinigen(p).name} for p in betroffen]}


@mcp.tool(annotations=ToolAnnotations(readOnlyHint=False, destructiveHint=True, idempotentHint=True))
def playlist_erstellen(name: str = "Downloads", dateien: list[str] | None = None) -> dict:
    """Schreibt eine .m3u-Playlist fuer iTunes in den Zielordner: aus allen MP3s dort und im Unterordner Music oder nur aus den
    angegebenen Dateinamen in dieser Reihenfolge. Eine Playlist mit gleichem Namen wird ersetzt."""
    mp3s = _mp3s()
    # bei gleichem Namen gilt die Datei im Unterordner Music
    vorhanden = {p.name.lower(): p for p in sorted(mp3s, key=lambda p: p.parent != _downloads())}
    if dateien is None:
        titel = mp3s
    else:
        if fehlt := [d for d in dateien if d.lower() not in vorhanden]:
            raise ValueError(f"Nicht im Zielordner: {', '.join(fehlt)}")
        titel = [vorhanden[d.lower()] for d in dateien]
    if not titel:
        raise ValueError("Keine MP3-Dateien im Zielordner")
    ziel = _downloads() / f"{_sauber(name, 'Downloads')}.m3u"
    zeilen = ["#EXTM3U"] + [z for t in titel for z in (f"#EXTINF:-1,{t.stem}", str(t.relative_to(_downloads())))]
    # wie das Programm: UTF-8 mit BOM und Windows-Zeilenenden
    ziel.write_text("\n".join(zeilen) + "\n", encoding="utf-8-sig", newline="\r\n")
    return {"playlist": str(ziel), "titel": len(titel)}


if __name__ == "__main__":
    mcp.run()
