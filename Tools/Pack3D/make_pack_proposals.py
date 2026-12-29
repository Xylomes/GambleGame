# 3 styles de boosters de collection à comparer (recto seulement) : or, plein, metal. Même format que make_set_pack_textures.py.
#   python Tools/Pack3D/make_pack_proposals.py [style ...]     -> out/Propositions/<style>_<album>_Front.png et _Glow.png
import json, math, os, random, sys
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter
import make_set_pack_textures as m
from make_set_pack_textures import W, H, CH, TOP, BOT, SETS, ORION, LINES, star, paste_center, rounded_frame, text, fit, font, cover, photo, none, bright, shadow_grad, logo, halo, crimp

OUT = os.path.join(m.HERE, "out", "Propositions")
GOLD, S = (226, 184, 104), 2
CX = W / 2


def seal(img, tint):
    m.seals(img, tint)


def lines_layer(fn):
    l = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0)); fn(ImageDraw.Draw(l)); return l.resize((W, H), Image.LANCZOS)


def orion(cx, cy, w, h):
    return {k: (cx + (v[0] - .55) * w, cy + (v[1] - .40) * h) for k, v in ORION.items()}


def draw_orion(img, glow, cx, cy, w, h, col, size=1.0, width=5):
    P = orion(cx, cy, w, h)
    l = lines_layer(lambda d: [d.line([P[a][0] * S, P[a][1] * S, P[b][0] * S, P[b][1] * S], fill=col + (230,), width=width * S) for a, b in LINES])
    for t in (img, glow):
        t.alpha_composite(l)
        for k, (x, y) in P.items(): paste_center(t, star(int((60 + 150 * ORION[k][2]) * size), ORION[k][3]), x, y)


# ---------------------------------------------------------------- 1. Noir et or : hublot rond, gravures dorées
FRAMED = {"astro": ("astronaut_mccandless.jpg", .58, .43, .80), "sky": ("sky_aurora.jpg", .5, .5, .65), "earth": ("earth_blue-marble.jpg", .5, .5, .88), "extreme": ("extreme_cas-a.jpg", .52, .47, .98)}


R, CY = 335, H * .492          # hublot


def hublot(key):
    """Ce qu'on voit dans le hublot d'un album : (image, partie qui brille), carrés de 2R pixels"""
    cy = CY
    if key == "const":
        art, ag = m.sky(52, (4, 6, 16), (10, 16, 40), (5, 8, 20), (40, 70, 150), (60, 40, 120), 2.4).convert("RGBA"), none()
        draw_orion(art, ag, CX, cy, 560, 500, (240, 205, 130), .8)
        src = art; dx = dy = 0; z = 1
    elif key in FRAMED:   # photo de carte non retouchée, seulement cadrée : (photo, centre x, centre y, largeur gardée)
        f, px, py, z0 = FRAMED[key]
        ph = Image.open(os.path.join(m.HERE, "..", "..", "Assets/Resources/Cards/Photos", f)).convert("RGB")
        n = int(ph.width * z0); x0, y0 = int(ph.width * px - n / 2), int(ph.height * py - n / 2)
        src = Image.new("RGBA", (W, H)); src.paste(ph.crop((x0, y0, x0 + n, y0 + n)).resize((2 * R, 2 * R), Image.LANCZOS), (int(CX - R), int(cy - R)))
        ag = bright(src, .45, 110) if key in ("sky", "earth", "extreme") else none(); dx = 0; dy = 0; z = 1
    else:
        src, ag = SETS[key][4]()
        dx, dy, z = {"solar": (0, .04, .80), "stars": (.04, .02, 1), "deep": (0, .06, .95), "caldwell": (0, .035, .88), "ngc": (0, 0, 1.0), "explo": (0, 0, .86), "astro": (0, .045, .95)}[key]
    def fitart(a):
        n = int(2 * R / z); c = (CX + dx * W, cy + dy * H)
        return a.convert("RGB").crop((int(c[0] - n / 2), int(c[1] - n / 2), int(c[0] - n / 2) + n, int(c[1] - n / 2) + n)).resize((2 * R, 2 * R), Image.LANCZOS)
    return fitart(src), fitart(ag)


# --- booster « Tous les albums » : 3 idées, dans le même cadre
def tous_supernova():          # M1, le Crabe : le reste d'une vraie supernova
    a = np.asarray(cover(photo("messier_m1"), 2 * R, 2 * R, .5, .5, 1.0), np.float32); g = a.mean(-1, keepdims=True)
    im = Image.fromarray(np.clip((g + (a - g) * 1.25) * 1.15, 0, 255).astype(np.uint8))
    return im, bright(im, .5, 110).convert("RGB")


def tous_mosaique():           # une part par album, séparées par des traits dorés
    n = 2 * R; yy, xx = np.mgrid[0:n, 0:n] - R + .5; part = ((np.degrees(np.arctan2(xx, -yy)) + 22.5) % 360 // 45).astype(int)
    im, gl = Image.new("RGB", (n, n)), Image.new("RGB", (n, n))
    for i, k in enumerate(SETS):
        q, z = MOSA[k]; a = math.radians(i * 45); w = int(n * z); ox, oy = R + math.sin(a) * R * .60 - q[0] * w, R - math.cos(a) * R * .60 - q[1] * w
        mk = Image.fromarray(((part == i) * 255).astype(np.uint8)); h = hublot(k)
        for t, s_ in ((im, h[0]), (gl, h[1])):
            l = Image.fromarray(np.pad(np.asarray(s_.resize((w, w), Image.LANCZOS)), ((n, n), (n, n), (0, 0)), "edge")).crop((n - int(ox), n - int(oy), 2 * n - int(ox), 2 * n - int(oy))); t.paste(l, (0, 0), mk)
    l = Image.new("RGBA", (n * S, n * S), (0, 0, 0, 0)); d = ImageDraw.Draw(l)
    for i in range(8):
        a = math.radians(i * 45 + 22.5); d.line([R * S, R * S, (R + math.sin(a) * R) * S, (R - math.cos(a) * R) * S], fill=GOLD + (255,), width=6 * S)
    d.ellipse([(R - 78) * S, (R - 78) * S, (R + 78) * S, (R + 78) * S], fill=(14, 12, 18, 255), outline=GOLD + (255,), width=6 * S)
    l = l.resize((n, n), Image.LANCZOS); im = im.convert("RGBA"); im.alpha_composite(l); paste_center(im, star(190, (255, 220, 150)), R, R)
    return im.convert("RGB"), gl


def tous_orbite():             # 8 petits hublots autour d'une étoile dorée
    n = 2 * R; im = m.sky(52, (6, 5, 12), (16, 12, 30), (6, 5, 12), (50, 40, 110), (80, 50, 90), 2).crop((0, 300, n, 300 + n)).convert("RGBA"); gl = Image.new("RGBA", (n, n), (0, 0, 0, 255))
    ro, r = 232, 82; l = Image.new("RGBA", (n * S, n * S), (0, 0, 0, 0)); d = ImageDraw.Draw(l); mk = m.disc_mask(2 * r, r - 1)
    d.ellipse([(R - ro) * S, (R - ro) * S, (R + ro) * S, (R + ro) * S], outline=GOLD + (170,), width=3 * S)
    im.alpha_composite(l.resize((n, n), Image.LANCZOS)); d.rectangle([0, 0, n * S, n * S], fill=(0, 0, 0, 0))
    for i, k in enumerate(SETS):
        a = math.radians(i * 45); x, y = R + math.sin(a) * ro, R - math.cos(a) * ro
        for t, s_ in zip((im, gl), hublot(k)): t.paste(s_.resize((2 * r, 2 * r), Image.LANCZOS), (int(x - r), int(y - r)), mk)
        d.ellipse([(x - r - 3) * S, (y - r - 3) * S, (x + r + 3) * S, (y + r + 3) * S], outline=GOLD + (255,), width=6 * S)
    im.alpha_composite(l.resize((n, n), Image.LANCZOS))
    for t in (im, gl): paste_center(t, star(330, (255, 214, 140)), R, R)
    return im.convert("RGB"), gl.convert("RGB")


# mosaïque : point de l'image (0..1) placé au milieu de la part, et zoom
MOSA = {"solar": ((.52, .47), .62), "const": ((.5, .5), .62), "stars": ((.62, .35), .75), "deep": ((.5, .5), .62), "caldwell": ((.5, .27), .74), "ngc": ((.45, .35), .8), "explo": ((.5, .48), .62), "astro": ((.54, .33), .56)}
TOUS = {"tous1": tous_supernova, "tous2": tous_mosaique, "tous3": tous_orbite}


def fond_or():
    y = np.linspace(0, 1, H)[:, None, None]
    base = np.array((20, 18, 24)) * (1 - y) + np.array((7, 7, 11)) * y
    base = base + np.random.default_rng(4).normal(0, 1.2, (H, W, 1))
    return Image.fromarray(np.clip(np.broadcast_to(base, (H, W, 3)), 0, 255).astype(np.uint8)).convert("RGBA")


def noms_or(img, name, cards):
    text(img, H * .815, name, fit(name, 128, W * .84), (244, 210, 138, 255)); text(img, H * .872, cards, font(46), (235, 230, 220, 255))


# --- autres langues : seulement la bande avec les noms, collée par le jeu sur le sachet français (PackText.cs, même rectangle)
BANDE = (64, 1124, 960, 1308)
CARTES = {"en": "5 CARDS", "es": "5 CARTAS", "de": "5 KARTEN", "it": "5 CARTE", "pt": "5 CARTAS"}


def langues():
    res = os.path.join(m.HERE, "..", "..", "Assets", "Resources")
    for lang, cards in CARTES.items():
        words = {a.upper(): b for a, b in (l.rstrip("\n").split("\t") for l in open(os.path.join(res, "Lang", lang + ".txt"), encoding="utf-8"))}
        out = os.path.join(res, "Packs", lang); os.makedirs(out, exist_ok=True)
        for key in ["tous", *(k for k in SETS if k != "astro")]:   # album Astronautes supprimé
            fr = SETS[key][0] if key in SETS else "TOUS LES ALBUMS"
            img = fond_or(); noms_or(img, words.get(fr, fr).upper(), cards)
            img.crop(BANDE).convert("RGB").save(os.path.join(out, key + ".png"))
        for key, w in SPECIAUX_LANGUES[lang].items(): special_couleur(key, w)[0].crop(BANDE).convert("RGB").save(os.path.join(out, key + ".png"))
        print("ok", lang, flush=True)


def style_or(key, count):
    name = "TOUS LES ALBUMS" if key in TOUS else SETS[key][0]
    img = fond_or(); glow = none()
    cy = CY; src, ag = TOUS[key]() if key in TOUS else hublot(key)
    mask = m.disc_mask(2 * R, R - 2)
    v = np.mgrid[-1:1:2j * R, -1:1:2j * R]; vg = np.clip(1.25 - (v[0] ** 2 + v[1] ** 2) * .75, .25, 1)[..., None]
    for t, a, k in ((img, src, 1), (glow, ag, .7)):
        p = Image.fromarray((np.asarray(a, np.float32) * vg * k).astype(np.uint8)); t.paste(p, (int(CX - R), int(cy - R)), mask)
    # anneaux gravés
    def eng(d):
        g = GOLD
        for r, w, a in ((R + 4, 9, 255), (R + 24, 2, 200), (R + 62, 2, 200)): d.ellipse([(CX - r) * S, (cy - r) * S, (CX + r) * S, (cy + r) * S], outline=g + (a,), width=w * S)
        for i in range(120):
            a = i / 120 * math.tau; r0 = R + (30 if i % 5 else 26); r1 = R + (44 if i % 5 else 60)
            d.line([(CX + math.cos(a) * r0) * S, (cy + math.sin(a) * r0) * S, (CX + math.cos(a) * r1) * S, (cy + math.sin(a) * r1) * S], fill=g + (190 if i % 5 else 255,), width=(2 if i % 5 else 4) * S)
    e = lines_layer(eng); img.alpha_composite(e); glow.alpha_composite(Image.blend(Image.new("RGBA", (W, H), (0, 0, 0, 0)), e, .45))
    for a in (210, 330):
        x, yy = CX + math.cos(math.radians(a)) * (R + 43), cy - math.sin(math.radians(a)) * (R + 43)
        for t in (img, glow): paste_center(t, star(84, (255, 220, 150)), x, yy)
    logo(img, W * .50, TOP + 24)
    ty = H * .815
    noms_or(img, name, "5 CARTES"); text(glow, ty, name, fit(name, 128, W * .84), (110, 88, 48, 255))
    fr = rounded_frame((W, H), [26, TOP + 18, W - 26, BOT - 18], 30, 3, GOLD); img.alpha_composite(fr)
    seal(img, (232, 186, 104))
    return img, glow


# ---------------------------------------------------------------- 2. Plein cadre : la photo couvre tout le sachet, même les soudures
FULL = {  # photo, centre, zoom
    "solar": ("planet_jupiter", .56, .54, 1.12), "stars": ("star_v838-mon", .50, .50, 1.0), "deep": ("messier_m42", .46, .5, 1.0), "caldwell": ("caldwell_c69", .5, .5, 1.02),
    "ngc": ("ngc_3603", .5, .45, 1.0), "explo": ("explo_space-shuttle", .55, .52, 1.0), "astro": ("explo_apollo-lm", .5, .46, 1.0), "sky": ("sky_aurora", .5, .5, 1.0), "earth": ("earth_blue-marble", .5, .5, 1.0), "extreme": ("extreme_cas-a", .52, .47, 1.0)}


def style_plein(key, count):
    name, _, col, *_ = SETS[key]
    if key == "const":
        img, glow = m.sky(52, (4, 8, 30), (14, 34, 92), (8, 14, 50), (60, 120, 235), (110, 70, 210), 3).convert("RGBA"), none()
        draw_orion(img, glow, CX, H * .475, 960, 610, (190, 215, 255), 1.5, 5)
    else:
        n, fx, fy, z = FULL[key]; img = cover(photo(n), W, H, fx, fy, z)
        a = np.asarray(img, np.float32); g = a.mean(-1, keepdims=True); a = np.clip((g + (a - g) * (1.45 if key == "solar" else 1.15)) * (.80 if key == "solar" else 1.06), 0, 255)
        img = Image.fromarray(a.astype(np.uint8)).convert("RGBA"); glow = bright(img, .3, 170)
    shadow_grad(img, 0, int(H * .27), 215, 0); shadow_grad(img, int(H * .56), int(H * .80), 0, 225); shadow_grad(img, int(H * .80), H, 225, 245)
    logo(img, W * .62, TOP + 24)
    f = fit(name, 146, W * .88); yb = H * .80
    text(img, yb, name, f, (255, 255, 255, 255), glow=(0, 0, 0, 230)); text(glow, yb, name, f, (70, 70, 70, 255))
    ImageDraw.Draw(img).rectangle([CX - 60, H * .853, CX + 60, H * .853 + 7], fill=col + (255,))
    text(img, H * .884, "BOOSTER  ·  5 CARTES", font(44), (255, 255, 255, 240))
    # soudures : la photo continue dessous, avec les stries
    x = np.arange(W)[None, :, None]; st = .55 + .75 * (.5 + .5 * np.cos(x / W * 48 * math.tau))
    a = np.asarray(img.convert("RGB"), np.float32).copy()
    for s in (slice(0, CH), slice(H - CH, H)): a[s] = np.clip((a[s] * .5 + np.array(col) * .42) * st, 0, 255)
    img = Image.fromarray(a.astype(np.uint8)).convert("RGBA")
    d = ImageDraw.Draw(glow); d.rectangle([0, 0, W, CH], fill=(0, 0, 0, 255)); d.rectangle([0, H - CH, W, H], fill=(0, 0, 0, 255))
    return img, glow


# ---------------------------------------------------------------- 3. Métal : une couleur par album, un emblème gravé
METAL = {"solar": (236, 150, 40), "const": (44, 84, 214), "stars": (206, 36, 52), "deep": (132, 58, 206), "caldwell": (176, 88, 44), "ngc": (30, 138, 196), "explo": (20, 156, 134), "astro": (150, 160, 182), "sky": (30, 160, 120), "earth": (36, 120, 200), "extreme": (200, 84, 30)}


def emblem(key, d, cx, cy):
    """Emblème dessiné en traits (rayon ~300)"""
    c = (255, 255, 255, 255); P = lambda *v: [q * S for q in v]; w = 15 * S
    ci = lambda x, y, r, ww=w, f=None: d.ellipse(P(x - r, y - r, x + r, y + r), outline=c if f is None else None, fill=f, width=ww)
    def poly(pts, ww=w):
        q = [(x * S, y * S) for x, y in pts]; d.line(q, fill=c, width=ww, joint="curve")
        for x, y in (q[0], q[-1]): d.ellipse([x - ww / 2, y - ww / 2, x + ww / 2, y + ww / 2], fill=c)
    def spark(x, y, r, k=.16, n=4, rot=0):
        d.polygon([(int((x + math.cos(rot + i * math.pi / n) * (r if i % 2 == 0 else r * k)) * S), int((y + math.sin(rot + i * math.pi / n) * (r if i % 2 == 0 else r * k)) * S)) for i in range(2 * n)], fill=c)
    def ell(a, b, t0, t1, rot, n=160): return [(cx + a * math.cos(t) * math.cos(rot) - b * math.sin(t) * math.sin(rot), cy + a * math.cos(t) * math.sin(rot) + b * math.sin(t) * math.cos(rot)) for t in np.linspace(t0, t1, n)]
    if key == "solar":
        ci(cx, cy, 170); r = -.38
        poly(ell(330, 92, -.52, math.pi + .52, r)); poly(ell(262, 58, -.30, math.pi + .30, r), 7 * S)
        spark(cx + 235, cy - 235, 62); ci(cx - 250, cy + 215, 30, f=c)
    elif key == "const":
        Q = orion(cx, cy, 620, 560)
        for a, b in LINES: poly([Q[a], Q[b]], 8 * S)
        for k, (x, y) in Q.items(): spark(x, y, 24 + 52 * ORION[k][2], .22)
    elif key == "stars":
        spark(cx, cy, 300, .14); spark(cx, cy, 190, .2, 4, math.pi / 4); ci(cx, cy, 74, f=c); ci(cx, cy, 235, 7 * S)
    elif key == "deep":
        for q in (0, math.pi):
            for off, ww in ((0, 26), (.55, 13), (1.05, 7)):
                poly([(cx + 26 * math.exp(.30 * t) * math.cos(t + q + off), cy + .78 * 26 * math.exp(.30 * t) * math.sin(t + q + off)) for t in np.linspace(.6, 8.2, 200)], ww * S)
        ci(cx, cy, 52, f=c)
    elif key == "caldwell":
        d.ellipse(P(cx - 315, cy - 205, cx + 315, cy + 205), outline=c, width=w); ci(cx, cy, 150); spark(cx, cy, 92, .2)
        for i in range(40):
            a = i / 40 * math.tau; q = 1 / math.hypot(math.cos(a) / 300, math.sin(a) / 192); poly([(cx + math.cos(a) * 168, cy + math.sin(a) * 168), (cx + math.cos(a) * (168 + (q - 168) * .82), cy + math.sin(a) * (168 + (q - 168) * .82))], 6 * S)
    elif key == "ngc":                                                                                                    # nébuleuse en sablier
        for k, ww in ((1, 15), (.72, 9), (.46, 6)):
            for sg in (-1, 1): poly([(cx + 235 * k * math.sin(t) * (.35 + .65 * math.sin(t / 2) ** 2), cy + sg * 320 * k * (1 - math.cos(t)) / 2) for t in np.linspace(-math.pi, math.pi, 200)], ww * S)
        d.ellipse(P(cx - 190, cy - 30, cx + 190, cy + 30), outline=c, width=8 * S); spark(cx, cy, 82, .2)
        for x, y, r in ((-245, -170, 40), (250, -110, 26), (235, 200, 44), (-230, 150, 24)): spark(cx + x, cy + y, r)
    elif key == "explo":
        rot = math.radians(38); R = lambda x, y: (cx + x * math.cos(rot) - y * math.sin(rot), cy + x * math.sin(rot) + y * math.cos(rot))
        side = [(105 * math.sin(math.pi * min(1, t * 1.25) / 2) ** .8, -300 + 430 * t) for t in np.linspace(0, 1, 60)]
        poly([R(-x, y) for x, y in side[::-1]] + [R(x, y) for x, y in side] + [R(-105, 130)]); ex, ey = R(0, -95); ci(ex, ey, 46)
        for q in (-1, 1): poly([R(q * 105, 0), R(q * 195, 120), R(q * 195, 205), R(q * 100, 130)])
        for x, l in ((-55, 250), (0, 320), (55, 250)): poly([R(x, 172), R(x, l)])
        spark(cx - 235, cy - 175, 56); spark(cx + 250, cy + 165, 36)
    elif key == "sky":                                                                                                    # arc-en-ciel et étoile, comme le logo du type Phénomènes
        y0 = cy + 110
        for r, ww in ((300, 20), (236, 11), (182, 7)): d.arc(P(cx - r, y0 - r, cx + r, y0 + r), 180, 360, fill=c, width=ww * S)
        spark(cx, y0 - 10, 150)
        for q in (-1, 1): poly([(cx + q * 300, y0 + 52), (cx + q * 90, y0 + 52)], 8 * S); spark(cx + q * 215, y0 + 120, 34)
    elif key == "earth":                                                                                                  # globe et satellite sur son orbite
        ci(cx, cy, 215)
        for rx in (75, 155): d.ellipse(P(cx - rx, cy - 215, cx + rx, cy + 215), outline=c, width=7 * S)
        poly([(cx, cy - 215), (cx, cy + 215)], 7 * S)
        for y in (-108, 0, 108): q = math.sqrt(215 ** 2 - y ** 2); poly([(cx - q, cy + y), (cx + q, cy + y)], 7 * S)
        poly([(cx + 300 * math.cos(t), cy + 300 * math.sin(t)) for t in np.linspace(-.55, math.tau - 1.05, 200)], 9 * S)
        a = -.80; x, y = cx + 300 * math.cos(a), cy + 300 * math.sin(a); spark(x, y, 74, .24); spark(cx - 285, cy + 255, 36); spark(cx + 290, cy + 250, 26)
    elif key == "extreme":                                                                                                # trou noir : disque de gaz devant, arc de lumière au-dessus
        ci(cx, cy, 128, f=c); d.ellipse(P(cx - 108, cy - 108, cx + 108, cy + 108), fill=(0, 0, 0, 0))
        for r, ww in ((186, 17), (226, 8)): d.arc(P(cx - r, cy - r, cx + r, cy + r), 180, 360, fill=c, width=ww * S)
        d.ellipse(P(cx - 335, cy - 62, cx + 335, cy + 62), outline=c, width=w); poly(ell(262, 34, 0, math.pi, 0), 8 * S)
        d.pieslice(P(cx - 106, cy - 106, cx + 106, cy + 106), 180, 360, fill=(0, 0, 0, 0)); d.arc(P(cx - 128, cy - 128, cx + 128, cy + 128), 180, 360, fill=c, width=20 * S)
        spark(cx - 250, cy - 230, 56); spark(cx + 255, cy + 215, 44); spark(cx + 275, cy - 190, 26); spark(cx - 235, cy + 225, 26)
    else:
        ci(cx, cy, 262, 17 * S); d.rounded_rectangle(P(cx - 192, cy - 130, cx + 192, cy + 128), 125 * S, outline=c, width=w)
        for q in (-1, 1): d.rounded_rectangle(P(cx + q * 292 - 28, cy - 75, cx + q * 292 + 28, cy + 75), 24 * S, fill=c)
        poly([(cx - 128 + 0, cy + 10), (cx - 122, cy - 38), (cx - 84, cy - 74)], 13 * S); spark(cx + 88, cy - 20, 60)
        poly([(cx - 190, cy + 236), (cx - 205, cy + 292), (cx + 205, cy + 292), (cx + 190, cy + 236)])


def style_metal(key, count):
    name = SETS[key][0]; t = np.array(METAL[key], np.float32)
    cy = H * .485; yy, xx = np.mgrid[0:H, 0:W].astype(np.float32); r = np.hypot(xx - CX, yy - cy); a = np.arctan2(yy - cy, xx - CX)
    lum = .34 + .72 * np.exp(-(r / 620) ** 2)                                     # clair au centre
    lum *= 1 + .10 * np.sign(np.sin(a * 36)) * np.clip((r - 330) / 200, 0, 1)      # rayons gravés
    lum *= 1 + .05 * np.sin(r / 5.5) * np.clip(1 - np.abs(r - 350) / 260, 0, 1)
    img = Image.fromarray(np.clip(t * lum[..., None] + 26 * np.exp(-(r / 420) ** 2)[..., None], 0, 255).astype(np.uint8)).convert("RGBA"); glow = none()
    e = lines_layer(lambda d: emblem(key, d, CX, cy)); al = e.getchannel("A")
    sh = Image.new("RGBA", (W, H), tuple(int(c * .16) for c in METAL[key]) + (0,)); sh.putalpha(al.point(lambda v: int(v * .85))); img.alpha_composite(ImageChops.offset(sh, 7, 9).filter(ImageFilter.GaussianBlur(5)))
    g = np.linspace(0, 1, H)[:, None]; k = np.clip((g - .24) / .43, 0, 1)
    em = np.broadcast_to((np.array((255, 255, 255)) * (1 - k) + (t * .30 + 255 * .70) * k)[:, None, :], (H, W, 3)).astype(np.uint8)
    e = Image.fromarray(em).convert("RGBA"); e.putalpha(al); img.alpha_composite(e)
    ge = Image.new("RGBA", (W, H), tuple(int(c * .25 + 30) for c in METAL[key]) + (0,)); ge.putalpha(al); glow.alpha_composite(ge)
    shadow_grad(img, TOP, int(H * .25), 120, 0, tuple(int(c * .10) for c in METAL[key])); logo(img, W * .56, TOP + 26)
    dark = tuple(int(c * .13) for c in METAL[key]); d = ImageDraw.Draw(img); y0 = int(H * .745)
    d.rectangle([0, y0, W, BOT], fill=dark + (255,)); d.rectangle([0, y0, W, y0 + 7], fill=(255, 255, 255, 255))
    f = fit(name, 150, W * .86); text(img, H * .800, name, f, (255, 255, 255, 255)); text(glow, H * .800, name, f, (60, 60, 60, 255))
    text(img, H * .868, "5 CARTES", font(48), tuple(int(c * .55 + 255 * .45) for c in METAL[key]) + (255,))
    seal(img, tuple(int(c * .8 + 255 * .2) for c in METAL[key]))
    return img, glow


# ---------------------------------------------------------------- 4. Boosters spéciaux : 3 idées pour le rare et l'événement (python ... speciaux)
SPECIAUX = {  # nom, sous-titre, photo, centre x, centre y, largeur gardée (hublot), couleur du métal (idées 1 et 2)
    "rare": ("BOOSTER RARE", "NÉBULEUSE OU SUPERNOVA GARANTIE", "caldwell_c49", .53, .47, .84, (238, 186, 92), (168, 92, 236)),
    "event": ("ÉVÉNEMENT", "1 CARTE CHOISIE GARANTIE", "sky_star-trails", .62, .36, .62, (176, 196, 224), (62, 138, 246))}

SPECIAUX_LANGUES = {
    "en": {"rare": ("RARE PACK", "GUARANTEED NEBULA OR SUPERNOVA"), "event": ("EVENT", "1 SELECTED CARD GUARANTEED")},
    "es": {"rare": ("SOBRE RARO", "NEBULOSA O SUPERNOVA GARANTIZADA"), "event": ("EVENTO", "1 CARTA ELEGIDA GARANTIZADA")},
    "de": {"rare": ("SELTENER BOOSTER", "NEBEL ODER SUPERNOVA GARANTIERT"), "event": ("EVENT", "1 AUSGEWÄHLTE KARTE GARANTIERT")},
    "it": {"rare": ("BUSTINA RARA", "NEBULOSA O SUPERNOVA GARANTITA"), "event": ("EVENTO", "1 CARTA SCELTA GARANTITA")},
    "pt": {"rare": ("PACOTE RARO", "NEBULOSA OU SUPERNOVA GARANTIDA"), "event": ("EVENTO", "1 CARTA ESCOLHIDA GARANTIDA")}}


def special_hublot(img, glow, key, col, rays, cy=CY):
    """Photo ronde, anneau gradué et étoiles, dans la couleur donnée ; rays : rayons gravés derrière"""
    _, _, f, px, py, z, *_ = SPECIAUX[key]; ph = photo(f); n = int(ph.height * z); x0, y0 = int(ph.width * px - n / 2), int(ph.height * py - n / 2)
    x0, y0 = min(max(x0, 0), ph.width - n), min(max(y0, 0), ph.height - n)
    src = ph.crop((x0, y0, x0 + n, y0 + n)).resize((2 * R, 2 * R), Image.LANCZOS); mask = m.disc_mask(2 * R, R - 2)
    def eng(d):
        if rays:
            for i in range(72):
                a = i / 72 * math.tau; r1 = R + (330 if i % 2 else 200)
                d.line([(CX + math.cos(a) * (R + 72)) * S, (cy + math.sin(a) * (R + 72)) * S, (CX + math.cos(a) * r1) * S, (cy + math.sin(a) * r1) * S], fill=col + (rays,), width=3 * S)
        for r, w, a in ((R + 5, 11, 255), (R + 25, 2, 210), (R + 62, 3, 220)): d.ellipse([(CX - r) * S, (cy - r) * S, (CX + r) * S, (cy + r) * S], outline=col + (a,), width=w * S)
        for i in range(120):
            a = i / 120 * math.tau; r0 = R + (30 if i % 5 else 26); r1 = R + (44 if i % 5 else 60)
            d.line([(CX + math.cos(a) * r0) * S, (cy + math.sin(a) * r0) * S, (CX + math.cos(a) * r1) * S, (cy + math.sin(a) * r1) * S], fill=col + (200 if i % 5 else 255,), width=(2 if i % 5 else 4) * S)
    e = lines_layer(eng); img.alpha_composite(e); img.paste(src, (int(CX - R), int(cy - R)), mask)
    glow.paste(bright(src, .4, 120), (int(CX - R), int(cy - R)), mask)
    return e


def special_metal(key):       # 1. feuille de métal, gravures noires
    name, sub, *_, metal, _ = SPECIAUX[key]; t = np.array(metal, np.float32); ink = (24, 18, 14) if key == "rare" else (12, 18, 32)
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32); u = (xx + yy * .55) / 900
    lum = .74 + .20 * np.sin(u * 5.2) + .10 * np.sin(u * 11 + 1.3) + np.random.default_rng(3).normal(0, .012, (H, 1)) + np.random.default_rng(4).normal(0, .008, (H, W))
    img = Image.fromarray(np.clip(t * lum[..., None] + 38 * np.clip(lum - .85, 0, 1)[..., None] * 3, 0, 255).astype(np.uint8)).convert("RGBA"); glow = none()
    special_hublot(img, glow, key, ink, 90)
    d = ImageDraw.Draw(img); d.rounded_rectangle([W * .17, TOP + 14, W * .83, TOP + 176], 30, fill=ink + (255,)); logo(img, W * .50, TOP + 24)
    text(img, H * .815, name, fit(name, 140, W * .86), ink + (255,)); text(img, H * .872, sub, fit(sub, 46, W * .84), ink + (255,))
    img.alpha_composite(rounded_frame((W, H), [26, TOP + 18, W - 26, BOT - 18], 30, 4, ink)); seal(img, ink if key == "event" else (70, 54, 34))
    return img, glow


def special_couleur(key, words=None):     # 2. (choisi, dans le jeu) words : nom et sous-titre dans une autre langue ; le sachet noir des albums, avec un métal de couleur et un ciel derrière
    *_, col = SPECIAUX[key]; name, sub = words or SPECIAUX[key][:2]; dark = tuple(int(c * .10) for c in col); mid = tuple(int(c * .34) for c in col)
    img = m.sky(61 if key == "rare" else 23, dark, mid, dark, tuple(int(c * .8) for c in col), tuple(int(c * .5) for c in col), 1.6).convert("RGBA"); glow = none()
    shadow_grad(img, int(H * .60), int(H * .78), 0, 200, dark); shadow_grad(img, int(H * .78), H, 200, 230, dark)
    light = tuple(int(c * .55 + 255 * .45) for c in col); e = special_hublot(img, glow, key, light, 120)
    glow.alpha_composite(Image.blend(Image.new("RGBA", (W, H), (0, 0, 0, 0)), e, .5))
    for a in (210, 330):
        for t in (img, glow): paste_center(t, star(96, light), CX + math.cos(math.radians(a)) * (R + 43), CY - math.sin(math.radians(a)) * (R + 43))
    logo(img, W * .50, TOP + 24); f = fit(name, 112, W * .84)   # 112 : les accents restent dans BANDE
    text(img, H * .815, name, f, (255, 255, 255, 255), glow=col + (255,)); text(glow, H * .815, name, f, tuple(int(c * .5) for c in col) + (255,))
    text(img, H * .872, sub, fit(sub, 46, W * .84), light + (255,))
    img.alpha_composite(rounded_frame((W, H), [26, TOP + 18, W - 26, BOT - 18], 30, 4, light)); seal(img, col)
    return img, glow


def special_plein(key):       # 3. la photo sur tout le sachet, filet et soudures dorés
    name, sub, f, px, py, *_ = SPECIAUX[key]; img = cover(photo(f), W, H, px, py, 1.0).convert("RGBA"); glow = bright(img, .3, 150)
    shadow_grad(img, 0, int(H * .24), 210, 0); shadow_grad(img, int(H * .58), int(H * .78), 0, 225); shadow_grad(img, int(H * .78), H, 225, 245)
    logo(img, W * .56, TOP + 28); ft = fit(name, 146, W * .86)
    text(img, H * .815, name, ft, (250, 214, 136, 255), glow=(0, 0, 0, 230)); text(glow, H * .815, name, ft, (110, 88, 48, 255))
    text(img, H * .872, sub, fit(sub, 46, W * .84), (240, 236, 228, 255))
    img.alpha_composite(rounded_frame((W, H), [26, TOP + 18, W - 26, BOT - 18], 30, 4, GOLD)); seal(img, (232, 186, 104))
    return img, glow


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); st = {"or": style_or, "plein": style_plein, "metal": style_metal}
    if sys.argv[1:] == ["langues"]: langues(); sys.exit()   # après Tools/Lang/build_lang.py ; puis menu Unity « Refaire les images des boosters »
    if sys.argv[1:] == ["speciaux"]:
        for n, fn in (("special1", special_metal), ("special2", special_couleur), ("special3", special_plein)):
            for k in SPECIAUX:
                a, g = fn(k); d = ImageDraw.Draw(g)
                for r in ([0, 0, W, CH], [0, H - CH, W, H]): d.rectangle(r, fill=(0, 0, 0, 255))
                a.convert("RGB").save(os.path.join(OUT, f"{n}_{k}_Front.png")); g.convert("RGB").save(os.path.join(OUT, f"{n}_{k}_Glow.png"))
        sys.exit()
    for s in sys.argv[1:] or st:      # « tous » : seulement les 3 idées pour « Tous les albums »
        keys = TOUS if s == "tous" else SETS; s = "or" if s == "tous" else s
        for k in keys:
            a, g = st[s](k, 0); d = ImageDraw.Draw(g)
            for r in ([0, 0, W, CH], [0, H - CH, W, H]): d.rectangle(r, fill=(0, 0, 0, 255))
            a.convert("RGB").save(os.path.join(OUT, f"{s}_{k}_Front.png")); g.convert("RGB").save(os.path.join(OUT, f"{s}_{k}_Glow.png"))
        print("ok", s, flush=True)
