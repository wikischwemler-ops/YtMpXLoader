"""Erzeugt die Assistenten-Grafiken für den Installer von YT MPx Loader.

Grundlage ist das echte Programmsymbol Assets/YtMp3Loader.ico (Türkis/Cyan auf Schwarz).

Aufruf (im Repo-Ordner):  uv run --with pillow python packaging/make_graphics.py
Ergebnis: packaging/wizard-large-100.bmp, -200.bmp (164x314 / 328x628)
          packaging/wizard-small-100.bmp, -200.bmp (55x55 / 110x110)
          packaging/howto/frame-000.bmp bis -039.bmp (animierte Seite, nicht eingecheckt)
"""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parent.parent
PACKAGING = ROOT / "packaging"
ICON = ROOT / "Assets" / "YtMp3Loader.ico"

BG_TOP = (16, 30, 32)
BG_BOTTOM = (4, 8, 9)
TEAL = (0, 139, 139)
CYAN = (0, 255, 255)
TEXT = (230, 245, 245)
MUTED = (120, 170, 170)


def gradient(size, top, bottom):
    w, h = size
    img = Image.new("RGB", size, top)
    d = ImageDraw.Draw(img)
    for y in range(h):
        t = y / max(1, h - 1)
        d.line([(0, y), (w, y)], fill=tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(3)))
    return img


def icon(size):
    im = Image.open(ICON)
    im.size = max(im.info.get("sizes", {im.size}))
    im.load()
    return im.convert("RGBA").resize((size, size), Image.LANCZOS)


def font(size, bold=True):
    for name in ("segoeuib.ttf" if bold else "segoeui.ttf", "arialbd.ttf" if bold else "arial.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            continue
    return ImageFont.load_default()


def wave(d, w, y, amp, scale, col):
    """Schmale Klangwelle als Zierlinie im unteren Bereich."""
    import math
    pts = [(x, y + amp * math.sin(x / (9 * scale)) * math.sin(x / (37 * scale))) for x in range(0, w + 1)]
    d.line(pts, fill=col, width=max(1, scale))


def wizard_large(scale):
    w, h = 164 * scale, 314 * scale
    img = gradient((w, h), BG_TOP, BG_BOTTOM)
    d = ImageDraw.Draw(img)
    for k, col in enumerate(((0, 70, 70), (0, 100, 100), (0, 55, 60))):
        wave(d, w, int(h * (0.86 + k * 0.035)), (6 - k) * scale, scale, col)

    ic = icon(110 * scale)
    glow = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    gx, gy = (w - ic.width) // 2, 34 * scale
    ImageDraw.Draw(glow).ellipse([gx + 6 * scale, gy + 6 * scale, gx + ic.width - 6 * scale, gy + ic.height - 6 * scale],
                                 fill=TEAL + (150,))
    glow = glow.filter(ImageFilter.GaussianBlur(14 * scale))
    img = Image.alpha_composite(img.convert("RGBA"), glow)
    img.alpha_composite(ic, (gx, gy))
    img = img.convert("RGB")
    d = ImageDraw.Draw(img)

    f = font(20 * scale)
    for i, (line, col) in enumerate((("YT MPx", TEXT), ("Loader", CYAN))):
        tw = d.textlength(line, font=f)
        d.text(((w - tw) / 2, (156 + i * 24) * scale), line, font=f, fill=col)
    f2 = font(11 * scale, bold=False)
    for i, line in enumerate(("MP3 and MP4", "for PC and iPhone")):
        tw = d.textlength(line, font=f2)
        d.text(((w - tw) / 2, (214 + i * 16) * scale), line, font=f2, fill=MUTED)
    return img


def wizard_small(scale):
    size = 55 * scale
    img = Image.new("RGB", (size, size), (255, 255, 255))
    ic = icon(size - 4 * scale)
    img.paste(ic, (2 * scale, 2 * scale), ic)
    return img


def howto():
    """Vier Schritte mit je 10 Bildern: Links, Format und Ordner, Download, Playlist."""
    out = PACKAGING / "howto"
    out.mkdir(parents=True, exist_ok=True)
    ink, soft, line, accent = (22, 36, 40), (88, 106, 110), (200, 212, 214), (0, 121, 107)
    cap, ui, strong = font(27), font(21, bold=False), font(21)
    captions = ["1  Paste links, one per line", "2  Choose MP3 or MP4, and the folder",
                "3  Press Download and watch the progress", "4  Turn the MP3s into a playlist"]
    links = [f"https://www.youtube.com/watch?v=Demo000000{n}" for n in (1, 2, 3)]
    songs = ["Demo_Song_One.mp3", "Demo_Song_Two.mp3", "Evening_Light_Live_Session.mp3", "Synthwave_Mix_2026.mp3"]

    def button(d, x, y, w, text, on=False):
        d.rounded_rectangle([x, y, x + w, y + 44], 7, fill=accent if on else (255, 255, 255), outline=accent if on else line, width=2)
        d.text((x + (w - d.textlength(text, font=strong if on else ui)) / 2, y + 8), text, font=strong if on else ui, fill=(255, 255, 255) if on else ink)

    for step in range(4):
        for i in range(10):
            img = Image.new("RGB", (960, 500), (239, 244, 244))
            d = ImageDraw.Draw(img)
            d.text((40, 26), captions[step], font=cap, fill=ink)
            d.rounded_rectangle([40, 84, 920, 460], 16, fill=(255, 255, 255), outline=line, width=2)
            if step == 0:
                for n, link in enumerate(links[:1 + i // 3]):
                    d.text((72, 116 + n * 44), link, font=ui, fill=ink)
            elif step == 1:
                mp4 = i >= 4
                d.text((72, 128), "Format", font=ui, fill=soft)
                button(d, 190, 120, 90, "MP3", not mp4)
                button(d, 278, 120, 90, "MP4", mp4)
                d.text((400, 128), "plays on PC and iPhone" if mp4 else "music, 320 kbit/s", font=ui, fill=soft)
                d.text((72, 218), "Save to", font=ui, fill=soft)
                button(d, 190, 210, 130, "Change\u2026")
                d.text((340, 218), "D:\\Media" if i >= 7 else "Downloads", font=ui, fill=ink)
                d.text((190, 290), "Music and videos go to separate subfolders.", font=ui, fill=soft)
            elif step == 2:
                button(d, 72, 108, 150, "Download", True)
                for n, link in enumerate(links):
                    done = min(1, max(0, (i + 1) / 3.3 - n))
                    y = 180 + n * 88
                    d.text((72, y), link, font=ui, fill=ink)
                    d.text((740, y), "Done" if done == 1 else "Waiting" if done == 0 else f"{done * 100:.0f} %", font=ui, fill=soft)
                    d.rounded_rectangle([72, y + 38, 888, y + 48], 5, fill=line)
                    if done:
                        d.rounded_rectangle([72, y + 38, 72 + 816 * done, y + 48], 5, fill=accent)
            else:
                button(d, 72, 108, 190, "Create playlist", i >= 5)
                if i >= 6:
                    d.text((290, 116), "Downloads.m3u, 4 titles", font=ui, fill=ink)
                for n, song in enumerate(songs[:1 + i]):
                    d.text((72, 190 + n * 50), song, font=ui, fill=ink)
            img.quantize(64).save(out / f"frame-{step * 10 + i:03d}.bmp")


def main():
    PACKAGING.mkdir(parents=True, exist_ok=True)
    for scale, tag in ((1, "100"), (2, "200")):
        wizard_large(scale).save(PACKAGING / f"wizard-large-{tag}.bmp")
        wizard_small(scale).save(PACKAGING / f"wizard-small-{tag}.bmp")
    howto()
    print("Grafiken erzeugt.")


if __name__ == "__main__":
    main()
