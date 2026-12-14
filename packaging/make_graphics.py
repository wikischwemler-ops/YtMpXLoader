"""Erzeugt die Assistenten-Grafiken für den Installer von YT MPx Loader.

Grundlage ist das echte Programmsymbol Assets/YtMp3Loader.ico (Türkis/Cyan auf Schwarz).

Aufruf (im Repo-Ordner):  uv run --with pillow python packaging/make_graphics.py
Ergebnis: packaging/wizard-large-100.bmp, -200.bmp (164x314 / 328x628)
          packaging/wizard-small-100.bmp, -200.bmp (55x55 / 110x110)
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
    for i, line in enumerate(("MP3 und MP4", "aus dem Netz laden")):
        tw = d.textlength(line, font=f2)
        d.text(((w - tw) / 2, (214 + i * 16) * scale), line, font=f2, fill=MUTED)
    return img


def wizard_small(scale):
    size = 55 * scale
    img = Image.new("RGB", (size, size), (255, 255, 255))
    ic = icon(size - 4 * scale)
    img.paste(ic, (2 * scale, 2 * scale), ic)
    return img


def main():
    PACKAGING.mkdir(parents=True, exist_ok=True)
    for scale, tag in ((1, "100"), (2, "200")):
        wizard_large(scale).save(PACKAGING / f"wizard-large-{tag}.bmp")
        wizard_small(scale).save(PACKAGING / f"wizard-small-{tag}.bmp")
    print("Grafiken erzeugt.")


if __name__ == "__main__":
    main()
