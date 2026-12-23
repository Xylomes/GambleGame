# Change la photo de quelques cartes sans relancer tout un fetch_*.py (Wikidata) :
# met le fichier Commons choisi dans catalog_<nom>.json (images + photoInfo : licence, auteur, taille)
# et supprime l'ancienne photo de Assets/Resources/Cards/Photos (et de _download).
# Ensuite : python -I Tools/CardData/download_photos.py <nom>  puis  python -P Tools/CardData/build_cards.py
# Usage : python -I Tools/CardData/set_photo.py solar "comet:halley=Halley's comet (halley gpo 386001-cc).tiff" ...
# ⚠ Mettre aussi le fichier dans PHOTO_FIX du fetch_*.py correspondant (sinon un futur fetch remet l'ancienne photo).
import glob, html, json, os, re, subprocess, sys, urllib.parse

UA = "CielProfondCardTool/0.1 (card game asset research)"
HERE = os.path.dirname(os.path.abspath(__file__))
NAME = sys.argv[1]
CHOICE = dict(a.split("=", 1) for a in sys.argv[2:])
PHOTOS = os.path.join(HERE, "..", "..", "Assets", "Resources", "Cards", "Photos")
path = os.path.join(HERE, "catalog_%s.json" % NAME)

def clean(s):
    return re.sub(r"\s+", " ", html.unescape(re.sub(r"<[^>]+>", "", s or ""))).strip()

titles = ["File:" + f for f in CHOICE.values()]
q = urllib.parse.urlencode({"action": "query", "format": "json", "prop": "imageinfo",
                            "iiprop": "url|size|extmetadata", "titles": "|".join(titles)})
r = subprocess.run(["curl", "-s", "--fail", "-A", UA, "https://commons.wikimedia.org/w/api.php?" + q], capture_output=True)
if r.returncode != 0: raise SystemExit("Commons a refusé la requête (curl code %d)" % r.returncode)
data = json.loads(r.stdout.decode("utf-8"))
norm = {n["to"]: n["from"] for n in data["query"].get("normalized", [])}
info = {}
for p in data["query"]["pages"].values():
    if "imageinfo" not in p: continue
    ii = p["imageinfo"][0]; m = ii.get("extmetadata", {})
    info[norm.get(p["title"], p["title"])] = {
        "file": p["title"], "url": ii["url"], "width": ii["width"], "height": ii["height"],
        "license": clean(m.get("LicenseShortName", {}).get("value")),
        "artist": clean(m.get("Artist", {}).get("value")),
        "credit": clean(m.get("Credit", {}).get("value"))[:200]}

objs = json.load(open(path, encoding="utf-8"))
found = {(o.get("key") or "messier:m%d" % o["messier"]): o for o in objs}
missing = [k for k in CHOICE if k not in found] + [f for f in CHOICE.values() if "File:" + f not in info]
if missing: raise SystemExit("Introuvable (rien n'est changé) : %s" % missing)
for key, f in CHOICE.items():
    o, t = found[key], "File:" + f
    o["images"] = ["http://commons.wikimedia.org/wiki/Special:FilePath/" + urllib.parse.quote(f)]
    o["photoInfo"] = [info[t]]
    base = key.replace(":", "_")
    for old in glob.glob(os.path.join(PHOTOS, base + ".*")) + glob.glob(os.path.join(HERE, "_download", base + ".*")):
        os.remove(old)
    print(key, "->", f, info[t]["width"], "x", info[t]["height"], info[t]["license"])
json.dump(objs, open(path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
