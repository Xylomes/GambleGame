# Lit la licence et l'auteur de chaque photo Wikimedia Commons d'un catalogue (ex. catalog_messier.json)
# et les ajoute dans le même fichier (champ "photoInfo" de chaque objet).
# Utilisation :  python -I Tools/CardData/check_licenses.py Tools/CardData/catalog_messier.json
# Si l'API de Commons refuse (« too many requests »), le script lit la page de chaque fichier à la place (plus lent) ;
# ajouter --pages pour le faire directement.
import json, re, subprocess, sys, urllib.parse, html

UA = "CielProfondCardTool/0.1 (card game asset research)"
path = sys.argv[1]
objs = json.load(open(path, encoding="utf-8"))

def title(url):  # http://commons.wikimedia.org/wiki/Special:FilePath/Nom%20du%20fichier.jpg -> File:Nom du fichier.jpg
    return "File:" + urllib.parse.unquote(url.rsplit("/", 1)[-1])

def clean(s):
    s = re.sub(r"<(style|script)[^>]*>.*?</\1>", "", s or "", flags=re.S)   # les pages contiennent parfois du CSS dans le nom de l'auteur
    return re.sub(r"\s+", " ", html.unescape(re.sub(r"<[^>]+>", "", s))).strip()

def from_page(t):  # secours : lit la page du fichier (l'API de Commons répond parfois « too many requests » depuis certains réseaux)
    import time; time.sleep(3)
    url = "https://commons.wikimedia.org/wiki/" + urllib.parse.quote(t.replace(" ", "_"))
    r = subprocess.run(["curl", "-s", "--fail", "-A", UA, url], capture_output=True)
    if r.returncode != 0: print("  page introuvable :", t); return None
    h = r.stdout.decode("utf-8", "replace")
    size = (re.search(r"Original file.{0,300}?([\d,]+)\s*(?:×|&#215;)\s*([\d,]+) pixels", h, re.S)   # photo plus grande que l'aperçu
            or re.search(r'class="fileInfo">\(?([\d,]+)\s*(?:×|&#215;)\s*([\d,]+) pixels', h)              # photo petite : pas d'aperçu
            or re.search(r"([\d,]+)\s*(?:×|&#215;)\s*([\d,]+) pixels", h))
    lic = re.search(r'licensetpl&#95;short"[^>]*>([^<]*)', h) or re.search(r'licensetpl_short"[^>]*>([^<]*)', h)
    aut = re.search(r'id="fileinfotpl(?:_|&#95;)aut".*?</td>\s*<td[^>]*>(.*?)</td>', h, re.S)
    src = re.search(r'id="fileinfotpl(?:_|&#95;)src".*?</td>\s*<td[^>]*>(.*?)</td>', h, re.S)
    full = re.search(r'<div class="fullMedia">.*?href="([^"]+)"', h, re.S)
    if not size: print("  taille introuvable :", t); return None
    w, hh = (int(x.replace(",", "")) for x in size.groups())
    return {"file": t, "url": ("https:" + full.group(1)) if full and full.group(1).startswith("//") else (full.group(1) if full else ""),
            "width": w, "height": hh, "license": clean(lic.group(1)) if lic else "",
            "artist": clean(aut.group(1)) if aut else "", "credit": clean(src.group(1))[:200] if src else ""}

titles = sorted({title(u) for o in objs for u in o["images"]})
info = {}
api_ok = "--pages" not in sys.argv
for i in range(0, len(titles), 40):
    if not api_ok: break
    q = urllib.parse.urlencode({"action": "query", "format": "json", "prop": "imageinfo",
                                "iiprop": "url|size|extmetadata", "titles": "|".join(titles[i:i + 40])})
    r = subprocess.run(["curl", "-s", "--fail", "-A", UA, "https://commons.wikimedia.org/w/api.php?" + q], capture_output=True)
    try: data = json.loads(r.stdout.decode("utf-8"))
    except ValueError: print("L'API de Commons refuse (trop de demandes) : lecture des pages des fichiers à la place"); api_ok = False; break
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

if not api_ok:
    for t in titles:
        if t not in info:
            p = from_page(t)
            if p: info[t] = p

for o in objs:
    o["photoInfo"] = [info[t] for t in (title(u) for u in o["images"]) if t in info]
json.dump(objs, open(path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)

from collections import Counter
print(Counter(p["license"] for o in objs for p in o["photoInfo"][:1]).most_common())
print("sans info :", [o.get("key") or o.get("messier") for o in objs if not o["photoInfo"]])
