# Récupère les étoiles célèbres depuis Wikidata (données libres, CC0) et les écrit dans Tools/CardData/catalog_stars.json.
# Utilisation (depuis la racine du projet) :  python -I Tools/CardData/fetch_stars.py
# Puis :  python -I Tools/CardData/check_licenses.py Tools/CardData/catalog_stars.json
#         python -I Tools/CardData/download_photos.py stars grandes   puis   python -I Tools/CardData/download_photos.py stars
#
# Les étoiles sont choisies à la main (liste STARS ci-dessous) et retrouvées par le titre de leur page Wikipédia anglaise
# (plus sûr qu'un nom : « Pollux » ou « Castor » désignent aussi autre chose). Nom français, famille, stats et phrase :
# écrits à la main dans build_cards.py (table STARS). Ici : photo (P18) et célébrité (nombre de langues Wikipédia).
import json, os, subprocess, urllib.parse

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "catalog_stars.json")
UA = "CielProfondCardTool/0.1 (card game asset research)"

# clé stable (star:<nom>) -> titre de la page Wikipédia anglaise
STARS = {
    "sirius": "Sirius", "betelgeuse": "Betelgeuse", "polaris": "Polaris", "vega": "Vega", "rigel": "Rigel",
    "proxima-centauri": "Proxima Centauri", "alpha-centauri": "Alpha Centauri", "antares": "Antares",
    "aldebaran": "Aldebaran", "arcturus": "Arcturus", "canopus": "Canopus", "altair": "Altair", "deneb": "Deneb",
    "eta-carinae": "Eta Carinae", "capella": "Capella", "procyon": "Procyon", "spica": "Spica", "regulus": "Regulus",
    "pollux": "Pollux (star)", "castor": "Castor (star)", "fomalhaut": "Fomalhaut", "mizar": "Mizar", "methuselah": "HD 140283",
    "mira": "Mira", "barnard": "Barnard's Star", "vy-cma": "VY Canis Majoris", "achernar": "Achernar",
    "bellatrix": "Bellatrix", "alnitak": "Alnitak", "alnilam": "Alnilam", "mintaka": "Mintaka", "v838-mon": "V838 Monocerotis",
    "wr124": "WR 124", "albireo": "Albireo", "gamma-cas": "Gamma Cassiopeiae", "alioth": "Alioth", "alkaid": "Alkaid",
    "alcor": "Alcor (star)", "rs-pup": "RS Puppis", "hadar": "Beta Centauri", "acrux": "Acrux", "mimosa": "Mimosa (star)",
    "thuban": "Thuban", "zeta-oph": "Zeta Ophiuchi", "pistol-star": "Pistol Star", "r136a1": "R136a1", "rho-cas": "Rho Cassiopeiae",
    "epsilon-eridani": "Epsilon Eridani", "uy-scuti": "UY Scuti", "tabby": "Tabby's Star",
}
# Photos de Wikidata remplacées après la planche-contact (schéma, courbe de lumière, dessin d'artiste...) : clé -> fichier Commons
# (choisies le 20/12/2026 : vues grand champ de l'ESO, série « DSS » de Commons, sinon la meilleure photo de l'étoile)
PHOTO_FIX = {
    "achernar": "Achernar DSS.png",
    "acrux": "Wide-field view of part of the Coalsack Nebula.jpg",
    "albireo": "Albireo double star.jpg",
    "alcor": "Mizar and Alcor - March 26 2022 (51964886084).jpg",
    "aldebaran": "Aldebaran DSS.png",
    "alioth": "Alioth DSS.png",
    "alkaid": "Eta Ursae Majoris.jpg",
    "alnilam": "Alnilam DSS.png",
    "alnitak": "Alnitak, Sigma Orionis, B33 and the Flame Nebula (55650591988).jpg",
    "alpha-centauri": "The bright star Alpha Centauri and its surroundings.jpg",
    "altair": "Altair, Tarazed and Alshain.jpg",
    "antares": "Antares and the Rho Ophiuchus Region.jpg",
    "arcturus": "Arcturus DSS.png",
    "barnard": "Widefield image of the sky around Barnard’s Star showing its motion.jpg",
    "bellatrix": "Bellatrix DSS.png",
    "betelgeuse": "Digitized Sky Survey Image of Betelgeuse.jpg",
    "canopus": "Canopus.jpg",
    "capella": "Capella DSS.png",
    "castor": "Castor DSS.png",
    "deneb": "Deneb DSS.png",
    "epsilon-eridani": "Epsilon Eridani ALMA Image.png",
    "eta-carinae": "EtaCarinae.jpg",
    "fomalhaut": "Wide-field view of the sky around the bright star Fomalhaut (eso1216c).jpg",
    "hadar": "Alpha Centauri and Beta Centauri (centaurus-ch17-bardon-cc).jpg",
    "mimosa": "Digitized Sky Survey 2 Image of NGC 4755.jpg",
    "mintaka": "Mintaka DSS.png",
    "mira": "Mira lives up to its name (potw2647a).jpg",
    "mizar": "Thomas Bresson - Mizar + Alcor (by).jpg",
    "polaris": "Integrated Flux Nebula Surrounding Polaris - Kush Chandaria.jpg",
    "pollux": "Pollux 64x10s ISO 500 Antilla Triband SQM 19.1 Bortle 8 Kopie.png",
    "procyon": "Procyon - through a small telescope.jpg",
    "proxima-centauri": "New shot of Proxima Centauri, our nearest neighbour.jpg",
    "r136a1": "Noirlab2220a Sharpest Image Ever of R136a1, Largest Known Star.jpg",
    "regulus": "Regulus DSS.png",
    "rigel": "Rigel & IC 2118 (Orion - Eridanus) (Giuseppe Donatiello).jpg",
    "sirius": "Sirius A and B Hubble photo.jpg",
    "spica": "Spica DSS.png",
    "tabby": "KIC8462852BlueSquare&NearbyStars-20180603.jpg",
    "thuban": "Alpha Draconis.jpg",
    "uy-scuti": "UY Scuti zoomed in, DSS2 survey, 2003.png",
    "vega": "Vega DSS.png",
    "vy-cma": "Wide-field view of the sky around VY Canis Majoris (eso1546c).jpg",
}

QUERY = """
SELECT ?title ?item ?labelFr ?image ?links WHERE {
  VALUES ?title { %s }
  ?article schema:about ?item ; schema:isPartOf <https://en.wikipedia.org/> ; schema:name ?title .
  OPTIONAL { ?item rdfs:label ?labelFr FILTER(LANG(?labelFr) = "fr") }
  OPTIONAL { ?item wdt:P18 ?image }
  OPTIONAL { ?item wikibase:sitelinks ?links }
}
"""

def fetch():
    values = " ".join('"%s"@en' % t.replace('"', '\\"') for t in STARS.values())
    url = "https://query.wikidata.org/sparql?format=json&query=" + urllib.parse.quote(QUERY % values)
    r = subprocess.run(["curl", "-s", "--fail", "-A", UA, "-H", "Accept: application/sparql-results+json", url],
                       capture_output=True, timeout=150)
    if r.returncode != 0: raise SystemExit("Wikidata a refusé la requête (curl code %d)" % r.returncode)
    return json.loads(r.stdout.decode("utf-8"))["results"]["bindings"]

rows = {}
for b in fetch():
    t = b["title"]["value"]
    o = rows.setdefault(t, {"item": b["item"]["value"].rsplit("/", 1)[-1], "labelFr": None, "images": [], "links": 0})
    if "labelFr" in b: o["labelFr"] = b["labelFr"]["value"]
    if "links" in b: o["links"] = int(b["links"]["value"])
    if "image" in b and b["image"]["value"] not in o["images"]: o["images"].append(b["image"]["value"])

out, missing = [], []
for slug, title in STARS.items():
    o = rows.get(title)
    if not o: missing.append(title); continue
    if slug in PHOTO_FIX: o["images"] = ["http://commons.wikimedia.org/wiki/Special:FilePath/" + urllib.parse.quote(PHOTO_FIX[slug])]
    out.append({"key": "star:" + slug, "enwiki": title, **o})
json.dump(out, open(OUT, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print(len(out), "étoiles ->", OUT)
print("introuvables :", missing)
print("sans photo :", [o["key"] for o in out if not o["images"]])
