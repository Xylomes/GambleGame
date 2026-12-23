# Icône de l'application (la nébuleuse du Crabe dans le hublot doré) : python Tools/Logo/make_icon.py -> Assets/Art/Logo/AppIcon*.png
# Un fond et un dessin séparés (icône adaptative Android) de 1536 px ; le téléphone n'en montre que les 1024 px du milieu.
import math, os
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
N, S = 1536, 2                 # taille finale, et finesse du dessin (réduit ensuite)
C = N * S / 2
LIGHT, MID, DARK = (255, 232, 170), (232, 184, 92), (138, 92, 34)


def canvas(col=(0, 0, 0, 0)): return Image.new("RGBA", (N * S, N * S), col)


def mask(fn):
    m = Image.new("L", (N * S, N * S), 0); fn(ImageDraw.Draw(m)); return m


_yy, _xx = np.mgrid[0:N * S, 0:N * S].astype(np.float32)
_t = np.clip(((_xx + _yy) / 2 - C) / (520 * S) * .5 + .5, 0, 1)
GOLD = Image.fromarray(np.stack([np.interp(_t, [0, .35, .6, 1], [c[i] for c in (LIGHT, MID, LIGHT, DARK)]) for i in range(3)], -1).astype(np.uint8)).convert("RGBA")
RAD = np.hypot(_xx - C, _yy - C) / S


def put(img, m, src=GOLD):
    l = src.copy() if isinstance(src, Image.Image) else canvas(src + (255,))
    l.putalpha(m); img.alpha_composite(l)


def glow(img, m, col, blur, k=1.0):
    q = m.resize((N // 4, N // 4), Image.BOX).filter(ImageFilter.GaussianBlur(blur / 4)).resize(m.size, Image.BICUBIC)
    put(img, q.point(lambda v: min(255, int(v * k))), col)


def pt(r, deg, cx=C, cy=C): a = math.radians(deg); return (cx + math.sin(a) * r * S, cy - math.cos(a) * r * S)


def black(center=(34, 28, 40), edge=(6, 6, 9), reach=720):
    t = np.clip(RAD / reach, 0, 1)[..., None] ** .9
    return Image.fromarray((np.array(center) * (1 - t) + np.array(edge) * t).astype(np.uint8)).convert("RGBA")


def rays(img, n, r0, r1, width, alpha):
    m = mask(lambda d: [d.line([*pt(r0, i * 360 / n), *pt(r1, i * 360 / n)], fill=alpha, width=width * S) for i in range(n)])
    put(img, m)


def ring(img, r, w, m=None): put(img, mask(lambda d: d.ellipse([C - r * S, C - r * S, C + r * S, C + r * S], outline=255, width=w * S)))


def spark(img, R, e=4.6, halo=(255, 176, 60), hk=1.4, core=0, light=(255, 238, 190), dark=(206, 146, 60)):
    """Étoile à 4 branches creusées (comme celle du logo), à facettes ; e = finesse des branches, core = taille du cœur lumineux"""
    t = np.linspace(0, math.pi / 4, 60); X, Y = R * np.cos(t) ** e, R * np.sin(t) ** e     # de la pointe au creux
    def side(deg, sgn):
        an = math.radians(deg); return [(C + (math.sin(an) * x + math.cos(an) * sgn * y) * S, C + (-math.cos(an) * x + math.sin(an) * sgn * y) * S) for x, y in zip(X, Y)]
    parts = [(side(d, sg), light if (sg > 0) == (d in (90, 270)) else dark) for d in (0, 90, 180, 270) for sg in (1, -1)]
    m = mask(lambda d: [d.polygon(q + [(C, C)], fill=255) for q, _ in parts])
    if halo: glow(img, m, halo, 50 * S, hk)
    l = canvas(); d = ImageDraw.Draw(l)
    for q, c in parts: d.polygon(q + [(C, C)], fill=c + (255,))
    img.alpha_composite(l)
    if core:
        put(img, Image.fromarray((np.clip(1 - RAD / core, 0, 1) ** 1.6 * 255).astype(np.uint8)), (255, 250, 232))


# la nébuleuse du Crabe dans le hublot doré du booster
def supernova():
    back = black((30, 24, 34)); rays(back, 48, 450, 1000, 3, 60)
    front = canvas(); R = 392
    ph = Image.open(os.path.join(ROOT, "Assets/Resources/Cards/Photos/messier_m1.jpg")).convert("RGB")
    n = int(min(ph.size) * .92); x, y = (ph.width - n) // 2, (ph.height - n) // 2
    a = np.asarray(ph.crop((x, y, x + n, y + n)).resize((2 * R * S,) * 2, Image.LANCZOS), np.float32); g = a.mean(-1, keepdims=True)
    a = np.clip((g + (a - g) * 1.7) * 1.12, 0, 255) * (1 - .25 * np.clip(1 - np.hypot(*np.mgrid[-1:1:a.shape[0] * 1j, -1:1:a.shape[1] * 1j]) / .8, 0, 1))[..., None]
    src = canvas((4, 4, 8, 255)); src.paste(Image.fromarray(a.astype(np.uint8)), (int(C - R * S), int(C - R * S)))
    disc = mask(lambda d: d.ellipse([C - R * S, C - R * S, C + R * S, C + R * S], fill=255))
    glow(front, disc, (255, 170, 60), 40 * S, .55); put(front, disc, src); ring(front, R + 26, 40)
    spark(front, 340, 5.2, halo=(255, 236, 200), hk=1.8, core=150, light=(255, 255, 250), dark=(255, 232, 180))
    return back, front


if __name__ == "__main__":
    out = os.path.join(ROOT, "Assets/Art/Logo")
    b, f = (l.resize((N, N), Image.LANCZOS) for l in supernova())
    b.convert("RGB").resize((1024, 1024), Image.LANCZOS).save(f"{out}/AppIconBack.png"); f.resize((1024, 1024), Image.LANCZOS).save(f"{out}/AppIconFront.png")
    b.alpha_composite(f); q = (N - 1024) // 2; b.crop((q, q, q + 1024, q + 1024)).convert("RGB").save(f"{out}/AppIcon.png")
