# Fond de la fiche d'une carte (CollectionScreen/CardDetail/Dim/Fond_album).
#   python Tools/UI/fiche/make.py jeu         -> les 10 fonds d'album du jeu, dans Assets/Art/UI/Fonds/
#   python Tools/UI/fiche/make.py <dossier>   -> les 3 premières propositions (photo floue, nébuleuse, gravure)
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__)); PH = os.path.join(HERE, "../../../Assets/Resources/Cards/Photos/")
JEU = sys.argv[1] == "jeu"
W, H = (1280, 2560) if JEU else (1080, 2160)   # jeu : plus grand que l'écran, comme « Dim » qui déborde
CX, CY = W // 2, H // 2 - 390                  # CY : milieu de la carte à l'écran
CARDS = {"planet_saturn": (199, 102, 255), "moon_europa": (89, 204, 255), "sky_aurora": (255, 107, 56)}   # photo : couleur de sa rareté
NIGHT = np.array((7, 8, 12), np.float32)
yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
text = 1 - .72 * np.clip((yy - 1040) / 200, 0, 1) * np.clip((2160 - yy) / 260 + .55, 0, 1)   # plus sombre sous les textes
rng = np.random.default_rng(5)


def photo(n):
    return Image.open(next(PH + n + e for e in (".jpg", ".png") if os.path.exists(PH + n + e))).convert("RGB")


def cover(im, zoom=1.0, fx=.5, fy=.5):
    s = max(W / im.width, H / im.height) * zoom; w, h = W / s, H / s
    x, y = min(max(fx * im.width - w / 2, 0), im.width - w), min(max(fy * im.height - h / 2, 0), im.height - h)
    return im.resize((W, H), Image.LANCZOS, box=(max(x, 0), max(y, 0), min(x + w, im.width), min(y + h, im.height)))


def stars(n):
    l = Image.new("L", (W, H)); d = ImageDraw.Draw(l)
    for x, y, r, a in zip(rng.random(n) * W, rng.random(n) * H, rng.choice([.7, 1, 1.4, 2.2], n, p=[.4, .35, .2, .05]), rng.random(n)):
        d.ellipse([x - r, y - r, x + r, y + r], fill=int(70 + 180 * a))
    return np.asarray(l, np.float32)[..., None]


def save(a, n): Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(os.path.join(sys.argv[1], n + ".png"))


neb = np.asarray(cover(photo("messier_m42"), 1.0, .42, .5).filter(ImageFilter.GaussianBlur(1.5)).convert("L"), np.float32) / 255
neb = np.clip((neb - .10) / .75, 0, 1)[..., None]; st = stars(420)
for name, col in () if JEU else CARDS.items():
    c = np.array(col, np.float32)
    # 1. la photo de la carte, floue
    a = np.asarray(cover(photo(name), 1.15).filter(ImageFilter.GaussianBlur(42)), np.float32); g = a.mean(-1, keepdims=True)
    a = (g + (a - g) * 1.35); a *= 120 / max(60, np.percentile(a.max(-1), 90))
    save(NIGHT + a * text[..., None], "fond1_" + name)
    # 2. une vraie nébuleuse (Orion), à la couleur de la rareté
    save(NIGHT + (neb ** 1.1 * c * 1.15 + neb ** 4 * 130) * text[..., None] + st * .35 * text[..., None], "fond2_" + name)
    # 3. gravure : les anneaux des boosters autour de la carte
    l = Image.new("L", (W * 2, H * 2)); d = ImageDraw.Draw(l); P = lambda r: [(CX - r) * 2, (CY - r) * 2, (CX + r) * 2, (CY + r) * 2]
    for r, w, v in ((500, 8, 255), (516, 3, 170), (556, 3, 190), (720, 2, 70), (960, 2, 50)): d.ellipse(P(r), outline=v, width=w)
    for i in range(180):
        t = i / 180 * math.tau; big = i % 5 == 0; r0, r1 = 521, 552 if big else 536
        d.line([(CX + math.cos(t) * r0) * 2, (CY + math.sin(t) * r0) * 2, (CX + math.cos(t) * r1) * 2, (CY + math.sin(t) * r1) * 2], fill=255 if big else 150, width=6 if big else 3)
        if i % 3 == 0: d.line([(CX + math.cos(t) * 566) * 2, (CY + math.sin(t) * 566) * 2, (CX + math.cos(t) * 1500) * 2, (CY + math.sin(t) * 1500) * 2], fill=42, width=3)
    e = np.asarray(l.resize((W, H), Image.LANCZOS), np.float32)[..., None] / 255
    r = np.hypot(xx - CX, yy - CY); glow = np.exp(-(r / 520) ** 2)[..., None]
    save(NIGHT + (glow * c * .5 + e * (c * .6 + 90) * .85 * np.clip((1130 - yy) / 90, .12, 1)[..., None]) * text[..., None] + st * .4 * text[..., None], "fond3_" + name)

# ---------------------------------------------------------------- les fonds du jeu : une vraie photo par album, assombrie sous les textes
if not JEU: sys.exit()
ALBUMS = {  # photo, zoom, centre x, centre y, lumière, saturation
    "solar": ("planet_jupiter", 1.8, .46, .56, 92, 1.7), "stars": ("messier_m45", 1.0, .52, .5, 105, 1.1), "deep": ("messier_m42", 1.0, .42, .5, 105, 1.1),
    "caldwell": ("caldwell_c33", 1.0, .42, .5, 105, 1.1), "ngc": ("ngc_3324", 1.0, .55, .5, 105, 1.1), "explo": ("earth_earthrise", 1.0, .335, .5, 105, 1.1),
    "sky": ("sky_aurora", 1.0, .52, .5, 95, 1.2), "earth": ("earth_bahamas", 1.0, .45, .5, 88, 1.1), "extreme": ("extreme_vela-remnant", 1.0, .5, .5, 105, 1.1)}
sys.path.insert(0, os.path.join(HERE, "../../Pack3D")); import make_pack_proposals as mp
OUT = os.path.join(HERE, "../../../Assets/Art/UI/Fonds"); os.makedirs(OUT, exist_ok=True)
soft = np.clip((yy - CY - 130) / 420, 0, 1); soft = (soft * soft * (3 - 2 * soft))[..., None]   # passage au sombre très doux, sans bord visible


def album(key, a, light, sat):
    g = a.mean(-1, keepdims=True); a = np.clip(g + (a - g) * sat, 0, None); a *= light / max(70, np.percentile(a.max(-1), 88))
    a = NIGHT + a * (1 - .74 * soft)
    Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).resize((900, 1800), Image.LANCZOS).save(os.path.join(OUT, f"Fond_{key}.jpg"), quality=94)


for key, (f, z, fx, fy, light, sat) in ALBUMS.items(): album(key, np.asarray(cover(photo(f), z, fx, fy).filter(ImageFilter.GaussianBlur(1.2)), np.float32), light, sat)


def portrait(im): w = int(H * mp.W / mp.H); x = (w - W) // 2; return np.asarray(im.convert("RGB").resize((w, H), Image.LANCZOS).crop((x, 0, x + W, H)), np.float32)


sk = mp.m.sky(52, (4, 6, 16), (12, 20, 52), (5, 8, 20), (40, 70, 150), (60, 40, 120), 1.4).convert("RGBA"); ciel = portrait(sk)
mp.draw_orion(sk, sk.copy(), mp.CX, mp.H * .38, 1200, 1000, (240, 205, 130), .7, 4)
cut = np.clip((yy - CY - 150) / 260, 0, 1)[..., None]                     # Orion s'efface avant les textes
album("const", portrait(sk) * (1 - cut) + ciel * cut, 120, 1.1)
