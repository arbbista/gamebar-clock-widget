"""Generates the app tile images and the Game Bar widget icons
(clock widget: a clock face with a stopwatch crown; Center dot widget: a dot inside a ring).

Run from the repo root:  python tools/make-icons.py
"""
import math
import os

from PIL import Image, ImageDraw

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "src", "GameBarClock")
SS = 4  # supersampling factor for smooth edges


def clock_glyph(size, color):
    """Transparent square image with a clock glyph drawn in `color`."""
    big = size * SS
    img = Image.new("RGBA", (big, big), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    stroke = max(SS, int(big * 0.085))
    cx, cy = big / 2, big * 0.56
    r = big * 0.36
    # crown (stopwatch button)
    cw, ch = big * 0.16, big * 0.09
    d.rounded_rectangle([cx - cw / 2, cy - r - ch - stroke * 0.6, cx + cw / 2, cy - r - stroke * 0.2], radius=ch / 3, fill=color)
    # face
    d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=color, width=stroke)
    # hands: 10:10 style
    for angle, length in ((-60, 0.55), (0, 0.72)):
        a = math.radians(angle - 90)
        x, y = cx + math.cos(a) * r * length, cy + math.sin(a) * r * length
        d.line([cx, cy, x, y], fill=color, width=stroke)
    d.ellipse([cx - stroke * 0.8, cy - stroke * 0.8, cx + stroke * 0.8, cy + stroke * 0.8], fill=color)
    return img.resize((size, size), Image.LANCZOS)


def dot_glyph(size, color):
    """Transparent square image with a center-dot glyph: a thin ring with small ticks and a dot."""
    big = size * SS
    img = Image.new("RGBA", (big, big), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    stroke = max(SS, int(big * 0.07))
    c = big / 2
    r = big * 0.38
    d.ellipse([c - r, c - r, c + r, c + r], outline=color, width=stroke)
    tick = big * 0.12
    for dx, dy in ((0, -1), (0, 1), (-1, 0), (1, 0)):
        x0, y0 = c + dx * (r - tick / 2), c + dy * (r - tick / 2)
        x1, y1 = c + dx * (r + tick / 2), c + dy * (r + tick / 2)
        d.line([x0, y0, x1, y1], fill=color, width=stroke)
    dot = big * 0.11
    d.ellipse([c - dot, c - dot, c + dot, c + dot], fill=color)
    return img.resize((size, size), Image.LANCZOS)


def tile(w, h, glyph_ratio=0.6, bg=(32, 36, 48, 255)):
    img = Image.new("RGBA", (w, h), bg)
    g = int(min(w, h) * glyph_ratio)
    glyph = clock_glyph(g, (255, 255, 255, 255))
    img.alpha_composite(glyph, ((w - g) // 2, (h - g) // 2))
    return img


def main():
    assets = os.path.join(ROOT, "Assets")
    icons = os.path.join(ROOT, "Widget", "Icons")
    dot_icons = os.path.join(ROOT, "DotWidget", "Icons")
    os.makedirs(assets, exist_ok=True)
    os.makedirs(icons, exist_ok=True)
    os.makedirs(dot_icons, exist_ok=True)

    tile(150, 150).save(os.path.join(assets, "Square150x150Logo.png"))
    tile(44, 44, 0.8).save(os.path.join(assets, "Square44x44Logo.png"))
    tile(50, 50, 0.8).save(os.path.join(assets, "StoreLogo.png"))
    tile(310, 150).save(os.path.join(assets, "Wide310x150Logo.png"))
    tile(620, 300, 0.5, (0, 0, 0, 0)).save(os.path.join(assets, "SplashScreen.png"))

    # Game Bar picks the icon by size; "light" variants are for Game Bar's light theme.
    for size in (16, 20, 24, 32, 44, 256):
        clock_glyph(size, (255, 255, 255, 255)).save(os.path.join(icons, "icon.targetsize-%d.png" % size))
        clock_glyph(size, (32, 32, 32, 255)).save(os.path.join(icons, "icon.light.targetsize-%d.png" % size))
        dot_glyph(size, (255, 255, 255, 255)).save(os.path.join(dot_icons, "icon.targetsize-%d.png" % size))
        dot_glyph(size, (32, 32, 32, 255)).save(os.path.join(dot_icons, "icon.light.targetsize-%d.png" % size))
    print("icons written to", ROOT)


if __name__ == "__main__":
    main()
