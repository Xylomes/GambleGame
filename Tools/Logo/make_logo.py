# Dessine le logo de l'accueil et l'icône de l'appli (relancer si le nom du jeu change).
#   python -I Tools/Logo/make_logo.py
# Sorties : Assets/Art/Logo/Logo.png (titre, fond transparent) et Assets/Art/Logo/AppIcon.png (1024 x 1024).
import math, os, random
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops

LINES = ["SUPERNOVA", "TCG"]         # le nom du jeu, une ligne par mot
FONT = "C:/Windows/Fonts/bahnschrift.ttf"
OUT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Art", "Logo")
random.seed(3)


def font(size):
    f = ImageFont.truetype(FONT, size)
    try:
        f.set_variation_by_name("Bold")
    except Exception:
        pass
    return f


def vgradient(w, h, stops):
    """Dégradé vertical : stops = [(position 0..1, (r, g, b)), ...]"""
    img = Image.new("RGB", (w, h))
    px = img.load()
    for y in range(h):
        t = y / max(1, h - 1)
        for i in range(len(stops) - 1):
            (p0, c0), (p1, c1) = stops[i], stops[i + 1]
            if p0 <= t <= p1:
                k = (t - p0) / max(1e-6, p1 - p0)
                c = tuple(int(c0[j] + (c1[j] - c0[j]) * k) for j in range(3))
                break
        for x in range(w):
            px[x, y] = c
    return img


def sparkle(final, color=(255, 255, 255)):
    """Étoile à 4 branches avec un halo (dessinée 4 fois plus grande puis réduite : bords lisses)"""
    size = final * 4
    s = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(s)
    c = size / 2
    for ang in (0, 90):
        a = math.radians(ang)
        pts = []
        for k, r in enumerate((c * 0.98, c * 0.07, c * 0.98, c * 0.07)):
            b = a + k * math.pi / 2
            pts.append((c + math.cos(b) * r, c + math.sin(b) * r))
        d.polygon(pts, fill=color + (255,))
    halo = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    ImageDraw.Draw(halo).ellipse((c - size * 0.18, c - size * 0.18, c + size * 0.18, c + size * 0.18), fill=color + (200,))
    halo = halo.filter(ImageFilter.GaussianBlur(size * 0.08))
    return Image.alpha_composite(halo, s).resize((final, final), Image.LANCZOS)


# ---------- Logo du titre ----------
def make_logo():
    sizes = [380, 320]
    # largeur selon le texte le plus long (+ marge pour le halo, les étoiles et l'orbite)
    probe = ImageDraw.Draw(Image.new("L", (1, 1)))
    W = int(max(probe.textlength(t, font=font(s)) for t, s in zip(LINES, sizes))) + 400
    H = 860
    mask = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(mask)
    ys = [40, 430]
    boxes = []
    for text, size, y in zip(LINES, sizes, ys):
        f = font(size)
        bbox = d.textbbox((0, 0), text, font=f)
        w = bbox[2] - bbox[0]
        x = (W - w) / 2 - bbox[0]
        d.text((x, y - bbox[1] * 0), text, font=f, fill=255)
        boxes.append((x + bbox[0], y + bbox[1], x + bbox[2], y + bbox[3]))

    fill = vgradient(W, H, [(0.0, (255, 255, 255)), (0.35, (205, 225, 255)), (0.55, (255, 214, 120)), (1.0, (255, 150, 70))])
    letters = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    letters.paste(fill, (0, 0), mask)

    # contour sombre (lisible sur le fond étoilé) + halo violet
    outline = mask.filter(ImageFilter.MaxFilter(17))
    dark = Image.new("RGBA", (W, H), (18, 10, 45, 255))
    dark.putalpha(outline)
    glow = mask.filter(ImageFilter.MaxFilter(25)).filter(ImageFilter.GaussianBlur(30))
    glow_img = Image.new("RGBA", (W, H), (150, 90, 255, 0))
    glow_img.putalpha(glow.point(lambda v: int(v * 0.85)))

    out = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    out = Image.alpha_composite(out, glow_img)
    out = Image.alpha_composite(out, dark)
    out = Image.alpha_composite(out, letters)

    # reflet blanc en haut des lettres
    shine = vgradient(W, H, [(0, (255, 255, 255)), (1, (255, 255, 255))]).convert("RGBA")
    band = Image.new("L", (W, H), 0)
    for (x0, y0, x1, y1) in boxes:
        ImageDraw.Draw(band).rectangle((x0, y0, x1, y0 + (y1 - y0) * 0.32), fill=90)
    shine.putalpha(ImageChops.multiply(band, mask))
    out = Image.alpha_composite(out, shine)

    # orbite fine derrière la 2e ligne et étoiles qui brillent
    orbit = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    od = ImageDraw.Draw(orbit)
    tx0, ty0, tx1, ty1 = boxes[1]   # anneau autour de la 2e ligne
    od.ellipse((tx0 - 330, ty0 - 70, tx1 + 330, ty1 + 80), outline=(255, 220, 150, 170), width=7)
    orbit = orbit.filter(ImageFilter.GaussianBlur(1.5))
    cut = mask.filter(ImageFilter.MaxFilter(31))   # l'orbite passe derrière les lettres
    orbit.putalpha(ImageChops.subtract(orbit.getchannel("A"), cut))
    out = Image.alpha_composite(orbit, out)

    x0, y0, x1, y1 = boxes[0]
    for (cx, cy, s) in [(x1 - 10, y0 + 5, 240), (x0 + 10, y1 - 10, 110), (tx1 + 300, (ty0 + ty1) / 2 + 30, 140)]:
        sp = sparkle(s)
        out.alpha_composite(sp, (int(cx - s / 2), int(cy - s / 2)))
    return out.crop(out.getbbox())


# ---------- Icône de l'appli ----------
def make_icon():
    S = 1024
    bg = Image.new("RGB", (S, S))
    px = bg.load()
    for y in range(S):
        for x in range(S):
            dx, dy = (x - S * 0.5) / S, (y - S * 0.42) / S
            r = math.sqrt(dx * dx + dy * dy)
            k = max(0.0, 1 - r * 1.6)
            px[x, y] = (int(18 + 120 * k * k), int(10 + 40 * k * k), int(48 + 150 * k))
    icon = bg.convert("RGBA")
    # nébuleuse : quelques nuages colorés flous
    neb = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    nd = ImageDraw.Draw(neb)
    for (cx, cy, r, c) in [(300, 330, 260, (255, 80, 180, 90)), (720, 640, 300, (80, 140, 255, 90)), (560, 300, 200, (255, 170, 80, 60))]:
        nd.ellipse((cx - r, cy - r, cx + r, cy + r), fill=c)
    icon = Image.alpha_composite(icon, neb.filter(ImageFilter.GaussianBlur(90)))
    # étoiles
    sd = ImageDraw.Draw(icon)
    for _ in range(140):
        x, y, b = random.randrange(S), random.randrange(S), random.randint(120, 255)
        r = random.choice((1, 1, 1, 2, 2, 3))
        sd.ellipse((x - r, y - r, x + r, y + r), fill=(b, b, 255, 255))

    # carte penchée, bord doré
    cw, ch = 470, 660
    card = Image.new("RGBA", (cw + 80, ch + 80), (0, 0, 0, 0))
    cd = ImageDraw.Draw(card)
    cd.rounded_rectangle((40, 40, 40 + cw, 40 + ch), 48, fill=(255, 196, 80, 255))
    cd.rounded_rectangle((62, 62, 18 + cw, 18 + ch), 34, fill=(20, 12, 50, 255))
    inner = vgradient(cw - 64, ch - 64, [(0, (60, 30, 130)), (1, (14, 8, 40))]).convert("RGBA")
    m = Image.new("L", inner.size, 0)
    ImageDraw.Draw(m).rounded_rectangle((0, 0, inner.size[0] - 1, inner.size[1] - 1), 30, fill=255)
    card.paste(inner, (72, 72), m)
    sp = sparkle(400, (255, 245, 220))
    card.alpha_composite(sp, (40 + cw // 2 - 200, 40 + ch // 2 - 230))
    shadow = Image.new("RGBA", card.size, (0, 0, 0, 0))
    ImageDraw.Draw(shadow).rounded_rectangle((40, 40, 40 + cw, 40 + ch), 48, fill=(0, 0, 0, 160))
    shadow = shadow.filter(ImageFilter.GaussianBlur(24)).rotate(-12, resample=Image.BICUBIC, expand=True)
    card = card.rotate(-12, resample=Image.BICUBIC, expand=True)
    ox, oy = (S - card.size[0]) // 2, (S - card.size[1]) // 2 + 10
    background = icon.convert("RGB")   # fond seul (couche arrière de l'icône adaptative Android)
    front = Image.new("RGBA", (S, S), (0, 0, 0, 0))   # carte + étoiles seules (couche avant)
    front.alpha_composite(shadow, (ox + 18, oy + 26))
    front.alpha_composite(card, (ox, oy))
    # éclat autour de la carte
    for (cx, cy, s) in [(800, 220, 170), (230, 800, 120)]:
        front.alpha_composite(sparkle(s), (cx - s // 2, cy - s // 2))
    full = Image.alpha_composite(icon, front).convert("RGB")
    # Android 8+ ne montre que le centre (~66 %) de la couche avant, découpée en rond : carte réduite pour tenir dedans
    small = front.resize((int(S * 0.72), int(S * 0.72)), Image.LANCZOS)
    fg = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    fg.alpha_composite(small, ((S - small.size[0]) // 2, (S - small.size[1]) // 2))
    return full, background, fg


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    make_logo().save(os.path.join(OUT, "Logo.png"))
    full, bg, fg = make_icon()
    full.save(os.path.join(OUT, "AppIcon.png"))
    bg.save(os.path.join(OUT, "AppIconBack.png"))   # icône adaptative Android : fond
    fg.save(os.path.join(OUT, "AppIconFront.png"))  # icône adaptative Android : carte
    print("ok", os.path.abspath(OUT))
