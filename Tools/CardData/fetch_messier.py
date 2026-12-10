# Récupère les 110 objets du catalogue de Messier depuis Wikidata (données libres, CC0)
# et les écrit dans Tools/CardData/catalog_messier.json (une étape avant les cartes).
# Utilisation (depuis la racine du projet) :  python -I Tools/CardData/fetch_messier.py
#
# Pour chaque objet : numéro Messier, nom français, type (galaxie, nébuleuse, amas...), constellation,
# distance, magnitude, photo Wikimedia Commons (P18), et nombre de langues Wikipédia (= célébrité → rareté).
import json, os, re, subprocess, urllib.parse

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "catalog_messier.json")
UA = "CielProfondCardTool/0.1 (card game asset research)"

QUERY = """
SELECT ?item ?code ?labelFr ?labelEn ?typeFr ?constFr ?dist ?distUnitLabel ?mag ?image ?links WHERE {
  ?item p:P528 ?st . ?st ps:P528 ?code ; pq:P972 wd:Q14530 .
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
    url = "https://query.wikidata.org/sparql?format=json&query=" + urllib.parse.quote(QUERY)
    r = subprocess.run(["curl", "-s", "--fail", "-A", UA, "-H", "Accept: application/sparql-results+json", url],
                       capture_output=True, timeout=150)
    if r.returncode != 0: raise SystemExit("Wikidata a refusé la requête (curl code %d)" % r.returncode)
    return json.loads(r.stdout.decode("utf-8"))["results"]["bindings"]

def num(code):
    m = re.fullmatch(r"M\s*(\d+)", code.strip())
    return int(m.group(1)) if m else None

objs = {}
for b in fetch():
    v = {k: b[k]["value"] for k in b}
    n = num(v.get("code", ""))
    if n is None or not 1 <= n <= 110: continue
    o = objs.setdefault(n, {"messier": n, "wikidata": v["item"].rsplit("/", 1)[-1], "types": [], "images": []})
    for k in ("labelFr", "labelEn", "constFr", "mag", "links"):
        if k in v and k not in o: o[k] = v[k]
    if "dist" in v and "dist" not in o: o["dist"], o["distUnit"] = v["dist"], v.get("distUnitLabel", "")
    if "typeFr" in v and v["typeFr"] not in o["types"]: o["types"].append(v["typeFr"])
    if "image" in v and v["image"] not in o["images"]: o["images"].append(v["image"])

result = [objs[k] for k in sorted(objs)]
json.dump(result, open(OUT, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
missing = [n for n in range(1, 111) if n not in objs]
print(len(result), "objets ->", OUT)
print("manquants :", missing)
print("sans photo :", [o["messier"] for o in result if not o["images"]])
