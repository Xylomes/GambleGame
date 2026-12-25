# Télécharge les photos d'un album pris sur la photothèque officielle de la NASA (images.nasa.gov) et écrit leurs crédits.
#   python -P Tools/CardData/download_nasa.py earth
# Lit catalog_<nom>.json (champs « nasa » = identifiant de la photo, « crop » = cadre gardé en fractions x0, y0, x1, y1),
# range les originaux dans _download/<nom>/ (pas dans git), puis pose les photos finies d'un coup dans Assets (Unity ne doit pas lire une photo à moitié écrite).
# DROITS : les photos prises par la NASA sont dans le domaine public. Avant d'ajouter une photo, lire sa légende et son crédit :
# refuser les satellites privés (Maxar, DigitalGlobe, Planet…), les autres agences (ESA, JAXA, CSA…), les dessins d'artistes, les personnes et les logos.
import json, os, sys, urllib.request
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__)); NAME = sys.argv[1]
TMP = os.path.join(HERE, "_download", NAME); OUT = os.path.join(HERE, "..", "..", "Assets/Resources/Cards/Photos")
MAX = 1280
os.makedirs(TMP, exist_ok=True)


def get(url): return urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": "CardTool/1.0"}), timeout=60).read()


def original(nid):
    path = os.path.join(TMP, nid + ".jpg")
    if not os.path.exists(path):
        items = [i["href"].replace("http://", "https://").replace(" ", "%20") for i in json.loads(get("https://images-api.nasa.gov/asset/" + nid))["collection"]["items"]]
        url = next(u for size in ("~large", "~orig", "~medium") for u in items if size in u and u.lower().endswith((".jpg", ".png")))
        data = get(url); open(path + ".part", "wb").write(data); os.replace(path + ".part", path)
    return Image.open(path).convert("RGB")


def without_caption(im):   # certaines photos ont une bande blanche avec leur numéro en bas
    a = np.asarray(im.convert("L")); h = cut = a.shape[0]
    for y in range(h - 1, int(h * .93), -1):
        if (a[y] > 235).mean() > .8: cut = y
    return im.crop((0, 0, im.width, cut - 3)) if cut < h else im


credits, ready = [], []
for o in json.load(open(os.path.join(HERE, f"catalog_{NAME}.json"), encoding="utf-8")):
    im = original(o["nasa"]); size = im.size; im = without_caption(im)
    if o.get("crop"): x0, y0, x1, y1 = o["crop"]; im = im.crop((round(x0 * im.width), round(y0 * im.height), round(x1 * im.width), round(y1 * im.height)))
    im.thumbnail((MAX, MAX), Image.LANCZOS)
    photo = o["key"].replace(":", "_") + ".jpg"; tmp = os.path.join(TMP, photo); im.save(tmp, quality=88, optimize=True); ready.append((tmp, os.path.join(OUT, photo)))
    credits.append({"key": o["key"], "photo": photo, "file": o["nasa"], "license": "Public domain", "artist": o["credit"], "credit": "",
                    "source": "https://images.nasa.gov/details/" + o["nasa"], "w": size[0], "h": size[1]})
for tmp, final in ready: os.replace(tmp, final)
json.dump(credits, open(os.path.join(HERE, f"credits_{NAME}.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print(len(ready), "photos posées")
