# Récupère les engins du set « EXPLORATION » depuis Wikidata (données libres, CC0)
# et les écrit dans Tools/CardData/catalog_exploration.json (une étape avant les cartes).
# Utilisation (depuis la racine du projet) :  python -I Tools/CardData/fetch_exploration.py
# puis : check_licenses.py (licences des photos), download_photos.py exploration, build_cards.py
#
# La liste est choisie à la main (clé stable, titre de l'article Wikipédia anglais, famille).
# Pour chaque engin : nom français, photo (P18), date de lancement (P619, ou 1er vol P606 pour les fusées),
# opérateur (P137), masse (P2067), nombre de langues Wikipédia (= célébrité → rareté).
import json, os, subprocess, urllib.parse

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "catalog_exploration.json")
UA = "CielProfondCardTool/0.1 (card game asset research)"

# (clé stable — ne jamais la changer, titre Wikipédia anglais, famille affichée sur la carte)
ITEMS = [
 # Premiers pas et missions habitées
 ("explo:sputnik-1", "Sputnik 1", "Satellite"),
 ("explo:sputnik-2", "Sputnik 2", "Satellite"),
 ("explo:explorer-1", "Explorer 1", "Satellite"),
 ("explo:vostok-1", "Vostok 1", "Mission habitée"),
 ("explo:apollo-8", "Apollo 8", "Mission habitée"),
 ("explo:apollo-11", "Apollo 11", "Mission habitée"),
 ("explo:apollo-13", "Apollo 13", "Mission habitée"),
 ("explo:apollo-lm", "Apollo Lunar Module", "Vaisseau habité"),
 ("explo:lunar-rover", "Lunar Roving Vehicle", "Véhicule lunaire"),
 ("explo:space-shuttle", "Space Shuttle", "Vaisseau habité"),
 ("explo:soyuz-spacecraft", "Soyuz (spacecraft)", "Vaisseau habité"),
 ("explo:crew-dragon", "SpaceX Dragon 2", "Vaisseau habité"),
 ("explo:orion", "Orion (spacecraft)", "Vaisseau habité"),
 ("explo:artemis-1", "Artemis I", "Mission"),
 ("explo:shenzhou-5", "Shenzhou 5", "Mission habitée"),
 # Stations spatiales
 ("explo:salyut-1", "Salyut 1", "Station spatiale"),
 ("explo:skylab", "Skylab", "Station spatiale"),
 ("explo:mir", "Mir", "Station spatiale"),
 ("explo:iss", "International Space Station", "Station spatiale"),
 ("explo:tiangong", "Tiangong space station", "Station spatiale"),
 # Fusées
 ("explo:r7", "R-7 Semyorka", "Fusée"),
 ("explo:saturn-v", "Saturn V", "Fusée"),
 ("explo:soyuz-rocket", "Soyuz (rocket family)", "Fusée"),
 ("explo:ariane-5", "Ariane 5", "Fusée"),
 ("explo:ariane-6", "Ariane 6", "Fusée"),
 ("explo:falcon-9", "Falcon 9", "Fusée"),
 ("explo:falcon-heavy", "Falcon Heavy", "Fusée"),
 ("explo:starship", "SpaceX Starship", "Fusée"),
 ("explo:sls", "Space Launch System", "Fusée"),
 ("explo:long-march-5", "Long March 5", "Fusée"),
 # Télescopes spatiaux
 ("explo:hubble", "Hubble Space Telescope", "Télescope spatial"),
 ("explo:jwst", "James Webb Space Telescope", "Télescope spatial"),
 ("explo:spitzer", "Spitzer Space Telescope", "Télescope spatial"),
 ("explo:chandra", "Chandra X-ray Observatory", "Télescope spatial"),
 ("explo:kepler", "Kepler space telescope", "Télescope spatial"),
 ("explo:tess", "Transiting Exoplanet Survey Satellite", "Télescope spatial"),
 ("explo:gaia", "Gaia (spacecraft)", "Télescope spatial"),
 ("explo:planck", "Planck (spacecraft)", "Télescope spatial"),
 ("explo:herschel", "Herschel Space Observatory", "Télescope spatial"),
 ("explo:euclid", "Euclid (space telescope)", "Télescope spatial"),
 ("explo:soho", "Solar and Heliospheric Observatory", "Observatoire solaire"),
 # Sondes
 ("explo:luna-2", "Luna 2", "Sonde spatiale"),
 ("explo:luna-9", "Luna 9", "Sonde spatiale"),
 ("explo:mariner-4", "Mariner 4", "Sonde spatiale"),
 ("explo:mariner-10", "Mariner 10", "Sonde spatiale"),
 ("explo:venera-7", "Venera 7", "Sonde spatiale"),
 ("explo:pioneer-10", "Pioneer 10", "Sonde spatiale"),
 ("explo:pioneer-11", "Pioneer 11", "Sonde spatiale"),
 ("explo:voyager-1", "Voyager 1", "Sonde spatiale"),
 ("explo:voyager-2", "Voyager 2", "Sonde spatiale"),
 ("explo:giotto", "Giotto (spacecraft)", "Sonde spatiale"),
 ("explo:galileo", "Galileo (spacecraft)", "Sonde spatiale"),
 ("explo:ulysses", "Ulysses (spacecraft)", "Sonde spatiale"),
 ("explo:cassini", "Cassini–Huygens", "Sonde spatiale"),
 ("explo:messenger", "MESSENGER", "Sonde spatiale"),
 ("explo:new-horizons", "New Horizons", "Sonde spatiale"),
 ("explo:rosetta", "Rosetta (spacecraft)", "Sonde spatiale"),
 ("explo:philae", "Philae (spacecraft)", "Atterrisseur"),
 ("explo:dawn", "Dawn (spacecraft)", "Sonde spatiale"),
 ("explo:juno", "Juno (spacecraft)", "Sonde spatiale"),
 ("explo:hayabusa2", "Hayabusa2", "Sonde spatiale"),
 ("explo:osiris-rex", "OSIRIS-REx", "Sonde spatiale"),
 ("explo:parker", "Parker Solar Probe", "Sonde spatiale"),
 ("explo:bepicolombo", "BepiColombo", "Sonde spatiale"),
 ("explo:dart", "Double Asteroid Redirection Test", "Sonde spatiale"),
 ("explo:juice", "Jupiter Icy Moons Explorer", "Sonde spatiale"),
 ("explo:europa-clipper", "Europa Clipper", "Sonde spatiale"),
 # Sur Mars, la Lune et ailleurs
 ("explo:lunokhod-1", "Lunokhod 1", "Rover"),
 ("explo:viking-1", "Viking 1", "Atterrisseur"),
 ("explo:sojourner", "Sojourner (rover)", "Rover"),
 ("explo:spirit", "Spirit (rover)", "Rover"),
 ("explo:opportunity", "Opportunity (rover)", "Rover"),
 ("explo:curiosity", "Curiosity (rover)", "Rover"),
 ("explo:insight", "InSight", "Atterrisseur"),
 ("explo:perseverance", "Perseverance (rover)", "Rover"),
 ("explo:ingenuity", "Ingenuity (helicopter)", "Hélicoptère"),
 ("explo:zhurong", "Zhurong (rover)", "Rover"),
 ("explo:chandrayaan-3", "Chandrayaan-3", "Mission"),
]

# Photos choisies à la main quand celle de Wikidata ne va pas (dessin, timbre, trop petite, format WebP illisible par Unity)
PHOTO_FIX = {
 "explo:r7": "Vostok-K Carrier Rocket – VDNKh, Moscow (38921927071).jpg",
 "explo:saturn-v": "Apollo 11 Launch2.jpg",
 "explo:venera-7": "Venera-7 spuskaemiy apparat.jpg",
 "explo:vostok-1": "Vostok 1 after landing.jpg",
 "explo:herschel": "Celebrating Herschel's legacy ESA383761.jpg",
 "explo:salyut-1": "Salyut 1 and Soyuz drawing.png",
 "explo:chandrayaan-3": "Chandrayaan 3 Vikram lander stereo (53167467822) crop.png",
}

def get(params):
    # curl (comme les autres scripts) : le Python de ce PC refuse les certificats HTTPS
    url = "https://www.wikidata.org/w/api.php?" + urllib.parse.urlencode(dict(params, format="json"))
    r = subprocess.run(["curl", "-s", "--fail", "-A", UA, url], capture_output=True, timeout=120)
    if r.returncode != 0: raise SystemExit("Wikidata a refusé la requête (curl code %d)" % r.returncode)
    return json.loads(r.stdout.decode("utf-8"))

def claims(e, prop):
    return [c["mainsnak"]["datavalue"]["value"] for c in e.get("claims", {}).get(prop, []) if "datavalue" in c["mainsnak"]]

def fetch(items, photo_fix, out):  # aussi utilisé par fetch_solar.py
    # 1) Les engins (50 titres max par requête)
    ents = {}
    for i in range(0, len(items), 50):
        data = get({"action": "wbgetentities", "sites": "enwiki", "titles": "|".join(t for _, t, _ in items[i:i + 50]),
                    "props": "labels|claims|sitelinks", "languages": "fr|en"})
        if "entities" not in data: raise SystemExit("Wikidata : " + json.dumps(data.get("error", data))[:300])
        for e in data["entities"].values():
            if "missing" in e: continue
            ents[e["sitelinks"]["enwiki"]["title"]] = e

    # 2) Les noms français des opérateurs (NASA, ESA, Roscosmos...)
    ops = sorted({v["id"] for e in ents.values() for v in claims(e, "P137")})
    oplabel = {}
    for i in range(0, len(ops), 50):
        for q, e in get({"action": "wbgetentities", "ids": "|".join(ops[i:i + 50]), "props": "labels", "languages": "fr|en"})["entities"].items():
            l = e.get("labels", {}); oplabel[q] = (l.get("fr") or l.get("en") or {}).get("value", "")

    result, missing = [], []
    for key, title, family in items:
        e = ents.get(title.replace("_", " "))
        if e is None: missing.append(title); continue
        l = e.get("labels", {})
        date = (claims(e, "P619") or claims(e, "P606") or claims(e, "P575") or [{}])[0].get("time", "")  # lancement, 1er vol, découverte
        mass = claims(e, "P2067")
        result.append({
            "key": key, "family": family, "wikidata": e["id"], "enwiki": title,
            "labelFr": l.get("fr", {}).get("value"), "labelEn": l.get("en", {}).get("value"),
            "links": str(len(e.get("sitelinks", {}))),
            "images": ["http://commons.wikimedia.org/wiki/Special:FilePath/" + urllib.parse.quote(f)
                       for f in ([photo_fix[key]] if key in photo_fix else claims(e, "P18"))],
            "date": date[1:11] if date else "",          # "+1957-10-04T00:00:00Z" -> "1957-10-04"
            "operators": [oplabel.get(v["id"], "") for v in claims(e, "P137")],
            "mass": [{"amount": m["amount"], "unit": m["unit"].rsplit("/", 1)[-1]} for m in mass],
            "timeInSpace": [{"amount": m["amount"], "unit": m["unit"].rsplit("/", 1)[-1]} for m in claims(e, "P2873")],  # astronautes
        })

    json.dump(result, open(out, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print(len(result), "engins ->", out)
    print("introuvables :", missing)
    print("sans photo :", [o["key"] for o in result if not o["images"]])

if __name__ == "__main__":
    fetch(ITEMS, PHOTO_FIX, OUT)
