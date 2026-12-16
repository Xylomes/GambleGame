# Dessine les images du booster 3D (recto, verso, lueur du recto).
#   python -I Tools/Pack3D/make_pack_textures.py
# Sorties dans Tools/Pack3D/out/ (à copier ensuite dans Assets/Art/Pack3D/) :
#   PackFront.png          recto (le haut et le bas = bandes de soudure métalliques)
#   PackFront_Glow.png     ce qui brille sur le recto (étoile, logo, cadre) -> émission du matériau
#   PackBack.png           verso
# Le modèle (Blender) colle ces images avec UV = position sur le sachet : x 0..1 de gauche à droite, y 0..1 de bas en haut.
import math, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops

ROOT = os.path.join(os.path.dirname(__file__), "..", "..")
OUT = os.path.join(os.path.dirname(__file__), "out")   # puis copié dans Assets/Art/Pack3D (Unity n'aime pas les fichiers à moitié écrits)
LOGO = os.path.join(ROOT, "Assets", "Art", "Logo", "Logo.png")
FONT = "C:/Windows/Fonts/bahnschrift.ttf"

W, H = 1024, 1463            # même proportion que le sachet (0,70 x 1,00)
CRIMP = 0.088                # hauteur des bandes de soudure (fraction de la hauteur) : la même que dans le modèle
CH = int(H * CRIMP)
GOLD = (255, 205, 110)


def font(size):
    f = ImageFont.truetype(FONT, size)
    try:
        f.set_variation_by_name("Bold")
    except Exception:
        pass
    return f


def noise(w, h, seed, octaves=6):
    """Nuages (bruit fractal) entre 0 et 1"""
    rng = np.random.default_rng(seed)
    acc = np.zeros((h, w), np.float32)
    amp, tot = 1.0, 0.0
    for o in range(octaves):
        s = 2 ** (o + 2)
        small = rng.random((s * h // w + 2, s + 2)).astype(np.float32)
        img = Image.fromarray((small * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
        acc += np.asarray(img, np.float32) / 255 * amp
        tot += amp
        amp *= 0.55
    acc /= tot
    return (acc - acc.min()) / (acc.max() - acc.min())


def nebula(w, h, seed, dark=1.0):
    y = np.linspace(0, 1, h)[:, None]
    x = np.linspace(0, 1, w)[None, :]
    # fond : bleu nuit en haut, violet profond, bleu en bas
    base = np.zeros((h, w, 3), np.float32)
    top, mid, bot = np.array([10, 8, 38]), np.array([44, 14, 86]), np.array([14, 24, 80])
    t = np.clip(y * 2, 0, 1)[..., None]
    t2 = np.clip(y * 2 - 1, 0, 1)[..., None]
    base[:] = np.where(y[..., None] < 0.5, top + (mid - top) * t, mid + (bot - mid) * t2)
    n1 = noise(w, h, seed)[..., None]
    n2 = noise(w, h, seed + 7)[..., None]
    pink = np.array([235, 70, 190], np.float32)
    cyan = np.array([60, 170, 255], np.float32)
    # nuages roses au centre, bleus sur les côtés
    cx = np.exp(-((x - 0.5) ** 2) / 0.08)[..., None]
    cy = np.exp(-((y - 0.55) ** 2) / 0.06)[..., None]
    col = base + pink * np.clip(n1 * 1.6 - 0.55, 0, 1) ** 1.6 * (0.35 + 0.65 * cx * cy) \
               + cyan * np.clip(n2 * 1.6 - 0.65, 0, 1) ** 1.8 * 0.7
    # coeur lumineux derrière l'étoile
    core = np.exp(-(((x - 0.5) / 0.7) ** 2 + ((y - 0.55)) ** 2) / 0.02)[..., None]
    col += np.array([255, 170, 240]) * core * 0.55
    col *= dark
    img = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8), "RGB")
    # étoiles
    rng = random.Random(seed)
    d = ImageDraw.Draw(img)
    for _ in range(int(w * h / 2600)):
        px, py = rng.random() * w, rng.random() * h
        r = rng.choice([0.6, 0.8, 1.0, 1.2, 1.8])
        a = int(140 + rng.random() * 115)
        d.ellipse([px - r, py - r, px + r, py + r], fill=(a, a, min(255, a + 20)))
    return img


def star(size, color=(255, 255, 255)):
    """Étoile à 4 branches + halo, RGBA"""
    S = size * 4
    pad = 2                       # toile 2x plus grande : le halo n'est pas coupé (sinon un carré se voit)
    img = Image.new("L", (S * pad, S * pad), 0)
    d = ImageDraw.Draw(img)
    c = S * pad / 2
    for ang, ln, wd in [(0, 0.5, 0.05), (90, 0.5, 0.05), (45, 0.26, 0.03), (135, 0.26, 0.03)]:
        a = math.radians(ang)
        pts = []
        for k in range(4):
            aa = a + k * math.pi / 2
            r = ln * S if k % 2 == 0 else wd * S
            pts.append((c + math.cos(aa) * r, c + math.sin(aa) * r))
        d.polygon(pts, fill=255)
    d.ellipse([c - S * 0.06, c - S * 0.06, c + S * 0.06, c + S * 0.06], fill=255)
    size *= pad
    core = img.resize((size, size), Image.LANCZOS)
    halo = core.filter(ImageFilter.GaussianBlur(size / pad * 0.06))
    halo2 = core.filter(ImageFilter.GaussianBlur(size / pad * 0.15))
    a = ImageChops.add(ImageChops.add(core, halo), halo2)
    out = Image.new("RGBA", (size, size), color + (0,))
    out.putalpha(a)
    return out


def rays(size, n=14, seed=5):
    """Rayons de lumière autour de l'étoile"""
    S = size
    img = Image.new("L", (S, S), 0)
    d = ImageDraw.Draw(img)
    c = S / 2
    rng = random.Random(seed)
    for i in range(n):
        a = i / n * math.tau + rng.uniform(-0.1, 0.1)
        wdt = rng.uniform(0.025, 0.06)
        ln = rng.uniform(0.32, 0.5) * S
        d.polygon([(c, c), (c + math.cos(a - wdt) * ln, c + math.sin(a - wdt) * ln),
                   (c + math.cos(a + wdt) * ln, c + math.sin(a + wdt) * ln)], fill=int(rng.uniform(40, 90)))
    img = img.filter(ImageFilter.GaussianBlur(S * 0.012))
    # s'efface vers l'extérieur
    yy, xx = np.mgrid[0:S, 0:S]
    r = np.sqrt((xx - c) ** 2 + (yy - c) ** 2) / (S / 2)
    fade = np.clip(1 - r, 0, 1) ** 1.2
    arr = (np.asarray(img, np.float32) * fade).astype(np.uint8)
    out = Image.new("RGBA", (S, S), (255, 215, 245, 0))
    out.putalpha(Image.fromarray(arr))
    return out


def crimp_band(w, h, seed):
    """Bande de soudure métallique (argent violacé, stries verticales)"""
    x = np.arange(w)[None, :]
    y = np.linspace(0, 1, h)[:, None]
    stripes = 0.5 + 0.5 * np.cos(x / w * 48 * math.tau)          # 48 stries, comme le modèle
    grad = 0.75 + 0.25 * np.cos((y - 0.35) * math.pi)
    v = (0.55 + 0.35 * stripes) * grad
    col = np.stack([v * 200 + 20, v * 185 + 15, v * 235 + 20], -1)
    rng = np.random.default_rng(seed)
    col += rng.normal(0, 4, col.shape)
    return Image.fromarray(np.clip(col, 0, 255).astype(np.uint8), "RGB")


def rounded_frame(size, box, radius, width, color):
    img = Image.new("RGBA", size, (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle(box, radius, outline=color + (255,), width=width)
    return img


def text_center(img, y, text, size, fill, glow=None, spacing=0):
    d = ImageDraw.Draw(img)
    f = font(size)
    if spacing:
        text = (" " * spacing).join(text)
    bb = d.textbbox((0, 0), text, font=f)
    x = (img.width - (bb[2] - bb[0])) / 2 - bb[0]
    if glow:
        g = Image.new("RGBA", img.size, (0, 0, 0, 0))
        ImageDraw.Draw(g).text((x, y), text, font=f, fill=glow)
        g = g.filter(ImageFilter.GaussianBlur(size * 0.25))
        img.alpha_composite(g)
    d.text((x, y), text, font=f, fill=fill)


def paste_center(dst, src, cx, cy):
    dst.alpha_composite(src, (int(cx - src.width / 2), int(cy - src.height / 2)))


def front():
    img = nebula(W, H, 11).convert("RGBA")
    glow = Image.new("RGBA", (W, H), (0, 0, 0, 255))      # émission (noir = ne brille pas)
    art_top, art_bot = CH, H - CH

    # étoile + rayons au centre
    cy = int(H * 0.53)
    r = rays(int(W * 1.25))
    paste_center(img, r, W / 2, cy)
    s = star(int(W * 0.62))
    paste_center(img, s, W / 2, cy)
    paste_center(glow, star(int(W * 0.62)), W / 2, cy)

    # logo
    logo = Image.open(LOGO).convert("RGBA")
    lw = int(W * 0.86)
    logo = logo.resize((lw, int(logo.height * lw / logo.width)), Image.LANCZOS)
    ly = art_top + int(H * 0.035)
    img.alpha_composite(logo, ((W - lw) // 2, ly))
    lg = logo.copy()
    lg.putalpha(lg.getchannel("A").point(lambda a: int(a * 0.35)))
    glow.alpha_composite(lg, ((W - lw) // 2, ly))

    # bandeau du bas : « BOOSTER · 5 CARTES »
    band_y = int(H * 0.79)
    band = Image.new("RGBA", (W, 96), (0, 0, 0, 0))
    bd = ImageDraw.Draw(band)
    bd.rectangle([0, 0, W, 96], fill=(8, 6, 30, 150))
    bd.line([0, 2, W, 2], fill=GOLD + (220,), width=3)
    bd.line([0, 93, W, 93], fill=GOLD + (220,), width=3)
    img.alpha_composite(band, (0, band_y))
    text_center(img, band_y + 18, "BOOSTER  ·  5 CARTES", 54, (255, 255, 255, 255), glow=(200, 150, 255, 200))
    text_center(img, band_y + 120, "COLLECTIONNE LES MERVEILLES DU COSMOS", 30, (225, 215, 255, 230))

    # cadre doré
    m = 34
    box = [m, art_top + m - 10, W - m, art_bot - m + 10]
    fr = rounded_frame((W, H), box, 46, 7, GOLD)
    frg = fr.filter(ImageFilter.GaussianBlur(10))
    img.alpha_composite(frg)
    img.alpha_composite(fr)
    glow.alpha_composite(rounded_frame((W, H), box, 46, 5, (150, 110, 50)))
    # petites étoiles aux coins du cadre
    for (cx, cy2) in [(box[0], box[1]), (box[2], box[1]), (box[0], box[3]), (box[2], box[3])]:
        paste_center(img, star(90, GOLD), cx, cy2)
        paste_center(glow, star(90, (180, 140, 60)), cx, cy2)

    # bandes de soudure (haut et bas)
    img.paste(crimp_band(W, CH, 1), (0, 0))
    img.paste(crimp_band(W, CH, 2).transpose(Image.FLIP_TOP_BOTTOM), (0, H - CH))
    d = ImageDraw.Draw(img)
    for yy in (CH, H - CH):
        d.line([0, yy, W, yy], fill=(60, 40, 90, 255), width=4)

    img.convert("RGB").save(os.path.join(OUT, "PackFront.png"))
    glow.convert("RGB").save(os.path.join(OUT, "PackFront_Glow.png"))


def back():
    img = nebula(W, H, 23, dark=0.75).convert("RGBA")
    art_top, art_bot = CH, H - CH
    logo = Image.open(LOGO).convert("RGBA")
    lw = int(W * 0.6)
    logo = logo.resize((lw, int(logo.height * lw / logo.width)), Image.LANCZOS)
    img.alpha_composite(logo, ((W - lw) // 2, int(H * 0.2)))
    y = int(H * 0.46)
    for line, size, col in [("5 CARTES DE L'ESPACE", 50, (255, 255, 255, 255)),
                            ("Planètes · Galaxies · Nébuleuses", 34, (220, 210, 255, 230)),
                            ("Sondes · Astronautes · Constellations", 34, (220, 210, 255, 230)),
                            ("", 20, None),
                            ("Raretés : Poussière · Lunaire · Stellaire", 30, (200, 190, 240, 220)),
                            ("Nébuleuse · Supernova", 30, (255, 205, 110, 240)),
                            ("", 20, None),
                            ("Vraies photos de l'espace", 30, (200, 190, 240, 220))]:
        if col:
            text_center(img, y, line, size, col)
        y += int(size * 1.6)
    m = 40
    fr = rounded_frame((W, H), [m, art_top + m - 10, W - m, art_bot - m + 10], 46, 4, GOLD)
    img.alpha_composite(fr)
    img.paste(crimp_band(W, CH, 3), (0, 0))
    img.paste(crimp_band(W, CH, 4).transpose(Image.FLIP_TOP_BOTTOM), (0, H - CH))
    d = ImageDraw.Draw(img)
    for yy in (CH, H - CH):
        d.line([0, yy, W, yy], fill=(60, 40, 90, 255), width=4)
    img.convert("RGB").save(os.path.join(OUT, "PackBack.png"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    front()
    back()
    print("ok ->", os.path.abspath(OUT))
