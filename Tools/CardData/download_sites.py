# Télécharge les photos d'un album pris sur les sites officiels ESA/Hubble, ESA/Webb, ESO, NOIRLab, NASA et Commons, et écrit leurs crédits.
#   python -P Tools/CardData/download_sites.py extreme
# Lit catalog_<nom>.json : « site » (hub, webb, eso, noir, nasa ou commons), « id » (identifiant de la photo sur ce site), « credit » (crédit officiel complet),
# « crop » = cadre gardé en fractions x0, y0, x1, y1, « black » = zone couverte de noir (logo). Originaux dans _download/<nom>/ (pas dans git).
# DROITS (règles officielles lues le 25/12/2026) : ESA/Hubble, ESA/Webb, ESO et NOIRLab sont en CC BY 4.0 (vente permise) si le crédit complet est affiché ;
# NASA : domaine public. Lire la fiche de chaque photo avant de l'ajouter : refuser les dessins d'artistes, les simulations, le Digitized Sky Survey, les visages et les logos.
import json, os, sys, urllib.request
from PIL import Image, ImageDraw

Image.MAX_IMAGE_PIXELS = None
HERE = os.path.dirname(os.path.abspath(__file__)); NAME = sys.argv[1]
TMP = os.path.join(HERE, "_download", NAME); OUT = os.path.join(HERE, "..", "..", "Assets/Resources/Cards/Photos")
MAX = 1280
SITES = {   # adresse des images, page de la photo, licence
    "hub": ("https://cdn.esahubble.org/archives/images/{size}/{id}.jpg", "https://esahubble.org/images/{id}/", "CC BY 4.0"),
    "webb": ("https://cdn.esawebb.org/archives/images/{size}/{id}.jpg", "https://esawebb.org/images/{id}/", "CC BY 4.0"),
    "eso": ("https://cdn.eso.org/images/{size}/{id}.jpg", "https://www.eso.org/public/images/{id}/", "CC BY 4.0"),
    "noir": ("https://storage.noirlab.edu/media/archives/images/{size}/{id}.jpg", "https://noirlab.edu/public/images/{id}/", "CC BY 4.0"),
    "nasa": (None, "https://images.nasa.gov/details/{id}", "Public domain"),
    "commons": (None, "https://commons.wikimedia.org/wiki/File:{id}", "Public domain"),
}
os.makedirs(TMP, exist_ok=True)


def get(url): return urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": "CardTool/1.0"}), timeout=60).read()


def urls(site, pid):
    if site == "nasa":
        items = [i["href"].replace("http://", "https://").replace(" ", "%20") for i in json.loads(get("https://images-api.nasa.gov/asset/" + pid))["collection"]["items"]]
        return [next(u for size in ("~large", "~orig", "~medium") for u in items if size in u and u.lower().endswith((".jpg", ".png")))]
    if site == "commons": return ["https://commons.wikimedia.org/wiki/Special:FilePath/" + pid + "?width=1280"]
    return [SITES[site][0].format(size=s, id=pid) for s in ("publicationjpg", "large", "screen")]


def original(key, site, pid):
    path = os.path.join(TMP, "src_" + key.split(":")[1] + ".img")
    if not os.path.exists(path):
        for u in urls(site, pid):
            try: data = get(u); break
            except urllib.error.HTTPError as e: err = e
        else: raise err
        open(path + ".part", "wb").write(data); os.replace(path + ".part", path)
    im = Image.open(path); im.draft("RGB", (2600, 2600)); return im.convert("RGB")


credits, ready = [], []
for o in json.load(open(os.path.join(HERE, f"catalog_{NAME}.json"), encoding="utf-8")):
    im = original(o["key"], o["site"], o["id"]); f = lambda b: (round(b[0] * im.width), round(b[1] * im.height), round(b[2] * im.width), round(b[3] * im.height))
    if o.get("black"): ImageDraw.Draw(im).rectangle(f(o["black"]), fill="black")
    if o.get("crop"): im = im.crop(f(o["crop"]))
    im.thumbnail((MAX, MAX), Image.LANCZOS)
    photo = o["key"].replace(":", "_") + ".jpg"; tmp = os.path.join(TMP, photo); im.save(tmp, quality=88, optimize=True); ready.append((tmp, os.path.join(OUT, photo)))
    credits.append({"key": o["key"], "photo": photo, "file": o["id"], "license": SITES[o["site"]][2], "artist": o["credit"], "credit": "",
                    "source": SITES[o["site"]][1].format(id=o["id"]), "w": im.width, "h": im.height})
for tmp, final in ready: os.replace(tmp, final)
json.dump(credits, open(os.path.join(HERE, f"credits_{NAME}.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print(len(ready), "photos posées")
