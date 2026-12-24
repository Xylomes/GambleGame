# Images de la fiche Google Play et contrôle des textes : python -P Tools/Boutique/make.py -> Docs/Boutique/images
# Les captures (capture_*.png) viennent du jeu, elles sont seulement contrôlées ici.
import glob, os, re
from PIL import Image, ImageEnhance, ImageFilter

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
ART, SHOP = os.path.join(ROOT, "Assets/Art"), os.path.join(ROOT, "Docs/Boutique")
OUT = os.path.join(SHOP, "images")

Image.open(f"{ART}/Logo/AppIcon.png").convert("RGBA").resize((512, 512), Image.LANCZOS).save(f"{OUT}/icone_512.png", optimize=True)

# Bannière : nébuleuse de la Carène en fond, logo à gauche, trois sachets à droite, dessinée en double
W, H = 2048, 1000
bg = Image.open(f"{ROOT}/Assets/Resources/Cards/Photos/caldwell_c92.jpg").convert("RGB")   # Carène, Giuseppe Donatiello, CC0
k = max(W / bg.width, H / bg.height); bg = bg.resize((round(bg.width * k), round(bg.height * k)), Image.LANCZOS)
x, y = (bg.width - W) // 2, (bg.height - H) // 2
img = ImageEnhance.Brightness(bg.crop((x, y, x + W, y + H)).filter(ImageFilter.GaussianBlur(5))).enhance(.75).convert("RGBA")
for name, cx, h, deg in (("solar", 1230, 640, 9), ("deep", 1790, 640, -9), ("tous", 1510, 800, 0)):
    p = Image.open(f"{ART}/Pack3D/Sets/Pack_{name}_Front.png").convert("RGBA")
    p = p.resize((round(p.width * h / p.height), h), Image.LANCZOS).rotate(deg, Image.BICUBIC, expand=True)
    pos = (cx - p.width // 2, H // 2 - p.height // 2)
    shade = Image.new("RGBA", img.size); shade.paste((0, 0, 0, 170), (pos[0], pos[1] + 14), p.getchannel("A"))
    img.alpha_composite(shade.filter(ImageFilter.GaussianBlur(22))); img.alpha_composite(p, pos)
logo = Image.open(f"{ART}/Logo/Logo.png").convert("RGBA"); logo = logo.resize((860, round(logo.height * 860 / logo.width)), Image.LANCZOS)
img.alpha_composite(logo, (90, (H - logo.height) // 2))
img.convert("RGB").resize((1024, 500), Image.LANCZOS).save(f"{OUT}/banniere_1024x500.png", optimize=True)

# Contrôle des limites de Google
text = open(f"{SHOP}/fiche.md", encoding="utf-8").read()
for lang in re.split(r"^## ", text, flags=re.M)[1:]:
    if "### Titre" not in lang: continue
    for part, limit in (("Titre", 30), ("Description courte", 80), ("Description", 4000)):
        body = re.search(rf"^### {part}\n(.+?)(?=\n### |\Z)", lang, re.S | re.M)[1].strip()
        print(lang.split("\n")[0], "|", part, len(body), "/", limit); assert len(body) <= limit
assert os.path.getsize(f"{OUT}/icone_512.png") <= 1024 * 1024
shots = sorted(glob.glob(f"{OUT}/capture_*.png")); print(len(shots), "captures"); assert len(shots) <= 8
for f in shots:
    i = Image.open(f); assert i.size == (1080, 1920) and i.mode == "RGB", (f, i.size, i.mode)
