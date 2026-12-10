# Lit la licence et l'auteur de chaque photo Wikimedia Commons d'un catalogue (ex. catalog_messier.json)
# et les ajoute dans le même fichier (champ "photoInfo" de chaque objet).
# Utilisation :  python -I Tools/CardData/check_licenses.py Tools/CardData/catalog_messier.json
import json, re, subprocess, sys, urllib.parse, html

UA = "CielProfondCardTool/0.1 (card game asset research)"
path = sys.argv[1]
objs = json.load(open(path, encoding="utf-8"))

def title(url):  # http://commons.wikimedia.org/wiki/Special:FilePath/Nom%20du%20fichier.jpg -> File:Nom du fichier.jpg
    return "File:" + urllib.parse.unquote(url.rsplit("/", 1)[-1])

def clean(s):
    return re.sub(r"\s+", " ", html.unescape(re.sub(r"<[^>]+>", "", s or ""))).strip()

titles = sorted({title(u) for o in objs for u in o["images"]})
info = {}
for i in range(0, len(titles), 40):
    q = urllib.parse.urlencode({"action": "query", "format": "json", "prop": "imageinfo",
                                "iiprop": "url|size|extmetadata", "titles": "|".join(titles[i:i + 40])})
    r = subprocess.run(["curl", "-s", "--fail", "-A", UA, "https://commons.wikimedia.org/w/api.php?" + q], capture_output=True)
    if r.returncode != 0: raise SystemExit("Commons a refusé la requête (curl code %d)" % r.returncode)
    data = json.loads(r.stdout.decode("utf-8"))
    norm = {n["to"]: n["from"] for n in data["query"].get("normalized", [])}
    for p in data["query"]["pages"].values():
        if "imageinfo" not in p: continue
        ii = p["imageinfo"][0]; m = ii.get("extmetadata", {})
        info[norm.get(p["title"], p["title"])] = {
            "file": p["title"], "url": ii["url"], "width": ii["width"], "height": ii["height"],
            "license": clean(m.get("LicenseShortName", {}).get("value")),
            "artist": clean(m.get("Artist", {}).get("value")),
            "credit": clean(m.get("Credit", {}).get("value"))[:200],
        }

for o in objs:
    o["photoInfo"] = [info[t] for t in (title(u) for u in o["images"]) if t in info]
json.dump(objs, open(path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)

from collections import Counter
print(Counter(p["license"] for o in objs for p in o["photoInfo"][:1]).most_common())
print("sans info :", [o.get("messier") for o in objs if not o["photoInfo"]])
