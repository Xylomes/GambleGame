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
            "caldwell": ("Q857461", r"(?:Caldwell|C)\s*(\d+)", 109, "caldwell:c%d")}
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
    108: "Caldwell 108 (50289541328).jpg"}}.get(NAME, {})
UA = "CielProfondCardTool/0.1 (card game asset research)"

QUERY = """
SELECT ?item ?code ?labelFr ?labelEn ?typeFr ?constFr ?dist ?distUnitLabel ?mag ?image ?links WHERE {
  ?item p:P528 ?st . ?st ps:P528 ?code ; pq:P972 wd:%s .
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

def fetch():
    # curl (comme les autres scripts) : le Python de ce PC refuse les certificats HTTPS
    url = "https://query.wikidata.org/sparql?format=json&query=" + urllib.parse.quote(QUERY % CAT_ID)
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
missing = [n for n in range(1, COUNT + 1) if n not in objs]
print(len(result), "objets ->", OUT)
print("manquants :", missing)
print("sans photo :", [o[NAME] for o in result if not o["images"]])
