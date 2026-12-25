# Dessine les images des 8 boosters d'album (un par collection), au même format que make_pack_textures.py.
#   python Tools/Pack3D/make_set_pack_textures.py            (ou avec un ou plusieurs noms : solar ngc ...)
# Sorties dans Tools/Pack3D/out/Sets/ : Pack_<nom>_Front.png, Pack_<nom>_Glow.png, Pack_<nom>_Back.png
# Le modèle 3D est le même pour tous (Pack3D.fbx) : seules les images changent.
# Photos : celles des cartes du jeu, uniquement du domaine public (NASA / ESA Hubble / Webb).
import math, os, sys, json, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import make_pack_textures as base
from make_pack_textures import W, H, CH, noise, star, rounded_frame, paste_center

ROOT = os.environ.get("GAMBLE_ROOT", os.path.join(HERE, "..", ".."))
PHOTOS = os.path.join(ROOT, "Assets", "Resources", "Cards", "Photos")
LOGO = os.path.join(ROOT, "Assets", "Art", "Logo", "Logo.png")
CARDS = os.path.join(ROOT, "Assets", "Resources", "Cards", "cards.json")
OUT = os.path.join(HERE, "out", "Sets")
FONT = os.environ.get("GAMBLE_FONT", base.FONT)
TOP, BOT = CH, H - CH
BAND = int(H * 0.700)        # haut du bandeau avec le nom de l'album


def font(size):
    f = ImageFont.truetype(FONT, size)
    try: f.set_variation_by_name("Bold")
    except Exception: pass
    return f


def photo(name):
    for e in (".jpg", ".png"):
        p = os.path.join(PHOTOS, name + e)
        if os.path.exists(p): return Image.open(p).convert("RGB")
    raise FileNotFoundError(name)


def cover(im, w, h, fx=0.5, fy=0.5, zoom=1.0):
    """Recadre pour remplir w x h ; (fx, fy) = point de la photo placé au centre"""
    s = max(w / im.width, h / im.height) * zoom
    cw, ch = w / s, h / s
    x = min(max(fx * im.width - cw / 2, 0), im.width - cw)
    y = min(max(fy * im.height - ch / 2, 0), im.height - ch)
    return im.resize((w, h), Image.LANCZOS, box=(x, y, x + cw, y + ch))


def sky(seed, top, mid, bot, c1, c2, stars=1.0):
    """Nébuleuse aux couleurs de l'album"""
    y = np.linspace(0, 1, H, dtype=np.float32)[:, None, None]
    top, mid, bot, c1, c2 = (np.array(c, np.float32) for c in (top, mid, bot, c1, c2))
    col = np.where(y < .5, top + (mid - top) * y * 2, mid + (bot - mid) * (y * 2 - 1))
    n1, n2 = noise(W, H, seed)[..., None], noise(W, H, seed + 7)[..., None]
    col = col + c1 * np.clip(n1 * 1.6 - .6, 0, 1) ** 1.6 * .75 + c2 * np.clip(n2 * 1.6 - .65, 0, 1) ** 1.8 * .7
    img = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8), "RGB")
    rng, d = random.Random(seed), ImageDraw.Draw(img)
    for _ in range(int(W * H / 2600 * stars)):
        px, py, r, a = rng.random() * W, rng.random() * H, rng.choice([.6, .8, 1, 1.2, 1.8]), int(130 + rng.random() * 125)
        d.ellipse([px - r, py - r, px + r, py + r], fill=(a, a, min(255, a + 20)))
    return img


def disc_mask(size, r, feather=3):
    m = Image.new("L", (size * 2, size * 2), 0)
    ImageDraw.Draw(m).ellipse([size - 2 * r, size - 2 * r, size + 2 * r, size + 2 * r], fill=255)
    return m.resize((size, size), Image.LANCZOS).filter(ImageFilter.GaussianBlur(feather / 2))


def globe(name, cx, cy, r, diam):
    """Découpe un astre rond dans une photo (centre et rayon en pixels) -> RGBA de diamètre diam"""
    im = photo(name).crop((int(cx - r), int(cy - r), int(cx + r), int(cy + r))).resize((diam, diam), Image.LANCZOS).convert("RGBA")
    im.putalpha(disc_mask(diam, diam / 2 - 2))
    return im


def shade(g, dx, dy, power=.95):
    """Ombre d'un côté de l'astre (lumière venant de dx, dy)"""
    n = g.width
    yy, xx = np.mgrid[-1:1:n * 1j, -1:1:n * 1j]
    z = np.sqrt(np.clip(1 - xx ** 2 - yy ** 2, 0, 1))
    l = np.array([dx, dy, .55]); l = l / np.linalg.norm(l)
    lum = np.clip(xx * l[0] + yy * l[1] + z * l[2], 0, 1) ** .7
    a = np.asarray(g, np.float32).copy()
    a[..., :3] *= (1 - power + power * lum)[..., None]
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA")


def halo(img, cx, cy, r, color, alpha=200, blur=.35):
    """Lueur ronde (dessinée au quart de la taille)"""
    g = Image.new("L", (W // 4, H // 4), 0)
    ImageDraw.Draw(g).ellipse([(cx - r) / 4, (cy - r) / 4, (cx + r) / 4, (cy + r) / 4], fill=alpha)
    g = g.filter(ImageFilter.GaussianBlur(r * blur / 4)).resize((W, H), Image.BICUBIC)
    layer = Image.new("RGBA", (W, H), tuple(color) + (0,)); layer.putalpha(g)
    img.alpha_composite(layer)


def screen(img, layer_rgb, x, y):
    """Ajoute une photo à fond noir en mode « écran »"""
    full = Image.new("RGB", (W, H)); full.paste(layer_rgb, (x, y))
    img.paste(ImageChops.screen(img.convert("RGB"), full).convert("RGBA"))


def shadow_grad(img, y0, y1, a0, a1, color=(4, 4, 14)):
    m = np.zeros((H, W), np.float32)
    m[y0:y1] = np.linspace(a0, a1, y1 - y0)[:, None]
    l = Image.new("RGBA", (W, H), color + (0,)); l.putalpha(Image.fromarray(m.astype(np.uint8)))
    img.alpha_composite(l)


# ------------------------------------------------------------------ les 8 illustrations : renvoient (image, partie qui brille)
def none(): return Image.new("RGBA", (W, H), (0, 0, 0, 255))


def bright(img, gain=.45, thr=120):
    """Ce qui brille = les parties claires de l'image"""
    a = np.asarray(img.convert("RGB"), np.float32)
    l = np.clip((a.max(-1, keepdims=True) - thr) / (255 - thr), 0, 1)
    return Image.fromarray((a * l * gain).astype(np.uint8)).convert("RGBA")


def art_solar():
    img = sky(31, (16, 8, 26), (58, 24, 34), (30, 12, 30), (235, 120, 50), (120, 70, 190)).convert("RGBA")
    halo(img, W * .5, H * .52, 330, (255, 170, 80), 120, .6)
    d = Image.new("RGBA", (W * 2, H * 2), (0, 0, 0, 0)); dd = ImageDraw.Draw(d)      # orbites
    for k, r in enumerate((520, 700, 900, 1120)):
        dd.ellipse([W - r * 2, H * 1.04 - r * .8, W + r * 2, H * 1.04 + r * .8], outline=(255, 205, 130, 95 - k * 14), width=4)
    img.alpha_composite(d.resize((W, H), Image.LANCZOS))
    sat = photo("planet_saturn").rotate(0, resample=Image.BICUBIC)
    a = np.asarray(sat, np.float32); al = np.clip((a.max(-1) - 10) / 22, 0, 1) * 255
    sat = sat.convert("RGBA"); sat.putalpha(Image.fromarray(al.astype(np.uint8)))
    # disque sombre derrière la planète (sinon son côté dans l'ombre devient transparent)
    g0 = Image.new("L", sat.size, 0); ImageDraw.Draw(g0).ellipse([392, 252, 872, 678], fill=255)
    sat0 = Image.new("RGBA", sat.size, (12, 7, 10, 0)); sat0.putalpha(g0.filter(ImageFilter.GaussianBlur(2))); sat0.alpha_composite(sat); sat = sat0
    sat = sat.crop(sat.getchannel("A").point(lambda v: 255 if v > 60 else 0).getbbox())
    w = int(W * .98); sat = sat.resize((w, int(sat.height * w / sat.width)), Image.LANCZOS)
    paste_center(img, sat, W * .5, H * .515)
    e = shade(globe("planet_earth", 638, 639, 565, 190), -.7, -.6); halo(img, 190, H * .665, 95, (90, 160, 255), 150); paste_center(img, e, 190, H * .665)
    m = shade(globe("moon_moon", 640, 640, 636, 88), -.7, -.6); paste_center(img, m, 330, H * .7)
    j = shade(globe("star_sun", 660, 648, 530, 130), 0, 0, .1); halo(img, W - 165, H * .355, 85, (255, 150, 40), 230, .6); paste_center(img, j, W - 165, H * .355)
    return img, bright(img, .4, 150)


ORION = {  # étoiles principales (position vue du ciel, en unités de l'image), éclat, couleur
    "bet": (.30, .20, 1.0, (255, 150, 90)), "bel": (.66, .235, .75, (190, 210, 255)), "mei": (.50, .10, .5, (210, 220, 255)),
    "alt": (.385, .555, .75, (180, 205, 255)), "aln": (.465, .52, .8, (180, 205, 255)), "min": (.54, .485, .7, (180, 205, 255)),
    "sai": (.36, .87, .7, (185, 205, 255)), "rig": (.74, .82, 1.0, (160, 200, 255)), "swo": (.475, .70, .45, (255, 170, 220)),
    "ar1": (.215, .02, .4, (210, 220, 255)), "ar2": (.17, -.10, .35, (210, 220, 255)), "ar3": (.27, -.13, .35, (210, 220, 255)),
    "sh1": (.90, .10, .35, (220, 220, 255)), "sh2": (.93, .20, .45, (220, 220, 255)), "sh3": (.915, .30, .35, (220, 220, 255)), "sh4": (.86, .40, .35, (220, 220, 255))}
LINES = [("bet", "mei"), ("mei", "bel"), ("bet", "bel"), ("bet", "alt"), ("bel", "min"), ("alt", "aln"), ("aln", "min"), ("alt", "sai"), ("min", "rig"), ("sai", "rig"),
         ("aln", "swo"), ("bet", "ar1"), ("ar1", "ar2"), ("ar1", "ar3"), ("bel", "sh2"), ("sh1", "sh2"), ("sh2", "sh3"), ("sh3", "sh4")]


def art_const():
    img = sky(52, (4, 8, 30), (10, 26, 74), (6, 12, 44), (50, 100, 220), (90, 60, 190), 2.2).convert("RGBA")
    glow = none()
    S = 2; g = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0)); d = ImageDraw.Draw(g)
    cx, cy, gold = W * .5 * S, H * .515 * S, (240, 205, 130)
    for r, a, w in ((432, 150, 5), (412, 80, 2), (290, 45, 2), (150, 45, 2)):          # carte du ciel
        d.ellipse([cx - r * S, cy - r * S, cx + r * S, cy + r * S], outline=gold + (a,), width=w)
    for i in range(72):
        a = i / 72 * math.tau; r1 = 412 if i % 6 else 396
        d.line([cx + math.cos(a) * r1 * S, cy + math.sin(a) * r1 * S, cx + math.cos(a) * 432 * S, cy + math.sin(a) * 432 * S], fill=gold + (120,), width=3)
    for i in range(12):
        a = i / 12 * math.tau
        d.line([cx + math.cos(a) * 150 * S, cy + math.sin(a) * 150 * S, cx + math.cos(a) * 412 * S, cy + math.sin(a) * 412 * S], fill=gold + (30,), width=2)
    img.alpha_composite(g.resize((W, H), Image.LANCZOS))
    P = {k: (W * .5 + (v[0] - .55) * 720, H * .50 + (v[1] - .40) * 560) for k, v in ORION.items()}
    ln = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0)); d = ImageDraw.Draw(ln)
    for a, b in LINES:
        (x1, y1), (x2, y2) = P[a], P[b]; L = math.hypot(x2 - x1, y2 - y1); gap = min(20, L * .22); ux, uy = (x2 - x1) / L, (y2 - y1) / L
        d.line([(x1 + ux * gap) * S, (y1 + uy * gap) * S, (x2 - ux * gap) * S, (y2 - uy * gap) * S], fill=(255, 225, 160, 235), width=7)
    ln = ln.resize((W, H), Image.LANCZOS)
    img.alpha_composite(ln.filter(ImageFilter.GaussianBlur(7))); img.alpha_composite(ln)
    glow.alpha_composite(Image.blend(Image.new("RGBA", (W, H), (0, 0, 0, 0)), ln, .6))
    for k, (x, y) in P.items():
        s = int(60 + 150 * ORION[k][2]); st = star(s, ORION[k][3]); paste_center(img, st, x, y); paste_center(glow, st, x, y)
        r = 4 + 8 * ORION[k][2]; ImageDraw.Draw(img).ellipse([x - r, y - r, x + r, y + r], fill=(255, 255, 255, 255))
    return img, glow


def art_stars():
    img = sky(77, (20, 3, 14), (58, 8, 26), (40, 4, 10), (220, 40, 60), (80, 70, 220), 1.3).convert("RGBA")
    # supergéante rouge (texture du Soleil, reteintée), immense, coupée en bas
    D = 1240
    g = globe("star_sun", 660, 648, 512, D); a = np.asarray(g, np.float32)
    l = np.clip(a[..., :3].mean(-1) / 190, 0, 1.25)
    yy, xx = np.mgrid[-1:1:D * 1j, -1:1:D * 1j]; limb = np.clip(1 - (xx ** 2 + yy ** 2), 0, 1) ** .28
    l = l * (.35 + .75 * limb)
    rgb = np.stack([np.clip(l * 1.5, 0, 1) * 255, np.clip(l * 1.05 - .28, 0, 1) * 215, np.clip(l * 1.1 - .62, 0, 1) * 200], -1)
    g = Image.fromarray(np.dstack([rgb, a[..., 3]]).astype(np.uint8), "RGBA")
    cy = int(H * .455 + D / 2)
    halo(img, W * .5, cy, D / 2 + 30, (255, 60, 30), 255, .12); halo(img, W * .5, cy, D / 2 + 60, (255, 90, 50), 150, .3)
    paste_center(img, g, W * .5, cy)
    glow = bright(img, .45, 110)
    sx, sy = W * .66, H * .425
    halo(img, sx, sy, 150, (90, 150, 255), 210, .6)
    for tgt in (img, glow): paste_center(tgt, star(430, (185, 215, 255)), sx, sy)
    core = disc_mask(120, 46, 14); c = Image.new("RGBA", (120, 120), (255, 255, 255, 0)); c.putalpha(core); paste_center(img, c, sx, sy); paste_center(glow, c, sx, sy)
    for x, y, s, col in ((.2, .40, 120, (255, 220, 150)), (.33, .345, 70, (255, 255, 255)), (.86, .335, 80, (255, 190, 140))): paste_center(img, star(s, col), W * x, H * y)
    return img, glow


def full(name, fx, fy, zoom=1.0, sat=1.0, gain=1.0):
    im = Image.new("RGB", (W, H)); im.paste(cover(photo(name), W, BOT - TOP, fx, fy, zoom), (0, TOP))
    a = np.asarray(im, np.float32); g = a.mean(-1, keepdims=True)
    return Image.fromarray(np.clip((g + (a - g) * sat) * gain, 0, 255).astype(np.uint8)).convert("RGBA")


def art_deep():
    img = full("messier_m51", .5, .47, 1.0, 1.3, 1.1)
    # la galaxie au centre du sachet, sous le logo
    p = photo("messier_m51"); w = int(W * 1.12); p = p.resize((w, int(p.height * w / p.width)), Image.LANCZOS)
    gx, gy = .48 * p.width, .615 * p.height
    x, y = int(W * .5 - gx), int(H * .535 - gy)
    bg = Image.new("RGB", (W, H), (10, 14, 26)); bg.paste(p, (x, y))
    a = np.asarray(bg, np.float32); g = a.mean(-1, keepdims=True); a = np.clip((g + (a - g) * 1.35) * 1.12, 0, 255)
    img = Image.fromarray(a.astype(np.uint8)).convert("RGBA")
    return img, bright(img, .45, 130)


def art_caldwell():
    p = photo("caldwell_c63"); s = int(W * 1.34); p = p.resize((s, s), Image.LANCZOS)
    bgc = tuple(int(v) for v in np.asarray(p)[:20].reshape(-1, 3).mean(0))
    bg = sky(91, (18, 9, 8), (30, 14, 10), (22, 9, 8), (120, 50, 20), (30, 60, 110), .8)
    m = np.zeros((H, W), np.float32); y0 = int(H * .515 - .5 * s)
    yy = np.arange(H)[:, None]; m[:] = np.clip(np.minimum(yy - y0, y0 + s - yy) / 170, 0, 1) * 255
    lay = Image.new("RGB", (W, H), bgc); lay.paste(p, (int(W * .5 - .505 * s), y0))
    bg.paste(lay, (0, 0), Image.fromarray(m.astype(np.uint8)))
    a = np.asarray(bg, np.float32); g = a.mean(-1, keepdims=True); a = np.clip((g + (a - g) * 1.25) * 1.12, 0, 255)
    img = Image.fromarray(a.astype(np.uint8)).convert("RGBA")
    return img, bright(img, .5, 110)


def art_ngc():
    img = full("ngc_3324", .42, .5, 1.12, 1.15, 1.05)
    return img, bright(img, .45, 140)


def art_explo():
    img = sky(14, (2, 12, 20), (4, 40, 52), (4, 22, 40), (20, 170, 170), (30, 90, 200), 1.4).convert("RGBA")
    D = 1500; e = shade(globe("planet_earth", 638, 639, 560, D), -.35, -.8, .8); cy = int(H * .60 + D / 2)
    halo(img, W * .5, cy, D / 2 + 26, (90, 190, 255), 255, .045); halo(img, W * .5, cy, D / 2 + 50, (60, 150, 255), 130, .16)
    paste_center(img, e, W * .5, cy)
    # télescope Hubble : on détoure par la luminosité, avec les trous rebouchés
    p = photo("explo_hubble"); a = np.asarray(p, np.float32)
    import cv2
    v = cv2.GaussianBlur(a.max(-1), (0, 0), 1.2); m = (v > 62).astype(np.uint8)
    yy, xx = np.mgrid[0:p.height, 0:p.width]; m[(yy > 770 - xx * .1) & (xx < 640)] = 0            # bord de la Terre
    m = cv2.morphologyEx(m, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (13, 13)))
    n, lab, st, _ = cv2.connectedComponentsWithStats(m); m = (lab == 1 + st[1:, 4].argmax()).astype(np.uint8)
    cs, _ = cv2.findContours(m, cv2.RETR_CCOMP, cv2.CHAIN_APPROX_NONE); h0 = cv2.findContours(m, cv2.RETR_CCOMP, cv2.CHAIN_APPROX_NONE)[1][0]
    for c, hh in zip(cs, h0):
        if hh[3] >= 0 and cv2.contourArea(c) < 2500: cv2.drawContours(m, [c], -1, 1, -1)
    al = cv2.GaussianBlur(m.astype(np.float32) * 255, (0, 0), 1.3)
    hub = Image.fromarray(np.dstack([np.clip(a * 1.15, 0, 255), al]).astype(np.uint8), "RGBA"); hub = hub.crop(hub.getchannel("A").getbbox())
    hub = hub.rotate(14, Image.BICUBIC, expand=True); hub = hub.crop(hub.getbbox()); w = int(W * .9); hub = hub.resize((w, int(hub.height * w / hub.width)), Image.LANCZOS)
    halo(img, W * .5, H * .47, 300, (70, 220, 230), 90, .6)
    paste_center(img, hub, W * .5, H * .475)
    return img, bright(img, .3, 170)


def art_astro():
    """Casque d'astronaute dessiné (personne de réel) : la Terre se reflète dans la visière dorée"""
    img = sky(66, (8, 10, 22), (26, 32, 58), (14, 16, 32), (120, 130, 190), (220, 90, 60), 1.4).convert("RGBA")
    D = 620; m = shade(globe("moon_moon", 640, 640, 636, D), -.6, -.6, .9); halo(img, W * .77, H * .39, D / 2, (190, 205, 255), 90, .3); paste_center(img, m, W * .77, H * .39)
    S = 3; n = 940; L = Image.new("RGBA", (n * S, n * S), (0, 0, 0, 0))
    def grad(mask, c0, c1, ang=(.5, .9), gamma=1.0):
        h, w = mask.size[1], mask.size[0]
        b = mask.getbbox(); yy, xx = np.mgrid[0:h:4, 0:w:4].astype(np.float32)
        t = np.clip(((xx - b[0]) / (b[2] - b[0]) * ang[0] + (yy - b[1]) / (b[3] - b[1]) * ang[1]) / sum(ang), 0, 1) ** gamma
        c = np.array(c0, np.float32) * (1 - t[..., None]) + np.array(c1, np.float32) * t[..., None]
        im = Image.fromarray(c.astype(np.uint8)).resize((w, h), Image.BICUBIC).convert("RGBA"); im.putalpha(mask); return im
    def mk(fn):
        k = Image.new("L", L.size, 0); fn(ImageDraw.Draw(k)); return k
    s = lambda *v: [q * S for q in v]
    # épaules et sac
    L.alpha_composite(grad(mk(lambda d: d.rounded_rectangle(s(150, 560, 790, 1100), 90 * S, fill=255)), (150, 156, 175), (60, 64, 84)))
    L.alpha_composite(grad(mk(lambda d: d.ellipse(s(60, 660, 880, 1500), fill=255)), (250, 250, 255), (120, 126, 150), (.4, 1)))
    for x0, x1 in ((205, 262), (678, 735)):
        k = mk(lambda d: d.rectangle(s(x0, 640, x1, 940), fill=255)); k = ImageChops.multiply(k, mk(lambda d: d.ellipse(s(60, 660, 880, 1500), fill=255)))
        L.alpha_composite(grad(k, (232, 74, 52), (150, 30, 30)))
    # anneau du cou
    L.alpha_composite(grad(mk(lambda d: d.rounded_rectangle(s(230, 655, 710, 755), 50 * S, fill=255)), (200, 208, 226), (84, 90, 112)))
    L.alpha_composite(grad(mk(lambda d: d.rounded_rectangle(s(250, 690, 690, 708), 9 * S, fill=255)), (232, 74, 52), (170, 40, 36)))
    # casque
    L.alpha_composite(grad(mk(lambda d: d.ellipse(s(150, 60, 790, 720), fill=255)), (255, 255, 255), (128, 136, 164), (.5, .9), 1.3))
    for x0, x1 in ((118, 196), (744, 822)):
        L.alpha_composite(grad(mk(lambda d: d.rounded_rectangle(s(x0, 300, x1, 500), 36 * S, fill=255)), (226, 230, 242), (112, 118, 142)))
        L.alpha_composite(grad(mk(lambda d: d.rounded_rectangle(s(x0 + 16, 340, x1 - 16, 460), 22 * S, fill=255)), (240, 84, 60), (160, 36, 34)))
    # visière
    L.alpha_composite(grad(mk(lambda d: d.rounded_rectangle(s(205, 180, 735, 610), 205 * S, fill=255)), (96, 100, 120), (30, 32, 46)))
    vm = mk(lambda d: d.rounded_rectangle(s(228, 202, 712, 588), 186 * S, fill=255))
    L.alpha_composite(grad(vm, (255, 206, 96), (96, 34, 20), (.3, 1), .8))
    refl = Image.new("RGBA", L.size, (0, 0, 0, 0))
    hz = mk(lambda d: d.ellipse(s(60, 470, 880, 1200), fill=255)); refl.alpha_composite(grad(hz, (120, 70, 44), (30, 14, 14), (0, 1), .3))     # sol lunaire
    et = shade(globe("planet_earth", 638, 639, 560, 150 * S), -.6, -.6, .85); refl.alpha_composite(et, (520 * S, 268 * S))
    rd = ImageDraw.Draw(refl); rng = random.Random(3)
    for _ in range(46):
        x, y, r = rng.uniform(250, 690), rng.uniform(225, 450), rng.uniform(.8, 2.4); rd.ellipse(s(x - r, y - r, x + r, y + r), fill=(255, 250, 225, 220))
    refl.putalpha(ImageChops.multiply(refl.getchannel("A"), vm)); L.alpha_composite(refl)
    gl = mk(lambda d: d.ellipse(s(215, 150, 640, 560), fill=210)); gl = ImageChops.subtract(gl, mk(lambda d: d.ellipse(s(262, 196, 720, 660), fill=255)))
    gl = ImageChops.multiply(gl, vm).filter(ImageFilter.GaussianBlur(5 * S)); w = Image.new("RGBA", L.size, (255, 250, 235, 0)); w.putalpha(gl); L.alpha_composite(w)
    L = L.resize((n, n), Image.LANCZOS)
    halo(img, W * .47, H * .50, 330, (120, 160, 255), 130, .4)
    img.alpha_composite(L, (int(W * .5 - 470), int(H * .285)))
    glow = none(); v = Image.new("L", (n, n), 0); v.paste(vm.resize((n, n), Image.LANCZOS)); t = L.copy(); t.putalpha(v)
    glow.alpha_composite(t, (int(W * .5 - 470), int(H * .285)))
    return img, bright(glow, .4, 90)


def art_sky():
    img = full("sky_aurora", .5, .5)
    return img, bright(img, .45, 110)


def art_earth():
    img = full("earth_blue-marble", .5, .5)
    return img, bright(img, .45, 110)


def art_extreme():
    img = full("extreme_cas-a", .52, .47)
    return img, bright(img, .45, 110)


# nom court -> album, sous-titre (une ligne au dos), couleur principale, couleur des soudures, illustration, crédit photo
SETS = {
    "solar":    ("SYSTÈME SOLAIRE",   ["Planètes · Lunes", "Astéroïdes · Comètes"],            (255, 184, 92),  (236, 178, 120), art_solar,    "NASA / JPL-Caltech / SSI, SDO, LRO"),
    "const":    ("CONSTELLATIONS",    ["Les 88 constellations", "du ciel nord au ciel sud"],   (240, 208, 135), (120, 150, 225), art_const,    None),
    "stars":    ("ÉTOILES CÉLÈBRES",  ["Naines · Géantes", "Supergéantes"],                    (255, 128, 104), (226, 92, 96),   art_stars,    "NASA / SDO"),
    "deep":     ("CIEL PROFOND",      ["Les 110 objets de Messier", "Galaxies · Nébuleuses · Amas"], (240, 150, 205), (190, 140, 215), art_deep, "NASA / ESA / Hubble Heritage (M51)"),
    "caldwell": ("CALDWELL",          ["Les 109 objets de Caldwell", "Galaxies · Nébuleuses · Amas"], (255, 160, 84), (205, 130, 84), art_caldwell, "NASA / NOAO / ESA (Hélice)"),
    "ngc":      ("NGC",               ["Les trésors du catalogue NGC", "Galaxies · Nébuleuses · Amas"], (120, 190, 255), (128, 170, 215), art_ngc, "NASA / ESA / CSA / STScI (Webb)"),
    "explo":    ("EXPLORATION",       ["Sondes · Fusées · Télescopes", "Stations · Rovers"],   (110, 232, 224), (120, 205, 205), art_explo,    "NASA (Hubble, Apollo 17)"),
    "astro":    ("ASTRONAUTES",       ["Pionniers et héros", "de la conquête spatiale"],       (255, 112, 84),  (222, 226, 238), art_astro,    "NASA (LRO, Apollo 17)"),
    "sky":      ("MERVEILLES DU CIEL", ["Aurores · Éclipses", "Halos · Arcs-en-ciel"],       (130, 240, 190), (120, 200, 190), art_sky,      "U.S. Air Force (aurore)"),
    "earth":    ("LA TERRE VUE DE L'ESPACE", ["Volcans · Déserts · Océans", "Fleuves · Glaces · Villes"], (110, 200, 255), (110, 175, 215), art_earth,   "NASA / NOAA / GSFC (Suomi NPP)"),
    "extreme":  ("UNIVERS EXTRÊME",   ["Trous noirs · Explosions", "Chocs de galaxies"],     (255, 150, 90),  (225, 150, 110), art_extreme,  "NASA, ESA, CSA, STScI, D. Milisavljevic, T. Temim, I. De Looze"),
}


def crimp(tint, seed):
    x = np.arange(W)[None, :]; y = np.linspace(0, 1, CH)[:, None]
    v = (.5 + .42 * (.5 + .5 * np.cos(x / W * 48 * math.tau))) * (.78 + .22 * np.cos((y - .35) * math.pi))
    col = v[..., None] * np.array(tint, np.float32) + 14 + np.random.default_rng(seed).normal(0, 4, (CH, W, 1))
    return Image.fromarray(np.clip(col, 0, 255).astype(np.uint8), "RGB")


def fit(text, size, maxw):
    f = font(size)
    while f.getlength(text) > maxw: size -= 2; f = font(size)
    return f


def text(img, y, s, f, fill, glow=None):
    """Texte centré ; y = milieu des lettres majuscules"""
    d = ImageDraw.Draw(img); cap = d.textbbox((0, 0), "H", font=f, anchor="ls"); by = y + (cap[3] - cap[1]) / 2
    if glow:
        g = Image.new("RGBA", img.size, (0, 0, 0, 0)); ImageDraw.Draw(g).text((W / 2, by), s, font=f, fill=glow, anchor="ms")
        img.alpha_composite(g.filter(ImageFilter.GaussianBlur(f.size * .22)))
    d.text((W / 2, by), s, font=f, fill=fill, anchor="ms")


def logo(img, w, y, alpha=1.0):
    l = Image.open(LOGO).convert("RGBA"); l = l.resize((int(w), int(l.height * w / l.width)), Image.LANCZOS)
    if alpha < 1: l.putalpha(l.getchannel("A").point(lambda a: int(a * alpha)))
    img.alpha_composite(l, (int((W - w) / 2), int(y)))


def seals(img, tint):
    dark = tuple(int(c * .28) for c in tint)
    img.paste(crimp(tint, 1), (0, 0)); img.paste(crimp(tint, 2).transpose(Image.FLIP_TOP_BOTTOM), (0, H - CH))
    d = ImageDraw.Draw(img)
    for yy in (CH, H - CH): d.line([0, yy, W, yy], fill=dark + (255,), width=4)


def front(key, count):
    name, _, col, foil, art, _ = SETS[key]
    img, glow = art()
    shadow_grad(img, TOP, int(H * .36), 190, 0); shadow_grad(img, int(H * .62), BAND, 0, 190); shadow_grad(img, BAND, BOT, 190, 235)
    logo(img, W * .74, TOP + H * .034); logo(glow, W * .74, TOP + H * .034, .35)
    # nom de l'album
    d = ImageDraw.Draw(img); yb = BAND + 22
    text(img, yb + 62, name, fit(name, 132, W * .80), (255, 255, 255, 255), glow=col + (230,))
    d.line([W * .14, yb + 134, W * .86, yb + 134], fill=col + (230,), width=3); paste_center(img, star(46, col), W / 2, yb + 134)
    text(img, yb + 184, "BOOSTER  ·  5 CARTES", font(46), (255, 255, 255, 255))
    text(img, yb + 236, f"{count} CARTES À COLLECTIONNER", font(28), tuple(int(c * .6 + 255 * .4) for c in col) + (235,))
    # cadre et coins
    m = 34; box = [m, TOP + m - 10, W - m, BOT - m + 10]; fr = rounded_frame((W, H), box, 46, 7, col)
    img.alpha_composite(fr.filter(ImageFilter.GaussianBlur(10))); img.alpha_composite(fr)
    dim = tuple(int(c * .55) for c in col); glow.alpha_composite(rounded_frame((W, H), box, 46, 5, dim))
    for x in (box[0], box[2]):
        for y in (box[1], box[3]): paste_center(img, star(90, col), x, y); paste_center(glow, star(90, dim), x, y)
    seals(img, foil); ImageDraw.Draw(glow).rectangle([0, 0, W, CH], fill=(0, 0, 0, 255)); ImageDraw.Draw(glow).rectangle([0, H - CH, W, H], fill=(0, 0, 0, 255))
    img.convert("RGB").save(os.path.join(OUT, f"Pack_{key}_Front.png")); glow.convert("RGB").save(os.path.join(OUT, f"Pack_{key}_Glow.png"))
    return img


def back(key, count, art):
    name, lines, col, foil, _, credit = SETS[key]
    img = art.convert("RGB").resize((W // 4, H // 4), Image.BICUBIC).filter(ImageFilter.GaussianBlur(11)).resize((W, H), Image.BICUBIC).convert("RGBA")
    img.alpha_composite(Image.new("RGBA", (W, H), (6, 6, 18, 165)))
    rng, d = random.Random(5), ImageDraw.Draw(img)
    for _ in range(420):
        x, y, r = rng.random() * W, rng.random() * H, rng.choice([.7, 1, 1.4]); a = rng.randint(90, 200); d.ellipse([x - r, y - r, x + r, y + r], fill=(a, a, a, 255))
    logo(img, W * .56, H * .155)
    text(img, H * .395, name, fit(name, 92, W * .78), (255, 255, 255, 255), glow=col + (220,))
    d.line([W * .2, H * .44, W * .8, H * .44], fill=col + (220,), width=3); paste_center(img, star(46, col), W / 2, H * .44)
    soft = tuple(int(c * .35 + 255 * .65) for c in col) + (240,)
    for i, l in enumerate(lines): text(img, H * (.49 + .036 * i), l, font(38), soft)
    text(img, H * .60, f"5 CARTES  ·  {count} À COLLECTIONNER", font(40), (255, 255, 255, 255))
    text(img, H * .66, "Poussière · Lunaire · Stellaire", font(32), (205, 205, 225, 235)); text(img, H * .69, "Nébuleuse · Supernova", font(32), col + (255,))
    text(img, H * .77, "Vraies photos de l'espace" if key != "const" else "Vraies photos du ciel", font(30), (205, 205, 225, 225))
    if credit: text(img, H * .865, "Visuel : " + credit, font(22), (190, 190, 210, 210))
    m = 40; img.alpha_composite(rounded_frame((W, H), [m, TOP + m - 10, W - m, BOT - m + 10], 46, 4, col))
    seals(img, foil); img.convert("RGB").save(os.path.join(OUT, f"Pack_{key}_Back.png"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    n = {}
    for c in json.load(open(CARDS, encoding="utf-8-sig"))["cards"]: n[c["set"]] = n.get(c["set"], 0) + 1
    for k in sys.argv[1:] or SETS:
        art = front(k, n[SETS[k][0]]); back(k, n[SETS[k][0]], art); print("ok", k, flush=True)
