"""Zeichnet das Programmsymbol Assets/YtMp3Loader.ico: Pfeil nach unten (ein gedrehtes Abspielzeichen) in eine Ablage.

Aufruf (im Repo-Ordner):  uv run --with pillow python packaging/make_icon.py
Danach die Assistenten-Grafiken neu erzeugen: packaging/make_graphics.py
"""
from pathlib import Path

from PIL import Image, ImageDraw

ZIEL = Path(__file__).resolve().parent.parent / "Assets" / "YtMp3Loader.ico"
GROESSEN = (16, 20, 24, 32, 40, 48, 64, 128, 256)
OBEN, UNTEN = (0, 146, 132), (0, 92, 88)
WEISS, MINT = (255, 255, 255, 255), (150, 240, 220, 255)


def symbol(groesse: int) -> Image.Image:
    n = 1024  # gross zeichnen und verkleinern, das glaettet die Kanten
    verlauf = Image.new("RGBA", (1, n))
    for y in range(n):
        verlauf.putpixel((0, y), tuple(round(a + (b - a) * y / n) for a, b in zip(OBEN, UNTEN)) + (255,))
    maske = Image.new("L", (n, n), 0)
    ImageDraw.Draw(maske).rounded_rectangle((16, 16, n - 17, n - 17), 224, fill=255)
    bild = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    bild.paste(verlauf.resize((n, n)), (0, 0), maske)
    d = ImageDraw.Draw(bild)

    d.rounded_rectangle((420, 170, 604, 480), 40, fill=WEISS)
    ecken = [(300, 420), (724, 420), (512, 680)]
    d.polygon(ecken, fill=WEISS)
    d.line(ecken + ecken[:2], fill=WEISS, width=56, joint="curve")
    for x, y in ecken:
        d.ellipse((x - 28, y - 28, x + 28, y + 28), fill=WEISS)
    # Ablage: in kleinen Groessen kraeftiger, sonst verschwindet sie
    b = 104 if groesse <= 24 else 76
    d.line([(228, 690), (228, 850), (796, 850), (796, 690)], fill=MINT, width=b, joint="curve")
    for x, y in ((228, 690), (796, 690), (228, 850), (796, 850)):
        d.ellipse((x - b / 2, y - b / 2, x + b / 2, y + b / 2), fill=MINT)
    return bild.resize((groesse, groesse), Image.LANCZOS)


if __name__ == "__main__":
    bilder = [symbol(g) for g in GROESSEN]
    bilder[-1].save(ZIEL, sizes=[(g, g) for g in GROESSEN], append_images=bilder[:-1])
    print("Symbol erzeugt:", ZIEL.name)
