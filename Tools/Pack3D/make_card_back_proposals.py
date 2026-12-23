# 3 styles de dos de cartes par collection à comparer : grave, photo, couleur (512 x 716, coins ronds comme CardBack.png).
#   python Tools/Pack3D/make_card_back_proposals.py [style ...]   -> out/Dos/<style>_<album>.png
import math, os, sys
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter
import make_pack_proposals as p
from make_set_pack_textures import SETS, cover, photo, star, paste_center, logo as _logo, LOGO, HERE

OUT = os.path.join(HERE, "out", "Dos")
W, H, S = 1024, 1432, 2           # dessiné en double, réduit à la fin
CX, CY, GOLD = W / 2, H / 2, (226, 184, 104)


def black(seed=4):
    y, x = np.mgrid[-1:1:H * 1j, -1:1:W * 1j]
    a = np.array((30, 27, 36)) * np.clip(1.05 - .75 * np.hypot(x * .8, y), .22, 1)[..., None] + np.random.default_rng(seed).normal(0, 1.3, (H, W, 1))
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).convert("RGBA")


def layer(fn):
    l = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0)); fn(ImageDraw.Draw(l)); return l.resize((W, H), Image.LANCZOS)


def frame(d, inset, r, w, col, a=255):
    d.rounded_rectangle([inset * S, inset * S, (W - inset) * S, (H - inset) * S], r * S, outline=col + (a,), width=w * S)


def ring(d, r, w, col, a=255, cy=CY):
    d.ellipse([(CX - r) * S, (cy - r) * S, (CX + r) * S, (cy + r) * S], outline=col + (a,), width=w * S)


def ticks(d, r0, r1, n, col, big=5, cy=CY):
    for i in range(n):
        t = i / n * math.tau; q = r0 - (10 if i % big == 0 else 0)
        d.line([(CX + math.cos(t) * q) * S, (cy + math.sin(t) * q) * S, (CX + math.cos(t) * r1) * S, (cy + math.sin(t) * r1) * S], fill=col + (255 if i % big == 0 else 170,), width=(4 if i % big == 0 else 2) * S)


def emblem(key, col0, col1, scale=1.0):
    """Emblème du style métal, coloré par un dégradé, centré sur la carte"""
    n = 800; l = Image.new("RGBA", (n * S, n * S), (0, 0, 0, 0)); p.emblem(key, ImageDraw.Draw(l), n / 2, n / 2)
    m = int(n * scale); al = l.getchannel("A").resize((m, m), Image.LANCZOS); t = np.linspace(0, 1, m)[:, None]
    g = np.broadcast_to((np.array(col0) * (1 - t) + np.array(col1) * t)[:, None, :], (m, m, 3)).astype(np.uint8)
    e = Image.fromarray(g).convert("RGBA"); e.putalpha(al); return e


def put(img, e, glow=None):
    x, y = int(CX - e.width / 2), int(CY - e.height / 2); full = Image.new("RGBA", (W, H), (0, 0, 0, 0)); full.paste(e, (x, y))
    if glow:
        g = Image.new("RGBA", (W, H), glow + (0,)); g.putalpha(full.getchannel("A").filter(ImageFilter.GaussianBlur(26)).point(lambda v: min(255, int(v * 1.5)))); img.alpha_composite(g)
    img.alpha_composite(full)


def logo(img, w, y):
    l = Image.open(LOGO).convert("RGBA"); l = l.resize((w, int(l.height * w / l.width)), Image.LANCZOS); img.alpha_composite(l, (int((W - w) / 2), int(y)))


# 1. Gravure : l'emblème de l'album en or, dans l'anneau gradué du booster
def style_grave(key):
    img = black()
    def f(d):
        frame(d, 34, 52, 4, GOLD); frame(d, 52, 38, 2, GOLD, 130)
        for i in range(72):                                   # rayons fins qui partent de l'anneau
            t = i / 72 * math.tau; q = min((W / 2 - 74) / max(1e-6, abs(math.cos(t))), (H / 2 - 74) / max(1e-6, abs(math.sin(t))))
            if q > 440: d.line([(CX + math.cos(t) * 436) * S, (CY + math.sin(t) * 436) * S, (CX + math.cos(t) * q) * S, (CY + math.sin(t) * q) * S], fill=GOLD + (46,), width=2 * S)
        ring(d, 418, 2, GOLD, 200); ring(d, 362, 7, GOLD); ring(d, 346, 2, GOLD, 150); ticks(d, 392, 408, 120, GOLD)
    img.alpha_composite(layer(f)); put(img, emblem(key, (255, 232, 172), (196, 146, 70), .86), (150, 100, 30))
    for x in (96, W - 96):
        for y in (96, H - 96): paste_center(img, star(92, (255, 220, 150)), x, y)
    return img


# 2. Hublot : la photo de l'album, comme sur le booster, et le logo
def style_photo(key):
    img = black(); b = Image.open(os.path.join(p.OUT, f"or_{key}_Front.png")).convert("RGBA")
    cy0, r0 = p.H * .492, 335 + 66; q = 440                    # on reprend le hublot du booster (illustration + anneau)
    c = b.crop((int(p.W / 2 - r0), int(cy0 - r0), int(p.W / 2 + r0), int(cy0 + r0))).resize((2 * q, 2 * q), Image.LANCZOS)
    m = Image.new("L", (4 * q, 4 * q), 0); ImageDraw.Draw(m).ellipse([8, 8, 4 * q - 8, 4 * q - 8], fill=255); c.putalpha(m.resize((2 * q, 2 * q), Image.LANCZOS))
    img.alpha_composite(c, (int(CX - q), int(CY - q)))
    def f(d): frame(d, 34, 52, 4, GOLD)
    img.alpha_composite(layer(f)); logo(img, 430, 74)
    l = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(l); name = SETS[key][0]; fo = p.fit(name, 84, W * .74)
    d.text((CX, H - 150), name, font=fo, fill=(244, 210, 138, 255), anchor="mm"); img.alpha_composite(l)
    return img


# 3. Couleur : fond à la couleur de l'album, motif symétrique (même dessin à l'endroit et à l'envers), emblème doré
def style_couleur(key):
    t = np.array(p.METAL[key], np.float32); yy, xx = np.mgrid[0:H, 0:W].astype(np.float32); r = np.hypot(xx - CX, yy - CY)
    lum = .16 + .62 * np.exp(-(r / 470) ** 2)
    a = np.clip(t * lum[..., None], 0, 255); img = Image.fromarray(a.astype(np.uint8)).convert("RGBA")
    c = tuple(int(v * .55 + 255 * .45) for v in p.METAL[key])
    def pat(d):                                               # cercles entrecroisés (orbites)
        for i in range(24):
            q = i / 24 * math.tau; x, y = CX + math.cos(q) * 330, CY + math.sin(q) * 330
            d.ellipse([(x - 330) * S, (y - 330) * S, (x + 330) * S, (y + 330) * S], outline=c + (62,), width=2 * S)
    img.alpha_composite(layer(pat))
    def f(d):
        d.ellipse([(CX - 300) * S, (CY - 300) * S, (CX + 300) * S, (CY + 300) * S], fill=tuple(int(v * .16) for v in p.METAL[key]) + (255,))
        ring(d, 300, 8, GOLD); ring(d, 278, 2, GOLD, 170); frame(d, 34, 52, 5, GOLD); frame(d, 54, 36, 2, GOLD, 140)
    img.alpha_composite(layer(f)); put(img, emblem(key, (255, 236, 184), (214, 164, 84), .70), p.METAL[key])
    for x in (96, W - 96):
        for y in (96, H - 96): paste_center(img, star(92, (255, 226, 165)), x, y)
    return img


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); st = {"grave": style_grave, "photo": style_photo, "couleur": style_couleur}
    m = Image.new("L", (W, H), 0); ImageDraw.Draw(m).rounded_rectangle([0, 0, W - 1, H - 1], 76, fill=255)
    for s in sys.argv[1:] or st:
        out = []
        for k in SETS:
            i = st[s](k); i.putalpha(m); i = i.resize((512, 716), Image.LANCZOS); i.save(os.path.join(OUT, f"{s}_{k}.png")); out.append(i)
        g = 36; sh = Image.new("RGBA", (4 * (512 + g) + g, 2 * (716 + g) + g), (38, 38, 58, 255))      # planche
        for n, i in enumerate(out):
            x, y = g + n % 4 * (512 + g), g + n // 4 * (716 + g); b = Image.new("RGBA", (522, 726), (0, 0, 0, 0)); ImageDraw.Draw(b).rounded_rectangle([0, 0, 521, 725], 42, fill=(158, 128, 71, 255)); sh.alpha_composite(b, (x - 5, y - 5)); sh.alpha_composite(i, (x, y))
        sh.convert("RGB").save(os.path.join(OUT, f"planche_{s}.png")); print("ok", s, flush=True)
