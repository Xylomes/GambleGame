# Récupère les 88 constellations officielles (UAI) depuis Wikidata (données libres, CC0)
# et les écrit dans Tools/CardData/catalog_constellations.json (une étape avant les cartes).
# Utilisation (depuis la racine du projet) :  python -I Tools/CardData/fetch_constellations.py
# puis : check_licenses.py (licences des photos), download_photos.py constellations, build_cards.py
#
# Chaque constellation est repérée par son abréviation officielle (P1813, ex. « Ori ») → clé stable constellation:ori.
# Pour chacune : nom français, nom latin (P1448), surface en degrés carrés (P2046), photo (P18 : presque toutes
# de la même série, ciel nocturne avec les lignes de la constellation), découvreur (P61) et date (P575)
# pour les constellations modernes, nombre de langues Wikipédia (= célébrité → rareté).
import json, os, subprocess, urllib.parse

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "catalog_constellations.json")
UA = "CielProfondCardTool/0.1 (card game asset research)"

# Les 88 abréviations officielles de l'UAI
ABBR = """And Ant Aps Aqr Aql Ara Ari Aur Boo Cae Cam Cnc CVn CMa CMi Cap Car Cas Cen Cep Cet Cha Cir Col Com CrA CrB Crv
Crt Cru Cyg Del Dor Dra Equ Eri For Gem Gru Her Hor Hya Hyi Ind Lac Leo LMi Lep Lib Lup Lyn Lyr Men Mic Mon Mus Nor Oct
Oph Ori Pav Peg Per Phe Pic Psc PsA Pup Pyx Ret Sge Sgr Sco Scl Sct Ser Sex Tau Tel Tri TrA Tuc UMa UMi Vel Vir Vol Vul""".split()
assert len(ABBR) == 88

# Photos choisies à la main quand celle de Wikidata ne va pas (rempli après la planche-contact)
PHOTO_FIX = {"constellation:cnc": "CancerCC.jpg",   # Wikidata en a deux : on garde celle de la même série que les autres
             "constellation:cyg": "CygnusCC.jpg"}  # Wikidata : un paysage de montagne d'une autre série

QUERY = """
SELECT ?item ?ab ?labelFr ?labelEn ?latin ?area ?image ?links ?discFr ?date WHERE {
  VALUES ?type { wd:Q8928 wd:Q4193029 }   # constellation, constellation du zodiaque (le Cancer n'a que la 2e)
  ?item wdt:P31 ?type ; wdt:P1813 ?ab .
  FILTER(STR(?ab) IN (%s))
  OPTIONAL { ?item rdfs:label ?labelFr FILTER(LANG(?labelFr) = "fr") }
  OPTIONAL { ?item rdfs:label ?labelEn FILTER(LANG(?labelEn) = "en") }
  OPTIONAL { ?item wdt:P1448 ?latin }
  OPTIONAL { ?item wdt:P2046 ?area }
  OPTIONAL { ?item wdt:P18 ?image }
  OPTIONAL { ?item wdt:P61 ?disc . ?disc rdfs:label ?discFr FILTER(LANG(?discFr) = "fr") }
  OPTIONAL { ?item wdt:P575 ?date }
  OPTIONAL { ?item wikibase:sitelinks ?links }
}
""" % ", ".join('"%s"' % a for a in ABBR)

def fetch():
    # curl (comme les autres scripts) : le Python de ce PC refuse les certificats HTTPS
    r = subprocess.run(["curl", "-s", "--fail", "-A", UA, "-H", "Accept: application/sparql-results+json",
                        "--data-urlencode", "query=" + QUERY, "https://query.wikidata.org/sparql"],
                       capture_output=True, timeout=150)
    if r.returncode != 0: raise SystemExit("Wikidata a refusé la requête (curl code %d)" % r.returncode)
    return json.loads(r.stdout.decode("utf-8"))["results"]["bindings"]

rows = [{k: b[k]["value"] for k in b} for b in fetch()]
by_ab = {}
for v in rows:
    o = by_ab.setdefault(v["ab"], {"item": v["item"], "images": set(), "disc": set()})
    if o["item"] != v["item"]: print("ATTENTION : deux éléments pour", v["ab"], o["item"], v["item"]); continue
    for k in ("labelFr", "labelEn", "latin", "area", "links", "date"):
        if k in v: o[k] = v[k]
    if "image" in v: o["images"].add(v["image"])
    if "discFr" in v: o["disc"].add(v["discFr"])

result = []
for ab in ABBR:
    o = by_ab.get(ab)
    if o is None: print("INTROUVABLE :", ab); continue
    key = "constellation:" + ab.lower()
    images = sorted(o["images"])
    if key in PHOTO_FIX: images = ["http://commons.wikimedia.org/wiki/Special:FilePath/" + urllib.parse.quote(PHOTO_FIX[key])]
    result.append({
        "key": key, "abbr": ab, "wikidata": o["item"].rsplit("/", 1)[-1],
        "labelFr": o.get("labelFr"), "labelEn": o.get("labelEn"), "latin": o.get("latin"),
        "area": o.get("area"), "links": o.get("links", "0"),
        "images": images, "discoverer": sorted(o["disc"]), "date": o.get("date", "")[:10],
    })

json.dump(result, open(OUT, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print(len(result), "constellations ->", OUT)
print("sans photo :", [o["key"] for o in result if not o["images"]])
print("plusieurs photos :", [o["key"] for o in result if len(o["images"]) > 1])
print("sans surface :", [o["key"] for o in result if not o["area"]])
