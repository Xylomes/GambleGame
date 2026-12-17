# Récupère les objets d'un catalogue du ciel profond depuis Wikidata (données libres, CC0)
# et les écrit dans Tools/CardData/catalog_<nom>.json (une étape avant les cartes).
# Utilisation (depuis la racine du projet) :  python -I Tools/CardData/fetch_messier.py [messier|caldwell]
#
# Pour chaque objet : numéro Messier, nom français, type (galaxie, nébuleuse, amas...), constellation,
# distance, magnitude, photo Wikimedia Commons (P18), et nombre de langues Wikipédia (= célébrité → rareté).
import json, os, re, subprocess, urllib.parse

import sys
HERE = os.path.dirname(os.path.abspath(__file__))
# nom -> (élément Wikidata du catalogue, forme du numéro, nombre d'objets, clé stable des cartes)
CATALOGS = {"messier": ("Q14530", r"M\s*(\d+)", 110, None),   # clé messier:mN écrite par build_cards.py
            "caldwell": ("Q857461", r"(?:Caldwell|C)\s*(\d+)", 109, "caldwell:c%d"),
            "ngc": ("Q14534", r"NGC\s*(\d+)", 7840, "ngc:%d")}
# NGC : ~7 800 objets, on ne prend que des objets célèbres choisis à la main, absents de Messier et Caldwell
# (le nombre de langues Wikipédia ne sert à rien ici : des robots ont créé des pages pour presque tous les NGC).
NGC_CHOSEN = [
    # nébuleuses et régions de formation d'étoiles
    2024, 1499, 6537, 6334, 6357, 3603, 2359, 2174, 281, 7380, 3324, 2264, 1333, 7129, 1579, 6188, 3576,
    1491, 6164, 604, 2467, 6820, 1999, 7822, 6559, 2023, 6914, 7538,
    # nébuleuses planétaires
    7027, 6572, 3918, 6210, 6751, 2346, 2371, 6369, 7026, 5189, 1514, 2022, 6781, 7008, 2440, 1535, 2818,
    5315, 6153, 2899, 6886, 7354,
    # galaxies
    292, 1300, 4414, 3628, 520, 1672, 1512, 2683, 7793, 3077, 5195, 1316, 1569, 6240, 1277, 1365, 1566,
    1232, 4013, 3184, 5474, 7320, 1313, 5253, 2997, 7742, 1808, 3310, 4676, 3521, 4622, 2207, 6872, 3314,
    4567, 1433, 4151, 4993, 2442, 4656, 5907, 2841, 404, 7714, 6814,
    # amas d'étoiles
    346, 2080, 1850, 602, 2808, 1866, 7789, 6791, 2158, 290]
NAME = sys.argv[1] if len(sys.argv) > 1 else "messier"
CAT_ID, CODE_RE, COUNT, KEY = CATALOGS[NAME]
OUT = os.path.join(HERE, "catalog_%s.json" % NAME)
# Photos de Wikidata remplacées après la planche-contact (presque noires, texte écrit dessus, image en rayons X…)
# Photos remplacées le 16/12/2026 (trop petites, presque noires, encadré en rayons X)
PHOTO_FIX = {"messier": {
    40: "M40 (Winnecke 4) (noao-m40).jpg", 73: "M73, NGC 6994 (noao-m73).jpg",
    93: "M93, NGC 2447 (noao-m93).jpg", 103: "M103, NGC 581 (noao-m103).jpg"},
 "caldwell": {
    1: "NGC 188, Caldwell 1 (noao0906a).jpg", 29: "Caldwell 29 (50191857313).jpg", 35: "NGC 4889 HST.png",
    41: "The Hyades star cluster (noirlab2018e).jpg", 53: "Caldwell 53 (50291843072).jpg", 58: "Caldwell 58 (50193004227).jpg",
    75: "NGC 6124 DECaPS DR2.jpg", 76: "NGC 6231 AOFPK.jpg", 85: "O Velorum Cluster iTelescope.png",
    89: "Caldwell 89 (50328205511).jpg", 91: "Eso1439a.jpg", 95: "NGC 6025 DECaPS DR2.jpg",
    96: "Caldwell 96 (50327623248).jpg", 97: "Star cluster NGC 3766.jpg",
    108: "Caldwell 108 (50289541328).jpg"},
 "ngc": {   # photos avec du texte, des bords noirs, ou pas la bonne vue
    3324: "Cosmic Cliffs in the Carina Nebula - left.png", 1333: "Hubble celebrates its 33rd anniversary with NGC 1333 (heic2304a).jpg",
    1433: "A galaxy with a glowing heart.jpg", 3603: "NGC 3603 Nebula.jpg", 4993: "Eso1733b.jpg", 7026: "NGC 7026 HST.jpg",
    292: "Globular cluster 47 Tucanae and the Small Magellanic Cloud (ground-based image) (heic0616e).jpg",
    2023: "Sunset Glow in Orion.jpg", 2174: "Monkey Head Nebula.jpg",
    4676: "The Mice-NGC 4676 (ACS Full Field Image) (heic0206h).jpg"}}.get(NAME, {})
UA = "CielProfondCardTool/0.1 (card game asset research)"

QUERY = """
SELECT ?item ?code ?labelFr ?labelEn ?typeFr ?constFr ?dist ?distUnitLabel ?mag ?image ?links WHERE {
  %s?item p:P528 ?st . ?st ps:P528 ?code ; pq:P972 wd:%s .
  OPTIONAL { ?item rdfs:label ?labelFr FILTER(LANG(?labelFr) = "fr") }
  OPTIONAL { ?item rdfs:label ?labelEn FILTER(LANG(?labelEn) = "en") }
  OPTIONAL { ?item wdt:P31 ?type . ?type rdfs:label ?typeFr FILTER(LANG(?typeFr) = "fr") }
  OPTIONAL { ?item wdt:P59 ?const . ?const rdfs:label ?constFr FILTER(LANG(?constFr) = "fr") }
  OPTIONAL { ?item p:P2583 ?ds . ?ds psv:P2583 ?dv . ?dv wikibase:quantityAmount ?dist ; wikibase:quantityUnit ?du .
             ?du rdfs:label ?distUnitLabel FILTER(LANG(?distUnitLabel) = "en") }
  OPTIONAL { ?item wdt:P1215 ?mag }
  OPTIONAL { ?item wdt:P18 ?image }
  OPTIONAL { ?item wikibase:sitelinks ?links }
}
"""

CHOSEN = NGC_CHOSEN if NAME == "ngc" else None
VALUES = ("VALUES ?code { %s }\n  " % " ".join('"NGC %d"' % n for n in CHOSEN)) if CHOSEN else ""

def fetch():
    # curl (comme les autres scripts) : le Python de ce PC refuse les certificats HTTPS
    url = "https://query.wikidata.org/sparql?format=json&query=" + urllib.parse.quote(QUERY % (VALUES, CAT_ID))
    r = subprocess.run(["curl", "-s", "--fail", "-A", UA, "-H", "Accept: application/sparql-results+json", url],
                       capture_output=True, timeout=150)
    if r.returncode != 0: raise SystemExit("Wikidata a refusé la requête (curl code %d)" % r.returncode)
    return json.loads(r.stdout.decode("utf-8"))["results"]["bindings"]

def num(code):
    m = re.fullmatch(CODE_RE, code.strip())
    return int(m.group(1)) if m else None

rows = [{k: b[k]["value"] for k in b} for b in fetch()]
rows = [(num(v.get("code", "")), v) for v in rows]
rows = [(n, v) for n, v in rows if n is not None and 1 <= n <= COUNT]
# Un élément qui porte deux numéros (ex. la Nébuleuse du Voile entière pour C33 et C34) est ignoré
# quand ces numéros ont leur propre élément.
nums_of = {}
for n, v in rows: nums_of.setdefault(v["item"], set()).add(n)
own = {n for n, v in rows if len(nums_of[v["item"]]) == 1}
objs = {}
for n, v in rows:
    if len(nums_of[v["item"]]) > 1 and n in own: continue
    o = objs.setdefault(n, {NAME: n, "wikidata": v["item"].rsplit("/", 1)[-1], "types": [], "images": []})
    if KEY: o["key"] = KEY % n
    for k in ("labelFr", "labelEn", "constFr", "mag", "links"):
        if k in v and k not in o: o[k] = v[k]
    if "dist" in v and "dist" not in o: o["dist"], o["distUnit"] = v["dist"], v.get("distUnitLabel", "")
    if "typeFr" in v and v["typeFr"] not in o["types"]: o["types"].append(v["typeFr"])
    if "image" in v and v["image"] not in o["images"]: o["images"].append(v["image"])

for n, f in PHOTO_FIX.items():
    objs[n]["images"] = ["http://commons.wikimedia.org/wiki/Special:FilePath/" + urllib.parse.quote(f)]
result = [objs[k] for k in sorted(objs)]
json.dump(result, open(OUT, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
missing = [n for n in (CHOSEN or range(1, COUNT + 1)) if n not in objs]
print(len(result), "objets ->", OUT)
print("manquants :", missing)
print("sans photo :", [o[NAME] for o in result if not o["images"]])
