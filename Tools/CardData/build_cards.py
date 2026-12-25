# Fabrique Assets/Resources/Cards/cards.json à partir de la liste ci-dessous + credits.json (photos).
# Utilisation (depuis la racine du projet) :  python -P Tools/CardData/build_cards.py
#
# Règles :
# - "key" est l'identifiant STABLE de la carte (stocké dans la sauvegarde) : ne jamais le changer.
# - L'ordre de la liste donne le numéro de la carte (#01, #02...).
# - Les phrases (flavor) sont écrites par nous : ne pas recopier Wikipédia.
import json, os

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "Assets", "Resources", "Cards", "cards.json")

SET = "SYSTÈME SOLAIRE"

# (key, nom, famille, rareté, visuel de secours, couleur1, couleur2, taille, phrase, [(stat, valeur)...], crédit photo)
CARDS = [
 ("star:sun", "Soleil", "Étoile", "Supernova", "Star", "FFB347", "FF5A1F", 1.0,
  "Chaque seconde, il transforme 4 millions de tonnes de matière en lumière.",
  [("Diamètre", "1 392 700 km"), ("Surface", "5 500 °C"), ("Âge", "4,6 milliards d'années")], "NASA / SDO (AIA)"),
 ("planet:mercury", "Mercure", "Planète", "Stellaire", "Planet", "9E9A96", "5E5A57", 0.45,
  "Le jour, on y cuit. La nuit, on y gèle. Aucun manteau n'est prévu pour ça.",
  [("Distance au Soleil", "58 millions de km"), ("Diamètre", "4 879 km"), ("Une année", "88 jours")], "NASA / JHU APL / Carnegie Institution"),
 ("planet:venus", "Vénus", "Planète", "Stellaire", "Planet", "F1DDB0", "C9A36B", 0.7,
  "Sous ses nuages d'acide, il fait plus chaud que dans un four à pizza.",
  [("Distance au Soleil", "108 millions de km"), ("Diamètre", "12 104 km"), ("Surface", "465 °C")], "NASA / JPL-Caltech (Mariner 10)"),
 ("planet:earth", "Terre", "Planète", "Supernova", "Ocean", "2E7FD6", "3FA35B", 0.75,
  "La seule planète connue où quelqu'un collectionne des cartes de planètes.",
  [("Distance au Soleil", "150 millions de km"), ("Diamètre", "12 742 km"), ("Lunes", "1")], "NASA / équipage d'Apollo 17"),
 ("moon:moon", "Lune", "Lune de la Terre", "Supernova", "Moon", "C8C8C8", "7A7A7A", 0.6,
  "Douze humains ont marché sur elle. Leurs traces de pas y sont toujours.",
  [("Distance à la Terre", "384 400 km"), ("Diamètre", "3 474 km"), ("Premiers pas", "1969")], "NASA / GSFC / Arizona State University (LRO)"),
 ("planet:mars", "Mars", "Planète", "Nébuleuse", "Planet", "C1440E", "7A2A10", 0.6,
  "Sa poussière rouge cache le plus haut volcan du système solaire.",
  [("Distance au Soleil", "228 millions de km"), ("Diamètre", "6 779 km"), ("Lunes", "2")], "NASA / USGS (Viking)"),
 ("moon:phobos", "Phobos", "Lune de Mars", "Poussière", "Asteroid", "8A7564", "4A3D33", 0.5,
  "Elle se rapproche de Mars un peu chaque année. Un jour, elle se brisera.",
  [("Diamètre", "22 km"), ("Tour de Mars", "7 h 39"), ("Découverte", "1877")], "NASA / JPL-Caltech / University of Arizona (HiRISE)"),
 ("moon:deimos", "Déimos", "Lune de Mars", "Poussière", "Asteroid", "B09A85", "5E4F42", 0.4,
  "Si petite qu'on pourrait en faire le tour à vélo dans la journée.",
  [("Diamètre", "12 km"), ("Tour de Mars", "30 h"), ("Découverte", "1877")], "NASA / JPL / University of Arizona (HiRISE)"),
 ("dwarf:ceres", "Cérès", "Planète naine", "Lunaire", "Moon", "8E8A85", "4E4B48", 0.5,
  "La reine de la ceinture d'astéroïdes porte des taches de sel brillantes.",
  [("Distance au Soleil", "414 millions de km"), ("Diamètre", "940 km"), ("Découverte", "1801")], "NASA / JPL-Caltech / UCLA / MPS / DLR / IDA (Dawn)"),
 ("planet:jupiter", "Jupiter", "Planète", "Nébuleuse", "GasGiant", "D8B48A", "A0623A", 1.0,
  "Sa Grande Tache rouge est une tempête plus large que la Terre.",
  [("Distance au Soleil", "778 millions de km"), ("Diamètre", "139 820 km"), ("Lunes connues", "plus de 90")], "NASA / ESA / STScI (Hubble, OPAL)"),
 ("moon:io", "Io", "Lune de Jupiter", "Lunaire", "Lava", "E8D36A", "C2702E", 0.6,
  "Le monde le plus volcanique connu : ses volcans ne s'arrêtent jamais.",
  [("Diamètre", "3 643 km"), ("Volcans actifs", "plus de 400"), ("Découverte", "1610")], "NASA / JPL / University of Arizona (Galileo)"),
 ("moon:europa", "Europe", "Lune de Jupiter", "Lunaire", "Moon", "D9C7A8", "8B5A3C", 0.55,
  "Sous sa glace dort un océan plus grand que tous ceux de la Terre.",
  [("Diamètre", "3 122 km"), ("Surface", "-160 °C"), ("Découverte", "1610")], "NASA / JPL / DLR (Galileo)"),
 ("moon:ganymede", "Ganymède", "Lune de Jupiter", "Lunaire", "Moon", "9A8F86", "5C534D", 0.7,
  "La plus grande lune du système solaire. Plus grande que Mercure !",
  [("Diamètre", "5 268 km"), ("Rang", "plus grande lune"), ("Découverte", "1610")], "NASA / JPL (Galileo)"),
 ("moon:callisto", "Callisto", "Lune de Jupiter", "Lunaire", "Moon", "6E625A", "3A332F", 0.65,
  "Couverte de cratères du sol au plafond : rien n'a effacé son passé.",
  [("Diamètre", "4 821 km"), ("Âge de sa surface", "4 milliards d'années"), ("Découverte", "1610")], "NASA / JPL / DLR (Galileo)"),
 ("planet:saturn", "Saturne", "Planète", "Nébuleuse", "Ringed", "E3CB8F", "A98550", 0.9,
  "Ses anneaux sont faits de milliards de glaçons qui dansent en rond.",
  [("Distance au Soleil", "1,43 milliard de km"), ("Diamètre", "116 460 km"), ("Lunes connues", "plus de 270")], "NASA / JPL-Caltech / SSI (Cassini), couleurs G. Ugarkovic"),
 ("moon:mimas", "Mimas", "Lune de Saturne", "Poussière", "Moon", "BDBDBD", "6E6E6E", 0.45,
  "Un cratère géant lui donne un air de station spatiale de film.",
  [("Diamètre", "396 km"), ("Cratère Herschel", "130 km"), ("Découverte", "1789")], "NASA / JPL / Space Science Institute (Cassini)"),
 ("moon:enceladus", "Encelade", "Lune de Saturne", "Lunaire", "Moon", "F2F6FA", "A9C4D8", 0.5,
  "Ses geysers crachent de l'eau salée jusque dans l'espace.",
  [("Diamètre", "504 km"), ("Surface", "-200 °C"), ("Découverte", "1789")], "NASA / JPL / Space Science Institute (Cassini)"),
 ("moon:rhea", "Rhéa", "Lune de Saturne", "Poussière", "Moon", "C9C9C9", "7A7A7A", 0.55,
  "Une boule de glace et de roche, aussi froide qu'un congélateur géant.",
  [("Diamètre", "1 527 km"), ("Surface", "-200 °C"), ("Découverte", "1672")], "NASA / JPL / Space Science Institute (Cassini)"),
 ("moon:titan", "Titan", "Lune de Saturne", "Stellaire", "Ocean", "E0A848", "9A6A22", 0.7,
  "Il y pleut du méthane sur des lacs de méthane. Ambiance garantie.",
  [("Diamètre", "5 150 km"), ("Atmosphère", "plus épaisse que la nôtre"), ("Découverte", "1655")], "NASA / JPL-Caltech / Space Science Institute (Cassini)"),
 ("moon:iapetus", "Japet", "Lune de Saturne", "Poussière", "Moon", "D8D2C8", "3A2E26", 0.55,
  "Une face blanche comme la neige, l'autre noire comme le charbon.",
  [("Diamètre", "1 469 km"), ("Particularité", "deux couleurs"), ("Découverte", "1671")], "NASA / JPL / Space Science Institute (Cassini)"),
 ("planet:uranus", "Uranus", "Planète", "Stellaire", "GasGiant", "A8DDE3", "6FB3BE", 0.8,
  "Elle roule couchée sur le côté autour du Soleil, comme une bille.",
  [("Distance au Soleil", "2,87 milliards de km"), ("Diamètre", "50 724 km"), ("Inclinaison", "98°")], "NASA / JPL (Voyager 2), couleurs Ardenau4"),
 ("moon:miranda", "Miranda", "Lune d'Uranus", "Poussière", "Moon", "B5B5B5", "6A6A6A", 0.45,
  "Elle abrite une falaise de 20 km de haut. Attention à la marche.",
  [("Diamètre", "472 km"), ("Plus haute falaise", "environ 20 km"), ("Découverte", "1948")], "NASA / JPL (Voyager 2), traitement T. Stryk"),
 ("moon:titania", "Titania", "Lune d'Uranus", "Poussière", "Moon", "BFB3A8", "6E655D", 0.5,
  "La plus grande lune d'Uranus porte le nom d'une reine des fées.",
  [("Diamètre", "1 577 km"), ("Rang", "plus grande lune d'Uranus"), ("Découverte", "1787")], "NASA / JPL (Voyager 2)"),
 ("planet:neptune", "Neptune", "Planète", "Stellaire", "GasGiant", "4B70DD", "2A3F9A", 0.8,
  "Les vents les plus rapides du système solaire soufflent ici.",
  [("Distance au Soleil", "4,5 milliards de km"), ("Diamètre", "49 244 km"), ("Vents", "jusqu'à 2 100 km/h")], "NASA / JPL (Voyager 2), couleurs Ardenau4"),
 ("moon:triton", "Triton", "Lune de Neptune", "Lunaire", "Moon", "D9C9C0", "9A8580", 0.6,
  "Elle tourne à l'envers autour de Neptune. Une rebelle venue d'ailleurs.",
  [("Diamètre", "2 707 km"), ("Surface", "-235 °C"), ("Découverte", "1846")], "NASA / JPL / USGS (Voyager 2)"),
 ("dwarf:pluto", "Pluton", "Planète naine", "Stellaire", "Moon", "E8D5BE", "A0705A", 0.55,
  "Elle n'est plus une planète, mais elle a un cœur de glace bien visible.",
  [("Distance au Soleil", "5,9 milliards de km"), ("Diamètre", "2 377 km"), ("Découverte", "1930")], "NASA / JHU APL / SwRI (New Horizons)"),
 ("moon:charon", "Charon", "Lune de Pluton", "Lunaire", "Moon", "B0A8A2", "6B5A55", 0.5,
  "Si grande à côté de Pluton qu'elles tournent toutes les deux en duo.",
  [("Diamètre", "1 212 km"), ("Distance à Pluton", "19 600 km"), ("Découverte", "1978")], "NASA / JHU APL / SwRI (New Horizons)"),
 ("dwarf:haumea", "Hauméa", "Planète naine", "Poussière", "Asteroid", "E6E6E6", "8A8A8A", 0.4,
  "Elle tourne si vite sur elle-même qu'elle s'est étirée comme un ballon de rugby.",
  [("Distance au Soleil", "6,5 milliards de km"), ("Une journée", "3 h 55"), ("Découverte", "2004")], "NASA / ESA (Hubble)"),
 ("dwarf:makemake", "Makémaké", "Planète naine", "Poussière", "Moon", "D9A27A", "8A5A3A", 0.4,
  "Découverte juste après Pâques, elle porte le nom d'un dieu de l'île de Pâques.",
  [("Distance au Soleil", "6,8 milliards de km"), ("Diamètre", "environ 1 430 km"), ("Découverte", "2005")], "NASA / ESA / A. Parker et M. Buie, SwRI (Hubble)"),
 ("dwarf:eris", "Éris", "Planète naine", "Poussière", "Moon", "EDEDED", "9A9A9A", 0.4,
  "C'est à cause d'elle que Pluton a perdu son titre de planète.",
  [("Distance au Soleil", "10 milliards de km"), ("Diamètre", "2 326 km"), ("Découverte", "2005")], "NASA / ESA / M. Brown, Caltech (Hubble)"),
]

credits = {c["key"]: c for c in json.load(open(os.path.join(HERE, "credits.json"), encoding="utf-8"))}

cards, keys = [], set()
for (key, name, family, rarity, visual, c1, c2, size, flavor, stats, credit) in CARDS:
    assert key not in keys, "clé en double : " + key
    keys.add(key)
    cr = credits.get(key)
    cards.append({
        "key": key, "set": SET, "name": name, "family": family, "rarity": rarity, "visual": visual,
        "c1": c1, "c2": c2, "size": size, "flavor": flavor,
        "stats": [{"label": l, "value": v} for l, v in stats],
        "photo": os.path.splitext(cr["photo"])[0] if cr else "",
        "credit": credit if cr else "",
        "license": cr["license"] if cr else "",
        "source": cr["source"] if cr else "",
    })

# ---------- Set « CIEL PROFOND » : les 110 objets de Messier, lus dans catalog_messier.json ----------
# Photos : download_photos.py messier (crédits dans credits_messier.json). Phrases : flavor_messier.json (écrites par nous).
import html, re, unicodedata
MESSIER_SET = "CIEL PROFOND"
NAMES = {7: "Amas de Ptolémée", 24: "Nuage du Sagittaire", 44: "Amas de la Crèche", 57: "Nébuleuse de l'Anneau",
         63: "Galaxie du Tournesol", 64: "Galaxie de l'Œil noir", 76: "Petite Haltère", 81: "Galaxie de Bode",
         82: "Galaxie du Cigare", 83: "Galaxie du Moulinet austral", 101: "Galaxie du Moulinet"}
FAMILY = {16: "Nébuleuse", 24: "Nuage d'étoiles", 40: "Étoile double", 73: "Astérisme", 82: "Galaxie irrégulière",
          81: "Galaxie spirale", 90: "Galaxie spirale", 101: "Galaxie spirale", 104: "Galaxie spirale", 108: "Galaxie spirale"}
# Distances fausses dans Wikidata : M95 309,8 pc (en vrai ~33 millions d'a.-l.), M104 13 Mpc (en vrai ~31 millions d'a.-l.)
DIST_FIX = {95: (33e6, "light-year"), 104: (31e6, "light-year")}
# famille -> (visuel de secours, couleur1, couleur2)
LOOK = {"Galaxie": ("Galaxy", "9FB8FF", "3A4A9A"), "Nébuleuse": ("Nebula", "FF6FA8", "5A2A8A"),
        "Reste": ("Nebula", "FF9A5A", "7A2A2A"), "Amas globulaire": ("Star", "FFE9B0", "8A6A30"),
        "Amas ouvert": ("Star", "BFD8FF", "3A5A9A"), "": ("Star", "D8D8FF", "4A4A7A")}
TO_LY = {"light-year": 1, "parsec": 3.26156, "kiloparsec": 3261.56, "megaparsec": 3.26156e6}

def m_family(m, types, fix=None):  # fix : familles écrites à la main (FAMILY pour Messier)
    fix = FAMILY if fix is None else fix
    if m in fix: return fix[m]
    t = " ".join(types)
    for word, fam in [("naine", "Galaxie naine"), ("spirale", "Galaxie spirale"), ("elliptique", "Galaxie elliptique"),
                      ("lenticulaire", "Galaxie lenticulaire"), ("globulaire", "Amas globulaire"), ("amas ouvert", "Amas ouvert"),
                      ("planétaire", "Nébuleuse planétaire"), ("supernova", "Reste de supernova"), ("nébuleuse", "Nébuleuse"),
                      ("région HII", "Nébuleuse")]:
        if word in t: return fam
    raise ValueError("type inconnu pour l'objet %d : %s" % (m, t))

def m_distance(m, o, fix=None):  # fix : distances corrigées (DIST_FIX pour Messier)
    d, unit = (DIST_FIX if fix is None else fix).get(m) or (o.get("dist"), o.get("distUnit"))
    if not d: return None
    ly = float(d) * TO_LY[unit]
    if ly >= 1e6:
        mil = round(ly / 1e6, 1)   # « million » reste au singulier sous 2 : 1,6 million, 2 millions
        return ("%.1f" % mil).replace(".0", "").replace(".", ",") + (" million" if mil < 2 else " millions") + " d'a.-l."
    return "{:,} a.-l.".format(int(round(ly, -1 if ly < 1000 else -2))).replace(",", " ")

def clean(s):
    return re.sub(r"\s+", " ", html.unescape(re.sub(r"<[^>]+>", "", s or ""))).strip()

def load(name, default=None):  # fichier de Tools/CardData (default si absent, ex. crédits pas encore téléchargés)
    path = os.path.join(HERE, name)
    return json.load(open(path, encoding="utf-8")) if os.path.exists(path) or default is None else default

def rarities(ranked, counts):  # counts = nombre de Supernova, Nébuleuse, Stellaire, Lunaire (le reste : Poussière)
    names, out, i = ["Supernova", "Nébuleuse", "Stellaire", "Lunaire"], {}, 0
    for name, n in zip(names, counts):
        for o in ranked[i:i + n]: out[id(o)] = name
        i += n
    for o in ranked[i:]: out[id(o)] = "Poussière"
    return out

photos_dir = os.path.join(os.path.dirname(OUT), "Photos")

def photo_credit(credits, key):  # crédit de la photo, seulement si elle est bien dans Resources/Cards/Photos
    cr = credits.get(key)
    return cr if cr and os.path.exists(os.path.join(photos_dir, cr["photo"])) else None

# ---------- Suite du set « SYSTÈME SOLAIRE » : autres lunes, astéroïdes, comètes (catalog_solar.json, fetch_solar.py) ----------
# Photos : download_photos.py solar (crédits dans credits_solar.json). Nom, rareté, stats et phrase écrits à la main ci-dessous
# (la célébrité Wikipédia favorise les vieilles lunes et astéroïdes : rareté choisie à la main, 1 / 2 / 5 / 12, le reste Poussière).
SOLAR2 = {
 "moon:amalthea": ("Amalthée", "Poussière", [("Diamètre", "167 km"), ("Tour de Jupiter", "11 h 57"), ("Découverte", "1892")],
  "Plus rouge que tout le reste du système solaire, elle file autour de Jupiter en moins de 12 heures."),
 "moon:hyperion": ("Hypérion", "Stellaire", [("Diamètre", "270 km"), ("Tour de Saturne", "21 jours"), ("Découverte", "1848")],
  "Une éponge géante qui tourne sur elle-même au hasard, sans jamais garder le même rythme."),
 "moon:tethys": ("Téthys", "Lunaire", [("Diamètre", "1 062 km"), ("Tour de Saturne", "1 jour 21 h"), ("Découverte", "1684")],
  "Faite presque entièrement de glace, elle est fendue par une faille de 2 000 km."),
 "moon:dione": ("Dioné", "Lunaire", [("Diamètre", "1 123 km"), ("Tour de Saturne", "2 jours 18 h"), ("Découverte", "1684")],
  "Ses falaises de glace brillent comme des traits de craie sur un tableau noir."),
 "moon:phoebe": ("Phœbé", "Poussière", [("Diamètre", "213 km"), ("Tour de Saturne", "550 jours"), ("Découverte", "1899")],
  "Elle tourne à l'envers autour de Saturne : sans doute une voyageuse capturée."),
 "moon:janus": ("Janus", "Poussière", [("Diamètre", "179 km"), ("Tour de Saturne", "16 h 41"), ("Découverte", "1966")],
  "Tous les quatre ans, elle échange son orbite avec sa voisine Épiméthée."),
 "moon:epimetheus": ("Épiméthée", "Poussière", [("Diamètre", "116 km"), ("Tour de Saturne", "16 h 40"), ("Découverte", "1966")],
  "Elle partage presque la même route que Janus, sans jamais la percuter."),
 "moon:pan": ("Pan", "Lunaire", [("Diamètre", "28 km"), ("Tour de Saturne", "13 h 48"), ("Découverte", "1990")],
  "Elle ressemble à un ravioli et nettoie un couloir dans les anneaux de Saturne."),
 "moon:atlas": ("Atlas", "Poussière", [("Diamètre", "29 km"), ("Tour de Saturne", "14 h 27"), ("Découverte", "1980")],
  "Une soucoupe volante de glace qui ramasse la poussière des anneaux."),
 "moon:prometheus": ("Prométhée", "Poussière", [("Diamètre", "86 km"), ("Tour de Saturne", "14 h 43"), ("Découverte", "1980")],
  "En passant, elle sculpte de fines vagues dans l'anneau F de Saturne."),
 "moon:pandora": ("Pandore", "Poussière", [("Diamètre", "81 km"), ("Tour de Saturne", "15 h 05"), ("Découverte", "1980")],
  "Avec Prométhée, elle garde l'anneau F comme deux bergers gardent un troupeau."),
 "moon:daphnis": ("Daphnis", "Poussière", [("Diamètre", "8 km"), ("Tour de Saturne", "14 h 15"), ("Découverte", "2005")],
  "Pas plus grande qu'une ville, elle soulève dans les anneaux des vagues de plus d'un kilomètre."),
 "moon:helene": ("Hélène", "Poussière", [("Diamètre", "36 km"), ("Tour de Saturne", "2 jours 18 h"), ("Découverte", "1980")],
  "Elle voyage toujours devant Dioné, sur la même route, sans jamais la rattraper."),
 "moon:ariel": ("Ariel", "Lunaire", [("Diamètre", "1 158 km"), ("Tour d'Uranus", "2 jours 12 h"), ("Découverte", "1851")],
  "La plus brillante des lunes d'Uranus, rayée de longs canyons gelés."),
 "moon:umbriel": ("Umbriel", "Poussière", [("Diamètre", "1 169 km"), ("Tour d'Uranus", "4 jours 3 h"), ("Découverte", "1851")],
  "La plus sombre des grandes lunes d'Uranus porte un mystérieux anneau clair."),
 "moon:oberon": ("Obéron", "Lunaire", [("Diamètre", "1 523 km"), ("Tour d'Uranus", "13 jours 11 h"), ("Découverte", "1787")],
  "Elle porte le nom du roi des fées et une montagne de 11 km de haut."),
 "moon:proteus": ("Protée", "Poussière", [("Diamètre", "420 km"), ("Tour de Neptune", "26 h 56"), ("Découverte", "1989")],
  "Si sombre qu'on ne l'a trouvée qu'au passage de la sonde Voyager 2."),
 "moon:nix": ("Nix", "Poussière", [("Diamètre", "environ 40 km"), ("Tour de Pluton", "25 jours"), ("Découverte", "2005")],
  "Une petite pomme de terre de glace qui tourne autour de Pluton et Charon."),
 "moon:dimorphos": ("Dimorphos", "Lunaire", [("Diamètre", "environ 160 m"), ("Tour de Didymos", "11 h 23"), ("Découverte", "2003")],
  "En 2022, la sonde DART l'a percutée exprès pour dévier sa route. Mission réussie."),
 "asteroid:vesta": ("Vesta", "Stellaire", [("Diamètre", "525 km"), ("Visité par", "Dawn (2011)"), ("Découverte", "1807")],
  "Au fond de son plus grand cratère se dresse une montagne de 22 km de haut."),
 "asteroid:pallas": ("Pallas", "Poussière", [("Diamètre", "512 km"), ("Visité par", "aucune sonde"), ("Découverte", "1802")],
  "Sa route est si penchée qu'aucune sonde n'est encore allée la voir."),
 "asteroid:hygiea": ("Hygie", "Poussière", [("Diamètre", "434 km"), ("Visité par", "aucune sonde"), ("Découverte", "1849")],
  "Presque ronde, elle pourrait un jour devenir la plus petite des planètes naines."),
 "asteroid:gaspra": ("Gaspra", "Poussière", [("Diamètre", "12 km"), ("Visité par", "Galileo (1991)"), ("Découverte", "1916")],
  "Le tout premier astéroïde photographié de près par une sonde."),
 "asteroid:ida": ("Ida", "Lunaire", [("Diamètre", "31 km"), ("Visité par", "Galileo (1993)"), ("Découverte", "1884")],
  "Le premier astéroïde où l'on a trouvé une lune : la minuscule Dactyle."),
 "asteroid:mathilde": ("Mathilde", "Poussière", [("Diamètre", "53 km"), ("Visité par", "NEAR (1997)"), ("Découverte", "1885")],
  "Noire comme du charbon et creusée de cratères énormes pour sa taille."),
 "asteroid:eros": ("Éros", "Lunaire", [("Diamètre", "17 km"), ("Visité par", "NEAR (2000)"), ("Découverte", "1898")],
  "Le premier astéroïde sur lequel une sonde s'est posée, en 2001."),
 "asteroid:itokawa": ("Itokawa", "Poussière", [("Taille", "330 m"), ("Visité par", "Hayabusa (2005)"), ("Découverte", "1998")],
  "Un tas de cailloux en forme de cacahuète, d'où une sonde a rapporté des grains."),
 "asteroid:ryugu": ("Ryugu", "Lunaire", [("Diamètre", "900 m"), ("Visité par", "Hayabusa2 (2018)"), ("Découverte", "1999")],
  "Une toupie de rochers noirs. Une pincée de son sol est arrivée sur Terre en 2020."),
 "asteroid:bennu": ("Bénou", "Stellaire", [("Diamètre", "490 m"), ("Visité par", "OSIRIS-REx (2018)"), ("Découverte", "1999")],
  "Quand la sonde l'a touché, son sol s'est enfoncé comme une piscine à balles."),
 "asteroid:lutetia": ("Lutèce", "Poussière", [("Diamètre", "100 km"), ("Visité par", "Rosetta (2010)"), ("Découverte", "1852")],
  "Elle porte le nom latin de Paris, la ville où elle a été découverte."),
 "asteroid:steins": ("Šteins", "Poussière", [("Diamètre", "5 km"), ("Visité par", "Rosetta (2008)"), ("Découverte", "1969")],
  "Un diamant taillé de 5 km, croisé par Rosetta sur la route de sa comète."),
 "asteroid:didymos": ("Didymos", "Poussière", [("Diamètre", "780 m"), ("Visité par", "DART (2022)"), ("Découverte", "1996")],
  "Son nom veut dire « jumeau » : il ne voyage jamais sans sa petite lune Dimorphos."),
 "asteroid:dinkinesh": ("Dinkinesh", "Poussière", [("Diamètre", "720 m"), ("Visité par", "Lucy (2023)"), ("Découverte", "1999")],
  "On la croyait seule. La sonde Lucy lui a trouvé une lune double."),
 "asteroid:toutatis": ("Toutatis", "Poussière", [("Taille", "4,5 km de long"), ("Visité par", "Chang'e 2 (2012)"), ("Découverte", "1989")],
  "Il culbute dans l'espace comme un ballon mal lancé, sans axe fixe."),
 "asteroid:arrokoth": ("Arrokoth", "Stellaire", [("Taille", "36 km de long"), ("Visité par", "New Horizons (2019)"), ("Découverte", "2014")],
  "L'objet le plus lointain jamais visité : deux boules collées en bonhomme de neige."),
 "comet:halley": ("Comète de Halley", "Supernova", [("Retour", "tous les 76 ans"), ("Noyau", "15 km"), ("Prochain passage", "2061")],
  "Elle revient tous les 76 ans. Rendez-vous en 2061, ne soyez pas en retard."),
 "comet:hale-bopp": ("Hale-Bopp", "Nébuleuse", [("Retour", "environ 2 400 ans"), ("Noyau", "environ 60 km"), ("Découverte", "1995")],
  "En 1997, on l'a vue à l'œil nu pendant 18 mois : un record."),
 "comet:67p": ("Tchouri", "Nébuleuse", [("Retour", "tous les 6,4 ans"), ("Noyau", "4 km"), ("Visitée par", "Rosetta (2014)")],
  "Un canard de glace et de poussière : le premier noyau de comète où un robot s'est posé."),
 "comet:shoemaker-levy-9": ("Shoemaker-Levy 9", "Stellaire", [("Découverte", "1993"), ("Morceaux", "21"), ("Chute sur Jupiter", "1994")],
  "Brisée en 21 morceaux, elle s'est écrasée sur Jupiter sous les yeux du monde entier."),
 "comet:tempel-1": ("Tempel 1", "Poussière", [("Retour", "tous les 5,5 ans"), ("Noyau", "6 km"), ("Visitée par", "Deep Impact (2005)")],
  "En 2005, une sonde lui a lancé un projectile pour voir ce qu'elle cachait dedans."),
 "comet:hartley-2": ("Hartley 2", "Poussière", [("Retour", "tous les 6,5 ans"), ("Noyau", "2 km de long"), ("Visitée par", "EPOXI (2010)")],
  "Un petit os de glace qui crache des jets de gaz carbonique."),
 "comet:wild-2": ("Wild 2", "Poussière", [("Retour", "tous les 6,4 ans"), ("Noyau", "5 km"), ("Visitée par", "Stardust (2004)")],
  "La sonde Stardust a traversé sa chevelure et rapporté sa poussière sur Terre."),
 "comet:borrelly": ("Borrelly", "Poussière", [("Retour", "tous les 6,8 ans"), ("Noyau", "8 km de long"), ("Visitée par", "Deep Space 1 (2001)")],
  "Un noyau en forme de quille, l'un des objets les plus sombres du système solaire."),
 "comet:hyakutake": ("Hyakutake", "Poussière", [("Découverte", "1996"), ("Plus près de nous", "15 millions de km"), ("Queue", "570 millions de km")],
  "Sa queue mesurait près de quatre fois la distance de la Terre au Soleil."),
 "comet:mcnaught": ("McNaught", "Poussière", [("Découverte", "2006"), ("Visible en plein jour", "janvier 2007"), ("Retour", "environ 90 000 ans")],
  "La plus brillante comète depuis 40 ans, avec une queue en éventail dans le ciel austral."),
 "comet:neowise": ("NEOWISE", "Lunaire", [("Découverte", "2020"), ("Noyau", "5 km"), ("Retour", "environ 6 800 ans")],
  "En juillet 2020, on pouvait l'admirer depuis son jardin, à l'œil nu."),
 "comet:tsuchinshan-atlas": ("Tsuchinshan-ATLAS", "Lunaire", [("Découverte", "2023"), ("Spectacle", "octobre 2024"), ("Origine", "nuage d'Oort")],
  "Venue du lointain nuage d'Oort, elle a brillé dans le ciel du soir en octobre 2024."),
 "comet:borisov": ("2I/Borisov", "Lunaire", [("Découverte", "2019"), ("Origine", "une autre étoile"), ("Vitesse", "32 km/s")],
  "La première comète venue d'un autre système solaire. Elle ne fait que passer."),
}
# famille -> (visuel de secours, couleur1, couleur2)
SOLAR2_LOOK = {"Lune d'astéroïde": ("Asteroid", "8A7564", "4A3D33"), "Lune": ("Moon", "C8C8C8", "6E6E6E"),
               "Comète": ("Comet", "BFE6FF", "3A6A9A"), "": ("Asteroid", "8A7564", "4A3D33")}
scredits = {c["key"]: c for c in load("credits_solar.json", [])}
for o in load("catalog_solar.json"):
    key = o["key"]
    assert key not in keys, "clé en double : " + key
    keys.add(key)
    name, rarity, stats, flavor = SOLAR2[key]
    visual, c1, c2 = next(v for k, v in SOLAR2_LOOK.items() if o["family"].startswith(k))
    cr = photo_credit(scredits, key)
    cards.append({
        "key": key, "set": SET, "name": name, "family": o["family"], "rarity": rarity, "visual": visual,
        "c1": c1, "c2": c2, "size": 0.5, "flavor": flavor,
        "stats": [{"label": l, "value": v} for l, v in stats],
        "photo": os.path.splitext(cr["photo"])[0] if cr else "",
        "credit": clean(cr["artist"])[:200] if cr else "",
        "license": cr["license"] if cr else "",
        "source": cr["source"] if cr else "",
    })
assert len(SOLAR2) == len(load("catalog_solar.json")), "SOLAR2 et catalog_solar.json n'ont pas les mêmes cartes"

catalog = load("catalog_messier.json")
flavors = load("flavor_messier.json")
mcredits = {c["key"]: c for c in load("credits_messier.json", [])}
def m_named(o): return o["messier"] in NAMES or (o.get("labelFr") and o["labelFr"] != "M%d" % o["messier"])
# Rareté = célébrité (nombre de langues Wikipédia), les objets qui ont un nom d'abord :
# les 2 plus connus Supernova, puis 5 / 11 / 28, le reste Poussière. RARITY_FIX : exceptions choisies à la main.
RARITY_FIX = {87: "Nébuleuse"}   # M87 : premier trou noir photographié
ranked = sorted(catalog, key=lambda o: (not m_named(o), -int(o["links"]), o["messier"]))
rr = rarities(ranked, [2, 5, 11, 28])
RARITY = {o["messier"]: rr[id(o)] for o in catalog}
RARITY.update(RARITY_FIX)

for o in catalog:
    m = o["messier"]
    key = "messier:m%d" % m
    assert key not in keys, "clé en double : " + key
    keys.add(key)
    label, named = o.get("labelFr"), m_named(o)
    name = NAMES.get(m) or (label[0].upper() + label[1:] if named else "M%d" % m)
    family = m_family(m, o.get("types", []))
    visual, c1, c2 = next(v for k, v in LOOK.items() if family.startswith(k))
    stats = ([("Catalogue", "Messier %d" % m)] if named else []) + [("Constellation", o["constFr"])]
    dist = m_distance(m, o)
    if dist: stats.append(("Distance", dist))
    cr = photo_credit(mcredits, key)
    cards.append({
        "key": key, "set": MESSIER_SET, "name": name, "family": family, "rarity": RARITY[m], "visual": visual,
        "c1": c1, "c2": c2, "size": 0.7, "flavor": flavors[str(m)],
        "stats": [{"label": l, "value": v} for l, v in stats],
        "photo": os.path.splitext(cr["photo"])[0] if cr else "",
        "credit": clean(cr["artist"])[:200] if cr else "",
        "license": cr["license"] if cr else "",
        "source": cr["source"] if cr else "",
    })

# ---------- Set « CALDWELL » : les 109 objets du catalogue de Caldwell (catalog_caldwell.json, fetch_messier.py caldwell) ----------
# Photos : download_photos.py caldwell (credits_caldwell.json). Phrases : flavor_caldwell.json (écrites par nous).
CALDWELL_SET = "CALDWELL"
C_NAMES = {2: "Nébuleuse du Nœud papillon", 4: "Nébuleuse de l'Iris", 5: "Galaxie cachée", 6: "Nébuleuse de l'Œil de Chat",
    9: "Nébuleuse de la Caverne", 11: "Nébuleuse de la Bulle", 12: "Galaxie du Feu d'artifice", 13: "Amas de la Chouette",
    14: "Double amas de Persée", 15: "Nébuleuse de l'Œil clignotant", 19: "Nébuleuse du Cocon", 20: "Nébuleuse de l'Amérique du Nord",
    22: "Nébuleuse de la Boule de neige bleue", 24: "Persée A", 25: "Vagabond intergalactique", 27: "Nébuleuse du Croissant",
    31: "Nébuleuse de l'Étoile flamboyante", 32: "Galaxie de la Baleine", 33: "Dentelles du Cygne Est", 34: "Dentelles du Cygne Ouest",
    38: "Galaxie de l'Aiguille", 39: "Nébuleuse de l'Esquimau", 41: "Hyades", 43: "Petit Sombrero", 46: "Nébuleuse variable de Hubble",
    49: "Nébuleuse de la Rosette", 50: "Amas de la Rosette", 53: "Galaxie du Fuseau", 55: "Nébuleuse Saturne",
    56: "Nébuleuse de la Tête de mort", 57: "Galaxie de Barnard", 58: "Amas de Caroline", 59: "Fantôme de Jupiter",
    60: "Antennes (NGC 4038)", 61: "Antennes (NGC 4039)", 63: "Nébuleuse de l'Hélice", 64: "Amas de Tau du Grand Chien",
    65: "Galaxie du Sculpteur", 69: "Nébuleuse du Papillon", 74: "Nébuleuse de l'Anneau austral", 77: "Centaurus A",
    80: "Omega du Centaure", 91: "Amas du Puits aux souhaits", 92: "Nébuleuse de la Carène", 94: "Boîte à bijoux",
    96: "Ruche du Sud", 97: "Amas des Perles", 99: "Sac à charbon", 100: "Nébuleuse du Poulet qui court",
    102: "Pléiades du Sud", 103: "Nébuleuse de la Tarentule", 106: "47 du Toucan"}
# Code NGC/IC (nom des objets sans nom français), lu dans Wikidata
C_CODE = {1: "NGC 188", 3: "NGC 4236", 7: "NGC 2403", 8: "NGC 559", 10: "NGC 663", 16: "NGC 7243", 17: "NGC 147", 18: "NGC 185",
    21: "NGC 4449", 23: "NGC 891", 26: "NGC 4244", 28: "NGC 752", 29: "NGC 5005", 30: "NGC 7331", 35: "NGC 4889", 36: "NGC 4559",
    37: "NGC 6885", 40: "NGC 3626", 42: "NGC 7006", 44: "NGC 7479", 45: "NGC 5248", 47: "NGC 6934", 48: "NGC 2775", 51: "IC 1613",
    52: "NGC 4697", 54: "NGC 2506", 62: "NGC 247", 66: "NGC 5694", 67: "NGC 1097", 68: "NGC 6729", 70: "NGC 300", 71: "NGC 2477",
    72: "NGC 55", 73: "NGC 1851", 75: "NGC 6124", 76: "NGC 6231", 78: "NGC 6541", 79: "NGC 3201", 81: "NGC 6352", 82: "NGC 6193",
    83: "NGC 4945", 84: "NGC 5286", 85: "IC 2391", 86: "NGC 6397", 87: "NGC 1261", 88: "NGC 5823", 89: "NGC 6087", 90: "NGC 2867",
    93: "NGC 6752", 95: "NGC 6025", 98: "NGC 4609", 101: "NGC 6744", 104: "NGC 362", 105: "NGC 4833", 107: "NGC 6101",
    108: "NGC 4372", 109: "NGC 3195"}
# Familles que les types de Wikidata donnent mal (ou pas du tout)
C_FAMILY = {19: "Nébuleuse", 21: "Galaxie irrégulière", 23: "Galaxie spirale", 26: "Galaxie spirale", 27: "Nébuleuse",
    30: "Galaxie spirale", 32: "Galaxie spirale", 33: "Reste de supernova", 34: "Reste de supernova", 35: "Galaxie elliptique",
    37: "Amas ouvert", 38: "Galaxie spirale", 43: "Galaxie spirale", 56: "Nébuleuse planétaire", 60: "Galaxies en collision",
    61: "Galaxies en collision", 62: "Galaxie spirale", 72: "Galaxie spirale", 75: "Amas ouvert", 77: "Galaxie lenticulaire", 89: "Amas ouvert",
    97: "Amas ouvert", 98: "Amas ouvert", 99: "Nébuleuse obscure", 100: "Nébuleuse", 103: "Nébuleuse"}
# Distances absentes de Wikidata (années-lumière, valeurs courantes arrondies)
C_DIST = {n: (d, "light-year") for n, d in {14: 7500, 27: 5000, 31: 1500, 33: 2400, 34: 2400, 37: 2000, 42: 135000, 46: 2500,
    49: 5200, 68: 420, 81: 18600, 92: 8500, 93: 13000, 99: 600, 103: 160000, 105: 21000, 107: 50000, 108: 19000}.items()}
# Rareté : 2 Supernova et 5 Nébuleuse choisies à la main (les plus spectaculaires), puis 11 / 27 par célébrité, le reste Poussière.
C_RARITY_FIX = {92: "Supernova", 63: "Supernova", 6: "Nébuleuse", 77: "Nébuleuse", 80: "Nébuleuse", 49: "Nébuleuse", 103: "Nébuleuse"}

ccat = load("catalog_caldwell.json")
cflav = load("flavor_caldwell.json")
ccredits = {c["key"]: c for c in load("credits_caldwell.json", [])}
crank = sorted([o for o in ccat if o["caldwell"] not in C_RARITY_FIX],
               key=lambda o: (o["caldwell"] not in C_NAMES, -int(o["links"]), o["caldwell"]))
cr_ = rarities(crank, [0, 0, 11, 27])
C_RARITY = {o["caldwell"]: cr_[id(o)] for o in crank}
C_RARITY.update(C_RARITY_FIX)
assert len(ccat) == 109 and all(o["caldwell"] in C_NAMES or o["caldwell"] in C_CODE for o in ccat)

for o in ccat:
    n = o["caldwell"]
    key = "caldwell:c%d" % n
    assert key not in keys, "clé en double : " + key
    keys.add(key)
    family = m_family(n, o.get("types", []), C_FAMILY)
    visual, c1, c2 = next(v for k, v in LOOK.items() if family.startswith(k))
    stats = [("Catalogue", "Caldwell %d" % n), ("Constellation", o["constFr"])]
    dist = m_distance(n, o, C_DIST)
    if dist: stats.append(("Distance", dist))
    cr = photo_credit(ccredits, key)
    cards.append({
        "key": key, "set": CALDWELL_SET, "name": C_NAMES.get(n) or C_CODE[n], "family": family, "rarity": C_RARITY[n],
        "visual": visual, "c1": c1, "c2": c2, "size": 0.7, "flavor": cflav[str(n)],
        "stats": [{"label": l, "value": v} for l, v in stats],
        "photo": os.path.splitext(cr["photo"])[0] if cr else "",
        "credit": clean(cr["artist"])[:200] if cr else "",
        "license": cr["license"] if cr else "",
        "source": cr["source"] if cr else "",
    })

# ---------- Set « NGC » : objets NGC célèbres absents de Messier et Caldwell (catalog_ngc.json, fetch_messier.py ngc) ----------
# Photos : download_photos.py ngc (credits_ngc.json). Phrases : flavor_ngc.json (écrites par nous).
NGC_SET = "NGC"
N_NAMES = {281: "Nébuleuse Pac-Man", 292: "Petit Nuage de Magellan", 1499: "Nébuleuse Californie", 2024: "Nébuleuse de la Flamme",
    6537: "Nébuleuse de l'Araignée rouge", 6334: "Nébuleuse de la Patte de Chat", 6357: "Nébuleuse du Homard",
    2359: "Casque de Thor", 2174: "Nébuleuse de la Tête de Singe", 7380: "Nébuleuse du Sorcier", 3324: "Falaises cosmiques",
    2264: "Amas de l'Arbre de Noël", 1579: "Trifide du Nord", 6188: "Dragons de l'Autel", 3576: "Nébuleuse de la Statue de la Liberté",
    3918: "Nébuleuse de la Planète bleue", 6210: "Nébuleuse de la Tortue", 6751: "Nébuleuse de l'Œil qui brille",
    6369: "Nébuleuse du Petit Fantôme", 7026: "Nébuleuse du Cheeseburger", 1514: "Nébuleuse de la Boule de cristal",
    7008: "Nébuleuse du Fœtus", 1535: "Œil de Cléopâtre", 3628: "Galaxie du Hamburger", 2683: "Galaxie OVNI", 1316: "Fornax A",
    1365: "Grande spirale barrée", 1566: "Galaxie de la Danseuse espagnole", 7320: "Quintette de Stephan (NGC 7320)",
    7742: "Galaxie de l'Œuf au plat", 4676: "Galaxies des Souris", 4622: "Galaxie à rebours", 6872: "Galaxie du Condor",
    4567: "Jumelles siamoises", 4151: "Œil de Sauron", 2442: "Galaxie du Crochet", 4656: "Galaxie de la Crosse de hockey",
    5907: "Galaxie de l'Écharde", 404: "Fantôme de Mirach", 2080: "Nébuleuse de la Tête de fantôme", 7789: "Rose de Caroline"}
# Familles que les types de Wikidata donnent mal (ou pas du tout)
N_FAMILY = {281: "Nébuleuse", 290: "Amas ouvert", 346: "Amas ouvert", 1316: "Galaxie lenticulaire", 2024: "Nébuleuse",
    2467: "Nébuleuse", 3077: "Galaxie irrégulière", 3324: "Nébuleuse", 3628: "Galaxie spirale", 4013: "Galaxie spirale",
    4656: "Galaxie spirale", 4676: "Galaxies en collision", 520: "Galaxies en collision", 5253: "Galaxie naine",
    6240: "Galaxies en collision", 6334: "Nébuleuse", 6559: "Nébuleuse", 6814: "Galaxie spirale", 7129: "Nébuleuse",
    7380: "Nébuleuse", 7742: "Galaxie spirale", 1313: "Galaxie spirale", 1850: "Amas globulaire", 1866: "Amas globulaire",
    2080: "Nébuleuse", 602: "Amas ouvert", 1333: "Nébuleuse", 2264: "Amas ouvert", 6886: "Nébuleuse planétaire"}
# Distances absentes de Wikidata (années-lumière, valeurs courantes arrondies)
N_DIST = {n: (d, "light-year") for n, d in {290: 200000, 602: 200000, 604: 2.7e6, 1333: 1000, 1579: 2100, 1850: 160000,
    1866: 160000, 1999: 1500, 2023: 1500, 2024: 1400, 2080: 160000, 2174: 6400, 2359: 12000, 5315: 7000, 6164: 4200,
    6188: 4000, 6334: 5500, 6357: 5500, 6537: 3000, 6559: 5000, 6820: 6000, 6914: 6000}.items()}
# Rareté : 2 Supernova et 5 Nébuleuse choisies à la main, puis 11 / 27 (objets qui ont un nom d'abord), le reste Poussière.
N_RARITY_FIX = {292: "Supernova", 3324: "Supernova", 1300: "Nébuleuse", 2024: "Nébuleuse", 2359: "Nébuleuse",
    4993: "Nébuleuse", 4676: "Nébuleuse"}

ncat = load("catalog_ngc.json")
nflav = load("flavor_ngc.json")
ncredits = {c["key"]: c for c in load("credits_ngc.json", [])}
nrank = sorted([o for o in ncat if o["ngc"] not in N_RARITY_FIX], key=lambda o: (o["ngc"] not in N_NAMES, -int(o["links"]), o["ngc"]))
nr = rarities(nrank, [0, 0, 11, 27])
N_RARITY = {o["ngc"]: nr[id(o)] for o in nrank}
N_RARITY.update(N_RARITY_FIX)
assert all(str(o["ngc"]) in nflav for o in ncat), "phrase manquante dans flavor_ngc.json"

for o in sorted(ncat, key=lambda o: o["ngc"]):   # rangées par numéro NGC
    n = o["ngc"]
    key = o["key"]
    assert key not in keys, "clé en double : " + key
    keys.add(key)
    family = m_family(n, o.get("types", []), N_FAMILY)
    visual, c1, c2 = next(v for k, v in LOOK.items() if family.startswith(k))
    stats = ([("Catalogue", "NGC %d" % n)] if n in N_NAMES else []) + [("Constellation", o["constFr"])]
    dist = m_distance(n, o, N_DIST)
    if dist: stats.append(("Distance", dist))
    cr = photo_credit(ncredits, key)
    cards.append({
        "key": key, "set": NGC_SET, "name": N_NAMES.get(n) or "NGC %d" % n, "family": family, "rarity": N_RARITY[n],
        "visual": visual, "c1": c1, "c2": c2, "size": 0.7, "flavor": nflav[str(n)],
        "stats": [{"label": l, "value": v} for l, v in stats],
        "photo": os.path.splitext(cr["photo"])[0] if cr else "",
        "credit": clean(cr["artist"])[:200] if cr else "",
        "license": cr["license"] if cr else "",
        "source": cr["source"] if cr else "",
    })

# ---------- Set « EXPLORATION » : engins spatiaux, lus dans catalog_exploration.json (fetch_exploration.py) ----------
# Photos : download_photos.py exploration (crédits dans credits_exploration.json). Phrases : flavor_exploration.json.
EXPLO_SET = "EXPLORATION"
EXPLO_NAMES = {
    "explo:iss": "Station spatiale ISS", "explo:space-shuttle": "Navette spatiale", "explo:hubble": "Télescope Hubble",
    "explo:jwst": "Télescope James-Webb", "explo:spitzer": "Télescope Spitzer", "explo:chandra": "Télescope Chandra",
    "explo:kepler": "Télescope Kepler", "explo:tess": "TESS", "explo:herschel": "Télescope Herschel", "explo:soho": "SOHO",
    "explo:soyuz-spacecraft": "Vaisseau Soyouz", "explo:soyuz-rocket": "Fusée Soyouz", "explo:crew-dragon": "Crew Dragon",
    "explo:orion": "Vaisseau Orion", "explo:tiangong": "Station Tiangong", "explo:cassini": "Cassini-Huygens",
    "explo:dart": "DART", "explo:juice": "JUICE", "explo:lunar-rover": "Rover lunaire Apollo",
    "explo:apollo-lm": "Module lunaire Apollo", "explo:ingenuity": "Ingenuity", "explo:artemis-1": "Artemis I",
}
# Agence (écrite à la main : le champ « opérateur » de Wikidata est trop irrégulier)
AGENCY = {
    "sputnik-1": "URSS", "sputnik-2": "URSS", "explorer-1": "États-Unis", "vostok-1": "URSS", "apollo-8": "NASA",
    "apollo-11": "NASA", "apollo-13": "NASA", "apollo-lm": "NASA", "lunar-rover": "NASA", "space-shuttle": "NASA",
    "soyuz-spacecraft": "URSS / Russie", "crew-dragon": "SpaceX", "orion": "NASA", "artemis-1": "NASA", "shenzhou-5": "Chine",
    "salyut-1": "URSS", "skylab": "NASA", "mir": "URSS / Russie", "iss": "15 pays", "tiangong": "Chine",
    "r7": "URSS", "saturn-v": "NASA", "soyuz-rocket": "URSS / Russie", "ariane-5": "Europe (ESA)", "ariane-6": "Europe (ESA)",
    "falcon-9": "SpaceX", "falcon-heavy": "SpaceX", "starship": "SpaceX", "sls": "NASA", "long-march-5": "Chine",
    "hubble": "NASA / ESA", "jwst": "NASA / ESA / Canada", "spitzer": "NASA", "chandra": "NASA", "kepler": "NASA",
    "tess": "NASA", "gaia": "ESA", "planck": "ESA", "herschel": "ESA", "euclid": "ESA", "soho": "ESA / NASA",
    "luna-2": "URSS", "luna-9": "URSS", "mariner-4": "NASA", "mariner-10": "NASA", "venera-7": "URSS",
    "pioneer-10": "NASA", "pioneer-11": "NASA", "voyager-1": "NASA", "voyager-2": "NASA", "giotto": "ESA",
    "galileo": "NASA", "ulysses": "ESA / NASA", "cassini": "NASA / ESA / Italie", "messenger": "NASA",
    "new-horizons": "NASA", "rosetta": "ESA", "philae": "ESA", "dawn": "NASA", "juno": "NASA", "hayabusa2": "Japon (JAXA)",
    "osiris-rex": "NASA", "parker": "NASA", "bepicolombo": "ESA / Japon", "dart": "NASA", "juice": "ESA",
    "europa-clipper": "NASA", "lunokhod-1": "URSS", "viking-1": "NASA", "sojourner": "NASA", "spirit": "NASA",
    "opportunity": "NASA", "curiosity": "NASA", "insight": "NASA", "perseverance": "NASA", "ingenuity": "NASA",
    "zhurong": "Chine", "chandrayaan-3": "Inde (ISRO)",
}
YEAR_FIX = {"lunar-rover": "1971", "soyuz-spacecraft": "1967", "orion": "2014", "r7": "1957", "soyuz-rocket": "1966",
            "falcon-9": "2010", "sls": "2022"}   # dates absentes de Wikidata
KG = {"Q11570": 1, "Q191118": 1000}   # kilogramme, tonne

def mass_text(mass):
    if not mass or mass[0]["unit"] not in KG: return None
    kg = float(mass[0]["amount"]) * KG[mass[0]["unit"]]
    if kg < 10: return ("%.1f kg" % kg).replace(".", ",")
    if kg < 10000: return "{:,} kg".format(int(round(kg))).replace(",", " ")
    return "{:,} t".format(int(round(kg / 1000))).replace(",", " ")

explo = load("catalog_exploration.json")
eflavors = load("flavor_exploration.json")
ecredits = {c["key"]: c for c in load("credits_exploration.json", [])}
# Rareté = célébrité (nombre de langues Wikipédia) : 3 Supernova, 5 Nébuleuse, 8 Stellaire, 20 Lunaire, le reste Poussière
er = rarities(sorted(explo, key=lambda o: -int(o["links"])), [3, 5, 8, 20])
for o in explo:
    key, short = o["key"], o["key"].split(":", 1)[1]
    assert key not in keys, "clé en double : " + key
    keys.add(key)
    label = o.get("labelFr") or o.get("labelEn")
    name = EXPLO_NAMES.get(key) or label[0].upper() + label[1:]
    year = YEAR_FIX.get(short) or o["date"][:4]
    stats = [("1er vol" if o["family"] == "Fusée" else "Lancement", year), ("Agence", AGENCY[short])]
    if mass_text(o["mass"]): stats.append(("Masse", mass_text(o["mass"])))
    cr = photo_credit(ecredits, key)
    cards.append({
        "key": key, "set": EXPLO_SET, "name": name, "family": o["family"], "rarity": er[id(o)], "visual": "Star",
        "c1": "C8D2E0", "c2": "4A5568", "size": 0.6, "flavor": eflavors[key],
        "stats": [{"label": l, "value": v} for l, v in stats],
        "photo": os.path.splitext(cr["photo"])[0] if cr else "",
        "credit": clean(cr["artist"])[:200] if cr else "",
        "license": cr["license"] if cr else "",
        "source": cr["source"] if cr else "",
    })

# ---------- Set « ASTRONAUTES » (catalog_astronauts.json, fetch_astronauts.py) ----------
ASTRO_SET = "ASTRONAUTES"
# Photos : download_photos.py astronauts. Temps dans l'espace : Wikidata (P2873, en minutes), sauf TIME_FIX.
# Nom, pays, année du 1er vol et phrase écrits à la main.
ASTRO = {
 "gagarin": ("Youri Gagarine", "URSS", "1961", "Le 12 avril 1961, il devient le premier humain dans l'espace : 108 minutes autour de la Terre."),
 "titov": ("Guerman Titov", "URSS", "1961", "Deuxième homme en orbite, il fut le premier à dormir dans l'espace… et à y avoir le mal de mer."),
 "shepard": ("Alan Shepard", "États-Unis", "1961", "Premier Américain dans l'espace, il a plus tard joué au golf sur la Lune."),
 "glenn": ("John Glenn", "États-Unis", "1962", "Premier Américain en orbite en 1962, il est retourné dans l'espace à 77 ans."),
 "tereshkova": ("Valentina Terechkova", "URSS", "1963", "En 1963, elle devient la première femme dans l'espace, seule à bord pendant trois jours."),
 "leonov": ("Alexeï Leonov", "URSS", "1965", "Premier à flotter dans le vide en 1965, sa combinaison gonflée a failli l'empêcher de rentrer."),
 "ed-white": ("Ed White", "États-Unis", "1965", "Le premier Américain à sortir dans l'espace. Il ne voulait plus rentrer."),
 "armstrong": ("Neil Armstrong", "États-Unis", "1966", "« Un petit pas pour l'homme… » Le premier à marcher sur la Lune, en juillet 1969."),
 "aldrin": ("Buzz Aldrin", "États-Unis", "1966", "Deuxième homme sur la Lune, quelques minutes après Neil Armstrong."),
 "collins": ("Michael Collins", "États-Unis", "1966", "Pendant qu'on marchait sur la Lune, il tournait seul autour, plus isolé que tout humain avant lui."),
 "lovell": ("Jim Lovell", "États-Unis", "1965", "Commandant d'Apollo 13 : il a ramené son équipage vivant après l'explosion d'un réservoir."),
 "borman": ("Frank Borman", "États-Unis", "1965", "Commandant d'Apollo 8, le premier vol habité à faire le tour de la Lune."),
 "anders": ("William Anders", "États-Unis", "1968", "Il a pris la photo « Lever de Terre » depuis l'orbite de la Lune, à Noël 1968."),
 "conrad": ("Pete Conrad", "États-Unis", "1965", "Troisième homme sur la Lune, il a plaisanté sur sa petite taille en sautant de l'échelle."),
 "bean": ("Alan Bean", "États-Unis", "1969", "Quatrième homme sur la Lune, il est devenu peintre et glissait de la poussière lunaire dans ses toiles."),
 "young": ("John Young", "États-Unis", "1965", "Il a marché sur la Lune, puis commandé le tout premier vol de la navette spatiale."),
 "duke": ("Charles Duke", "États-Unis", "1972", "Le plus jeune à marcher sur la Lune, à 36 ans. Il y a laissé une photo de sa famille."),
 "cernan": ("Gene Cernan", "États-Unis", "1966", "Le dernier homme à avoir marché sur la Lune, en décembre 1972."),
 "schmitt": ("Harrison Schmitt", "États-Unis", "1972", "Le seul géologue à avoir marché sur la Lune. Il savait quels cailloux ramasser."),
 "savitskaya": ("Svetlana Savitskaïa", "URSS", "1982", "La première femme à sortir dans l'espace, en 1984."),
 "chretien": ("Jean-Loup Chrétien", "France", "1982", "Le premier Français dans l'espace, en 1982, à bord d'une station soviétique."),
 "sally-ride": ("Sally Ride", "États-Unis", "1983", "La première Américaine dans l'espace, en 1983, à bord de la navette Challenger."),
 "bluford": ("Guion Bluford", "États-Unis", "1983", "Le premier Afro-Américain dans l'espace, en 1983."),
 "merbold": ("Ulf Merbold", "Allemagne", "1983", "Le premier astronaute de l'Agence spatiale européenne, en 1983."),
 "musgrave": ("Story Musgrave", "États-Unis", "1983", "Il a volé sur les cinq navettes spatiales et participé à la réparation de Hubble."),
 "mccandless": ("Bruce McCandless", "États-Unis", "1984", "En 1984, il s'éloigne de la navette sans aucun câble, dans un fauteuil à réaction."),
 "sharma": ("Rakesh Sharma", "Inde", "1984", "Le premier Indien dans l'espace. Vue d'en haut, l'Inde était pour lui « la plus belle du monde »."),
 "polyakov": ("Valeri Poliakov", "URSS / Russie", "1988", "Record absolu : 437 jours d'affilée dans l'espace, à bord de la station Mir."),
 "krikalev": ("Sergueï Krikaliov", "URSS / Russie", "1988", "Parti d'URSS en 1991, il est revenu sur Terre dans un autre pays : la Russie."),
 "jemison": ("Mae Jemison", "États-Unis", "1992", "La première Afro-Américaine dans l'espace, en 1992. Elle est aussi médecin et danseuse."),
 "eileen-collins": ("Eileen Collins", "États-Unis", "1995", "La première femme à piloter, puis à commander, une navette spatiale."),
 "hadfield": ("Chris Hadfield", "Canada", "1995", "Il a chanté en jouant de la guitare dans l'ISS, dans une vidéo vue des millions de fois."),
 "haignere": ("Claudie Haigneré", "France", "1996", "La première Française dans l'espace, en 1996. Elle est aussi médecin."),
 "wakata": ("Koichi Wakata", "Japon", "1996", "Le premier Japonais à commander la Station spatiale internationale, en 2014."),
 "scott-kelly": ("Scott Kelly", "États-Unis", "1999", "Presque un an dans l'ISS pendant que son frère jumeau restait sur Terre, pour comparer."),
 "tito": ("Dennis Tito", "États-Unis", "2001", "Le premier touriste de l'espace, en 2001. Son billet a coûté 20 millions de dollars."),
 "whitson": ("Peggy Whitson", "États-Unis", "2002", "Près de 700 jours dans l'espace au total : le record pour un Américain."),
 "yang-liwei": ("Yang Liwei", "Chine", "2003", "Le premier Chinois dans l'espace, en 2003, à bord de Shenzhou 5."),
 "wang-yaping": ("Wang Yaping", "Chine", "2013", "Elle a donné des cours de physique en direct depuis l'espace à des millions d'élèves."),
 "cristoforetti": ("Samantha Cristoforetti", "Italie", "2014", "La première Européenne à commander l'ISS. Elle y a bu le premier espresso de l'espace."),
 "gerst": ("Alexander Gerst", "Allemagne", "2014", "Il a passé 362 jours dans l'espace et commandé l'ISS en 2018."),
 "peake": ("Tim Peake", "Royaume-Uni", "2015", "Il a couru le marathon de Londres sur le tapis de course de l'ISS."),
 "pesquet": ("Thomas Pesquet", "France", "2016", "Le Français qui a passé le plus de temps dans l'espace. Il a commandé l'ISS en 2021."),
 "koch": ("Christina Koch", "États-Unis", "2019", "328 jours d'affilée dans l'espace, et la première sortie dans l'espace 100 % féminine."),
 "hurley": ("Doug Hurley", "États-Unis", "2009", "Il a piloté le dernier vol de la navette en 2011, puis le premier vol habité de Crew Dragon."),
 "isaacman": ("Jared Isaacman", "États-Unis", "2021", "Il a mené le premier équipage 100 % civil, puis la première sortie spatiale privée."),
}
TIME_FIX = {"whitson": "695 jours", "isaacman": "8 jours"}   # Wikidata pas à jour (vols Axiom, Polaris Dawn)
ASTRO_RARITY_FIX = {"pesquet": "Supernova"}   # très connu en France, peu de langues Wikipédia (Supernova : demande de l'utilisateur, 17/12/2026)

def space_time(t):
    if not t or t[0]["unit"] != "Q7727": return None   # Q7727 = minute
    m = float(t[0]["amount"])
    if m < 48 * 60: return "%d h %02d" % (m // 60, m % 60)   # moins de 2 jours : en heures (pas « 1 jours »)
    return "{:,} jours".format(int(round(m / 1440))).replace(",", " ")

astros = load("catalog_astronauts.json")
acredits = {c["key"]: c for c in load("credits_astronauts.json", [])}
assert len(ASTRO) == len(astros), "ASTRO et catalog_astronauts.json n'ont pas les mêmes astronautes"
# Rareté = célébrité (nombre de langues Wikipédia) : 2 Supernova, 2 Nébuleuse, 5 Stellaire, 11 Lunaire, le reste Poussière
ar = rarities(sorted(astros, key=lambda o: -int(o["links"])), [2, 2, 5, 11])
for o in astros:
    key, short = o["key"], o["key"].split(":", 1)[1]
    assert key not in keys, "clé en double : " + key
    keys.add(key)
    name, country, year, flavor = ASTRO[short]
    stats = [("Pays", country), ("1er vol", year)]
    t = TIME_FIX.get(short) or space_time(o["timeInSpace"])
    if t: stats.append(("Dans l'espace", t))
    cr = photo_credit(acredits, key)
    cards.append({
        "key": key, "set": ASTRO_SET, "name": name, "family": o["family"], "rarity": ASTRO_RARITY_FIX.get(short) or ar[id(o)],
        "visual": "Star", "c1": "C8D2E0", "c2": "4A5568", "size": 0.6, "flavor": flavor,
        "stats": [{"label": l, "value": v} for l, v in stats],
        "photo": os.path.splitext(cr["photo"])[0] if cr else "",
        "credit": clean(cr["artist"])[:200] if cr else "",
        "license": cr["license"] if cr else "",
        "source": cr["source"] if cr else "",
    })

# ---------- Set « CONSTELLATIONS » : les 88 constellations officielles (catalog_constellations.json, fetch_constellations.py) ----------
# Photos : download_photos.py constellations (credits_constellations.json) : presque toutes de la même série, un vrai ciel
# nocturne avec les lignes de la constellation et son nom latin écrit dessus (choix de l'utilisateur, 15/12/2026).
# Phrases : flavor_constellations.json (écrites par nous). Rangé juste après le Système solaire (voir SET_ORDER).
CONST_SET = "CONSTELLATIONS"
# Étoile la plus brillante de chaque constellation (écrite à la main)
C_STAR = {
 "And": "Alphératz", "Ant": "α Antliae", "Aps": "α Apodis", "Aqr": "Sadalsuud", "Aql": "Altaïr", "Ara": "β Arae",
 "Ari": "Hamal", "Aur": "Capella", "Boo": "Arcturus", "Cae": "α Caeli", "Cam": "β Camelopardalis", "Cnc": "Tarf",
 "CVn": "Cor Caroli", "CMa": "Sirius", "CMi": "Procyon", "Cap": "Deneb Algedi", "Car": "Canopus", "Cas": "Schedar",
 "Cen": "Alpha du Centaure", "Cep": "Alderamin", "Cet": "Diphda", "Cha": "α Chamaeleontis", "Cir": "α Circini",
 "Col": "Phact", "Com": "β Comae Berenices", "CrA": "Meridiana", "CrB": "Alphecca", "Crv": "Gienah", "Crt": "Labrum",
 "Cru": "Acrux", "Cyg": "Deneb", "Del": "Rotanev", "Dor": "α Doradus", "Dra": "Eltanin", "Equ": "Kitalpha",
 "Eri": "Achernar", "For": "Dalim", "Gem": "Pollux", "Gru": "Alnair", "Her": "Kornephoros", "Hor": "α Horologii",
 "Hya": "Alphard", "Hyi": "β Hydri", "Ind": "α Indi", "Lac": "α Lacertae", "Leo": "Régulus", "LMi": "Praecipua",
 "Lep": "Arneb", "Lib": "Zubeneschamali", "Lup": "α Lupi", "Lyn": "α Lyncis", "Lyr": "Véga", "Men": "α Mensae",
 "Mic": "γ Microscopii", "Mon": "β Monocerotis", "Mus": "α Muscae", "Nor": "γ² Normae", "Oct": "ν Octantis",
 "Oph": "Rasalhague", "Ori": "Rigel", "Pav": "Peacock", "Peg": "Enif", "Per": "Mirfak", "Phe": "Ankaa",
 "Pic": "α Pictoris", "Psc": "Alpherg", "PsA": "Fomalhaut", "Pup": "Naos", "Pyx": "α Pyxidis", "Ret": "α Reticuli",
 "Sge": "γ Sagittae", "Sgr": "Kaus Australis", "Sco": "Antarès", "Scl": "α Sculptoris", "Sct": "α Scuti",
 "Ser": "Unukalhai", "Sex": "α Sextantis", "Tau": "Aldébaran", "Tel": "α Telescopii", "Tri": "β Trianguli",
 "TrA": "Atria", "Tuc": "α Tucanae", "UMa": "Alioth", "UMi": "Étoile polaire", "Vel": "Regor", "Vir": "Spica",
 "Vol": "β Volantis", "Vul": "Anser",
}
ZODIAC = {"Ari", "Tau", "Gem", "Cnc", "Leo", "Vir", "Lib", "Sco", "Sgr", "Cap", "Aqr", "Psc"}
# Qui a créé la constellation : Wikidata (découvreur P61 + date P575), noms raccourcis ; sans découvreur = antiquité (Ptolémée).
C_AUTHOR = {"Nicolas-Louis de Lacaille": "Lacaille", "Petrus Plancius": "Plancius", "Johannes Hevelius": "Hevelius"}
C_ORIGIN_FIX = {"Com": "Vopel, 1536", "CVn": "Hevelius, 1687", "Mus": "Plancius, 1597", "TrA": "Plancius, 1597",
                "Cru": "Plancius, 1598"}   # Wikidata donne plusieurs noms ou une date qui ne va pas
C_AREA_FIX = {"Cru": 68}   # surface absente de Wikidata (degrés carrés)
# Rareté : 2 Supernova, 4 Nébuleuse et 9 Stellaire choisies à la main (les plus connues), puis 22 Lunaire par célébrité.
C2_RARITY_FIX = {"Ori": "Supernova", "UMa": "Supernova",
                 "UMi": "Nébuleuse", "Cas": "Nébuleuse", "Cru": "Nébuleuse", "Sco": "Nébuleuse",
                 **{a: "Stellaire" for a in ("Cyg", "Lyr", "Leo", "Tau", "Gem", "Sgr", "Cen", "And", "CMa")}}

def thousands(n): return "{:,}".format(n).replace(",", " ")

kcat = load("catalog_constellations.json")
kflav = load("flavor_constellations.json")
kcredits = {c["key"]: c for c in load("credits_constellations.json", [])}
assert len(kcat) == 88 and all(o["abbr"] in C_STAR and o["abbr"] in kflav for o in kcat)
karea = {o["abbr"]: round(float(o["area"])) if o["area"] else C_AREA_FIX[o["abbr"]] for o in kcat}
krank = {a: i + 1 for i, a in enumerate(sorted(karea, key=lambda a: -karea[a]))}   # 1 = la plus grande
kr = rarities(sorted([o for o in kcat if o["abbr"] not in C2_RARITY_FIX], key=lambda o: -int(o["links"])), [0, 0, 0, 22])

# Rangées par nom français (sans tenir compte des accents)
def fold(s): return "".join(c for c in unicodedata.normalize("NFD", s) if unicodedata.category(c) != "Mn").lower()
for o in sorted(kcat, key=lambda o: fold(o["labelFr"])):
    ab = o["abbr"]
    key = o["key"]
    assert key not in keys, "clé en double : " + key
    keys.add(key)
    if ab in C_ORIGIN_FIX: origin = C_ORIGIN_FIX[ab]
    elif o["discoverer"]: origin = "%s, %s" % (C_AUTHOR.get(o["discoverer"][0], o["discoverer"][0]), o["date"][:4])
    else: origin = "Antiquité"
    r = krank[ab]
    stats = [("Étoile principale", C_STAR[ab]), ("Surface", "%s deg² (%s)" % (thousands(karea[ab]), "1re" if r == 1 else "%de" % r)),
             ("Origine", origin)]
    cr = photo_credit(kcredits, key)
    cards.append({
        "key": key, "set": CONST_SET, "name": o["labelFr"],
        "family": "Constellation du zodiaque" if ab in ZODIAC else "Constellation",
        "rarity": C2_RARITY_FIX.get(ab) or kr[id(o)],
        "visual": "Star", "c1": "AFC4FF", "c2": "1A2A5A", "size": 0.5, "flavor": kflav[ab],
        "stats": [{"label": l, "value": v} for l, v in stats],
        "photo": os.path.splitext(cr["photo"])[0] if cr else "",
        "credit": clean(cr["artist"])[:200] if cr else "",
        "license": cr["license"] if cr else "",
        "source": cr["source"] if cr else "",
    })

# ---------- Set « ÉTOILES CÉLÈBRES » : 50 étoiles choisies à la main (catalog_stars.json, fetch_stars.py) ----------
# Photos : la région du ciel avec l'étoile au centre (décidé le 18/12/2026), choisies après planche-contact (PHOTO_FIX de
# fetch_stars.py) ; download_photos.py stars (credits_stars.json). Nom, famille, stats et phrase écrits à la main ci-dessous
# (de mémoire, à relire : distances et tailles arrondies, valeurs courantes). Rangé juste après les Constellations (SET_ORDER).
STAR_SET = "ÉTOILES CÉLÈBRES"
# clé courte -> (nom, famille, constellation, distance, 3e stat (libellé, valeur), phrase)
STARS = {
 "sirius": ("Sirius", "Étoile blanche", "Grand Chien", "8,6 a.-l.", ("Taille", "1,7 × le Soleil"),
  "L'étoile la plus brillante de la nuit. Elle cache une petite compagne : une naine blanche."),
 "betelgeuse": ("Bételgeuse", "Supergéante rouge", "Orion", "environ 550 a.-l.", ("Taille", "environ 750 × le Soleil"),
  "À la place du Soleil, elle engloutirait Mars. Un jour, elle explosera en supernova."),
 "polaris": ("Étoile polaire", "Supergéante jaune", "Petite Ourse", "430 a.-l.", ("Taille", "environ 40 × le Soleil"),
  "Elle ne bouge presque pas dans le ciel : depuis des siècles, elle montre le nord aux voyageurs."),
 "vega": ("Véga", "Étoile blanche", "Lyre", "25 a.-l.", ("Taille", "2,5 × le Soleil"),
  "La première étoile photographiée, en 1850. Dans 12 000 ans, ce sera elle l'étoile polaire."),
 "rigel": ("Rigel", "Supergéante bleue", "Orion", "860 a.-l.", ("Taille", "79 × le Soleil"),
  "Le pied d'Orion brille autant que 100 000 Soleils réunis."),
 "proxima-centauri": ("Proxima du Centaure", "Naine rouge", "Centaure", "4,2 a.-l.", ("Taille", "0,15 × le Soleil"),
  "L'étoile la plus proche du Soleil. Pourtant, elle est trop faible pour être vue à l'œil nu."),
 "alpha-centauri": ("Alpha du Centaure", "Étoile triple", "Centaure", "4,4 a.-l.", ("Taille", "1,2 × le Soleil"),
  "Nos plus proches voisines : deux soleils jaunes qui dansent ensemble, et la petite Proxima."),
 "antares": ("Antarès", "Supergéante rouge", "Scorpion", "550 a.-l.", ("Taille", "environ 700 × le Soleil"),
  "Son nom veut dire « rivale de Mars » : elles ont la même couleur rouge dans le ciel."),
 "aldebaran": ("Aldébaran", "Géante orange", "Taureau", "65 a.-l.", ("Taille", "45 × le Soleil"),
  "L'œil rouge du Taureau. La sonde Pioneer 10 file vers elle : arrivée dans 2 millions d'années."),
 "arcturus": ("Arcturus", "Géante orange", "Bouvier", "37 a.-l.", ("Taille", "25 × le Soleil"),
  "En 1933, sa lumière captée par un télescope a allumé l'Exposition universelle de Chicago."),
 "canopus": ("Canopus", "Géante blanche", "Carène", "310 a.-l.", ("Taille", "71 × le Soleil"),
  "La deuxième étoile la plus brillante de la nuit. Les sondes spatiales s'en servent pour se repérer."),
 "altair": ("Altaïr", "Étoile blanche", "Aigle", "17 a.-l.", ("Taille", "1,8 × le Soleil"),
  "Elle fait un tour sur elle-même en 9 heures : elle en est toute aplatie."),
 "deneb": ("Deneb", "Supergéante blanche", "Cygne", "environ 2 600 a.-l.", ("Taille", "environ 200 × le Soleil"),
  "Si loin, et pourtant si brillante : l'une des étoiles les plus lumineuses visibles à l'œil nu."),
 "eta-carinae": ("Êta Carinae", "Hypergéante bleue", "Carène", "7 500 a.-l.", ("Masse", "environ 100 × le Soleil"),
  "En 1843, elle a explosé sans mourir et est devenue l'une des plus brillantes du ciel."),
 "capella": ("Capella", "Géante jaune", "Cocher", "43 a.-l.", ("Taille", "12 × le Soleil"),
  "« La petite chèvre » cache en fait quatre étoiles : deux géantes jaunes et deux naines rouges."),
 "procyon": ("Procyon", "Étoile blanche", "Petit Chien", "11,5 a.-l.", ("Taille", "2 × le Soleil"),
  "Son nom veut dire « avant le chien » : elle se lève juste avant Sirius."),
 "spica": ("Spica", "Étoile bleue", "Vierge", "250 a.-l.", ("Taille", "7,5 × le Soleil"),
  "« L'épi de blé » : deux étoiles bleues qui tournent l'une autour de l'autre en 4 jours."),
 "regulus": ("Régulus", "Étoile bleue", "Lion", "79 a.-l.", ("Taille", "4 × le Soleil"),
  "Le cœur du Lion tourne si vite sur lui-même qu'un peu plus, il se déchirerait."),
 "pollux": ("Pollux", "Géante orange", "Gémeaux", "34 a.-l.", ("Taille", "9 × le Soleil"),
  "Plus brillante que son jumeau Castor, et une planète géante tourne autour d'elle."),
 "castor": ("Castor", "Étoile sextuple", "Gémeaux", "51 a.-l.", ("Taille", "2,4 × le Soleil"),
  "À l'œil nu, une seule étoile. De près : six soleils qui tournent ensemble."),
 "fomalhaut": ("Fomalhaut", "Étoile blanche", "Poisson austral", "25 a.-l.", ("Taille", "1,8 × le Soleil"),
  "Un immense anneau de poussière l'entoure, comme un œil géant posé dans l'espace."),
 "mizar": ("Mizar", "Étoile quadruple", "Grande Ourse", "83 a.-l.", ("Taille", "2,4 × le Soleil"),
  "La première étoile double découverte au télescope, vers 1617. En vrai, elle en compte quatre."),
 "mira": ("Mira", "Géante rouge", "Baleine", "300 a.-l.", ("Taille", "environ 330 × le Soleil"),
  "« La merveilleuse » disparaît et réapparaît dans le ciel tous les 11 mois."),
 "barnard": ("Étoile de Barnard", "Naine rouge", "Ophiuchus", "6 a.-l.", ("Taille", "0,2 × le Soleil"),
  "L'étoile qui file le plus vite dans notre ciel : la largeur de la Lune en 180 ans."),
 "vy-cma": ("VY Canis Majoris", "Hypergéante rouge", "Grand Chien", "3 900 a.-l.", ("Taille", "environ 1 400 × le Soleil"),
  "L'une des plus grosses étoiles connues : un avion mettrait près de 800 ans à en faire le tour."),
 "achernar": ("Achernar", "Étoile bleue", "Éridan", "140 a.-l.", ("Taille", "environ 10 × le Soleil"),
  "« La fin du fleuve » tourne si vite qu'elle est bien plus large que haute."),
 "bellatrix": ("Bellatrix", "Géante bleue", "Orion", "250 a.-l.", ("Taille", "6 × le Soleil"),
  "« La guerrière » marque l'épaule d'Orion, le chasseur du ciel d'hiver."),
 "alnitak": ("Alnitak", "Supergéante bleue", "Orion", "1 200 a.-l.", ("Taille", "20 × le Soleil"),
  "Le bout de la ceinture d'Orion, juste à côté de la nébuleuse de la Tête de Cheval."),
 "alnilam": ("Alnilam", "Supergéante bleue", "Orion", "2 000 a.-l.", ("Taille", "42 × le Soleil"),
  "Au milieu de la ceinture d'Orion, elle brille comme des centaines de milliers de Soleils."),
 "mintaka": ("Mintaka", "Géante bleue", "Orion", "1 200 a.-l.", ("Taille", "16 × le Soleil"),
  "Presque pile sur l'équateur du ciel : on peut la voir de partout sur Terre."),
 "albireo": ("Albiréo", "Étoile double colorée", "Cygne", "430 a.-l.", ("Taille", "environ 70 × le Soleil"),
  "Au télescope, une étoile dorée et une étoile bleue côte à côte : un bijou du ciel."),
 "alioth": ("Alioth", "Étoile blanche", "Grande Ourse", "83 a.-l.", ("Taille", "4 × le Soleil"),
  "La plus brillante de la Grande Ourse, dans le manche de la casserole."),
 "alkaid": ("Alkaïd", "Étoile bleue", "Grande Ourse", "104 a.-l.", ("Taille", "3,4 × le Soleil"),
  "Elle marque le bout du manche de la Grande Casserole."),
 "alcor": ("Alcor", "Étoile blanche", "Grande Ourse", "82 a.-l.", ("Taille", "1,8 × le Soleil"),
  "Autrefois, la voir à côté de Mizar était un test de bonne vue."),
 "hadar": ("Hadar", "Géante bleue", "Centaure", "390 a.-l.", ("Taille", "9 × le Soleil"),
  "Avec Alpha du Centaure, elle pointe vers la Croix du Sud."),
 "acrux": ("Acrux", "Étoile multiple", "Croix du Sud", "320 a.-l.", ("Taille", "7 × le Soleil"),
  "Le pied de la Croix du Sud brille sur plusieurs drapeaux, dont ceux de l'Australie et du Brésil."),
 "mimosa": ("Mimosa", "Géante bleue", "Croix du Sud", "280 a.-l.", ("Taille", "8 × le Soleil"),
  "Elle palpite : sa lumière change un tout petit peu toutes les 6 heures."),
 "thuban": ("Thuban", "Géante blanche", "Dragon", "300 a.-l.", ("Taille", "3,4 × le Soleil"),
  "Quand les Égyptiens construisaient les pyramides, c'était elle l'étoile polaire."),
 "v838-mon": ("V838 Monocerotis", "Étoile variable", "Licorne", "environ 19 000 a.-l.", ("Éruption", "2002"),
  "En 2002, elle s'est mise à briller d'un coup, et son flash a éclairé la poussière tout autour d'elle."),
 "wr124": ("WR 124", "Étoile Wolf-Rayet", "Flèche", "15 000 a.-l.", ("Masse", "environ 30 × le Soleil"),
  "Elle crache son gaz dans l'espace : James Webb a photographié ce feu d'artifice en 2023."),
 "rs-pup": ("RS Puppis", "Étoile variable", "Poupe", "6 500 a.-l.", ("Taille", "environ 200 × le Soleil"),
  "Elle gonfle et dégonfle tous les 41 jours, et ses éclairs illuminent la poussière qui l'entoure."),
 "zeta-oph": ("Zêta Ophiuchi", "Étoile bleue", "Ophiuchus", "environ 400 a.-l.", ("Taille", "8 × le Soleil"),
  "Elle fonce dans l'espace en poussant devant elle une vague de gaz, comme l'étrave d'un bateau."),
 "pistol-star": ("Étoile du Pistolet", "Hypergéante bleue", "Sagittaire", "25 000 a.-l.", ("Taille", "environ 300 × le Soleil"),
  "Cachée près du centre de la Voie lactée, elle brille comme plus d'un million de Soleils."),
 "gamma-cas": ("Gamma Cassiopeiae", "Étoile bleue", "Cassiopée", "550 a.-l.", ("Taille", "10 × le Soleil"),
  "Le milieu du « W » de Cassiopée. Elle tourne si vite qu'elle perd du gaz par son équateur."),
 "methuselah": ("Étoile Mathusalem", "Étoile sous-géante", "Balance", "190 a.-l.", ("Âge", "environ 12 milliards d'années"),
  "L'une des plus vieilles étoiles connues : elle brillait déjà peu après la naissance de l'Univers."),
 "rho-cas": ("Rhô Cassiopeiae", "Hypergéante jaune", "Cassiopée", "environ 3 400 a.-l.", ("Taille", "environ 500 × le Soleil"),
  "Une étoile rarissime : tous les 50 ans environ, elle crache autant de matière que 10 000 Terres."),
 "r136a1": ("R136a1", "Étoile Wolf-Rayet", "Dorade", "160 000 a.-l.", ("Masse", "environ 200 × le Soleil"),
  "L'étoile la plus massive connue, cachée dans la nébuleuse de la Tarentule."),
 "epsilon-eridani": ("Epsilon Eridani", "Naine orange", "Éridan", "10,5 a.-l.", ("Taille", "0,7 × le Soleil"),
  "Une jeune étoile toute proche, entourée d'anneaux de poussière et d'au moins une planète."),
 "uy-scuti": ("UY Scuti", "Supergéante rouge", "Écu de Sobieski", "environ 5 900 a.-l.", ("Taille", "environ 900 × le Soleil"),
  "Longtemps la plus grosse étoile connue : des centaines de millions de Soleils y tiendraient."),
 "tabby": ("Étoile de Tabby", "Étoile variable", "Cygne", "1 470 a.-l.", ("Taille", "1,6 × le Soleil"),
  "Sa lumière baisse parfois de 20 % sans prévenir. On a même parlé d'extraterrestres !"),
}
# Rareté : 3 Supernova, 4 Nébuleuse et 7 Stellaire choisies à la main (les plus célèbres), puis 12 Lunaire par célébrité
# (nombre de langues Wikipédia), le reste Poussière. Les Supernova ont un pouvoir de combat (Battle.Powers).
STAR_RARITY_FIX = {"sirius": "Supernova", "betelgeuse": "Supernova", "polaris": "Supernova",
    **{s: "Nébuleuse" for s in ("vega", "rigel", "proxima-centauri", "alpha-centauri")},
    **{s: "Stellaire" for s in ("antares", "aldebaran", "arcturus", "canopus", "altair", "deneb", "eta-carinae")}}
# couleur de l'étoile (mot de la famille) -> (couleur1, couleur2) de l'illustration de secours
STAR_LOOK = {"rouge": ("FF7A50", "7A1F10"), "orange": ("FFB060", "8A4A1A"), "jaune": ("FFE08A", "8A6A20"),
             "blanche": ("F2F4FF", "6A7AAA"), "bleue": ("9FC4FF", "2A4A9A"), "": ("FFF0D0", "6A5A3A")}

scat = load("catalog_stars.json")
sscredits = {c["key"]: c for c in load("credits_stars.json", [])}
assert sorted(STARS) == sorted(o["key"][5:] for o in scat), "STARS et catalog_stars.json n'ont pas les mêmes étoiles"
sr = rarities(sorted([o for o in scat if o["key"][5:] not in STAR_RARITY_FIX], key=lambda o: -int(o["links"])), [0, 0, 0, 12])
for o in sorted(scat, key=lambda o: fold(STARS[o["key"][5:]][0])):   # rangées par nom français
    key, short = o["key"], o["key"][5:]
    assert key not in keys, "clé en double : " + key
    keys.add(key)
    name, family, const, dist, third, flavor = STARS[short]
    c1, c2 = next(v for k, v in STAR_LOOK.items() if k in family)
    cr = photo_credit(sscredits, key)
    cards.append({
        "key": key, "set": STAR_SET, "name": name, "family": family,
        "rarity": STAR_RARITY_FIX.get(short) or sr[id(o)], "visual": "Star",
        "c1": c1, "c2": c2, "size": 0.6, "flavor": flavor,
        "stats": [{"label": l, "value": v} for l, v in [("Constellation", const), ("Distance", dist), third]],
        "photo": os.path.splitext(cr["photo"])[0] if cr else "",
        "credit": clean(cr["artist"])[:200] if cr else "",
        "license": cr["license"] if cr else "",
        "source": cr["source"] if cr else "",
    })

# ---------- Set « MERVEILLES DU CIEL » : 50 phénomènes choisis à la main (catalog_sky.json : nom, famille, rareté, photo) ----------
# Photos : download_photos.py sky (crédits dans credits_sky.json).
# clé -> (cause, moment, 3e info, phrase). « Moment » : 4 valeurs seulement, pour que les questions du quiz restent claires.
SKY_SET = "MERVEILLES DU CIEL"
J, N, C, JN = "Le jour", "La nuit", "Au crépuscule", "Jour et nuit"
ICE, DROPS, ELEC, MOONSUN, DUST = "Cristaux de glace", "Gouttes d'eau", "Électricité", "Lune devant le Soleil", "Poussières de comète"
SKY = {
 "total-solar-eclipse": (MOONSUN, J, ("Durée", "jusqu'à 7 min"), "En plein jour, la Lune cache le Soleil : il fait nuit quelques minutes et sa couronne apparaît."),
 "aurora": ("Vent solaire", N, ("Altitude", "100 – 300 km"), "Des particules venues du Soleil font briller l'air près des pôles, comme un rideau de lumière."),
 "milky-way": ("Notre galaxie", N, ("Diamètre", "environ 100 000 a.-l."), "Cette bande laiteuse, c'est notre galaxie vue de l'intérieur : des milliards d'étoiles."),
 "annular-eclipse": (MOONSUN, J, ("Durée", "jusqu'à 12 min"), "La Lune est trop loin pour cacher tout le Soleil : il reste un anneau de feu."),
 "blood-moon": ("Ombre de la Terre", N, ("Durée", "jusqu'à 1 h 47"), "La lumière rouge de tous les couchers de soleil de la Terre teinte la Lune."),
 "diamond-ring": (MOONSUN, J, ("Durée", "quelques secondes"), "Le dernier rayon de Soleil passe entre les montagnes de la Lune, juste avant la nuit."),
 "gigantic-jet": (ELEC, N, ("Altitude", "jusqu'à 90 km"), "Un éclair à l'envers : il part du haut de l'orage et monte jusqu'au bord de l'espace."),
 "steve": ("Gaz très chaud", N, ("Température", "3 000 °C"), "Un ruban mauve repéré par des chasseurs d'aurores. Son nom vient d'un dessin animé !"),
 "noctilucent-clouds": (ICE, C, ("Altitude", "environ 80 km"), "Les nuages les plus hauts du monde brillent en été, longtemps après le coucher du soleil."),
 "nacreous-clouds": (ICE, C, ("Altitude", "15 – 25 km"), "Des nuages de glace aux couleurs de coquillage, qui se forment en hiver près des pôles."),
 "volcanic-lightning": ("Cendres qui se frottent", JN, ("Température", "30 000 °C"), "Les cendres du volcan se frottent et créent des éclairs. Ici, le Taal, aux Philippines."),
 "transit-venus": ("Vénus devant le Soleil", J, ("Prochaine fois", "2117"), "Le petit rond noir, c'est Vénus. Son dernier passage devant le Soleil date de 2012."),
 "great-conjunction-2020": ("Planètes alignées", C, ("Prochaine fois", "2040"), "Le 21 décembre 2020, Jupiter et Saturne se frôlaient. Du jamais vu depuis 1623."),
 "perseids": (DUST, N, ("Mois", "Août"), "Chaque été, les poussières d'une comète : jusqu'à 100 étoiles filantes par heure."),
 "supermoon": ("Lune au plus près", N, ("Distance", "environ 357 000 km"), "Quand la pleine Lune passe au plus près de la Terre, elle paraît un peu plus grande."),
 "zodiacal-light": ("Poussière entre les planètes", C, ("Où", "Loin des villes"), "Un grand cône de lumière pâle : le Soleil éclaire la poussière qui flotte entre les planètes."),
 "sprite": (ELEC, N, ("Altitude", "50 – 90 km"), "Un éclair rouge géant, bien au-dessus des orages. Il dure moins d'un dixième de seconde."),
 "green-flash": ("Air qui dévie la lumière", C, ("Durée", "1 – 2 s"), "Juste quand le Soleil disparaît, son dernier bord peut devenir vert."),
 "moonbow": (DROPS, N, ("Angle", "42°"), "Un arc-en-ciel fait par la Lune. Il est si pâle que l'œil le voit presque blanc."),
 "brocken-spectre": (DROPS, J, ("Où", "Montagne"), "Ton ombre géante sur le brouillard, entourée de couleurs. Elle a fait peur à bien des randonneurs."),
 "light-pillars": (ICE, N, ("Forme", "Colonne"), "Les lumières de la ville se reflètent sur des cristaux qui flottent dans l'air glacé."),
 "fireball": ("Roche venue de l'espace", N, ("Vitesse", "jusqu'à 72 km/s"), "Une étoile filante plus brillante que Vénus. Les plus grosses laissent tomber des météorites."),
 "leonids": (DUST, N, ("Mois", "Novembre"), "En novembre 1833, il en tombait des dizaines de milliers par heure !"),
 "transit-mercury": ("Mercure devant le Soleil", J, ("Prochaine fois", "2032"), "Le minuscule point noir, c'est Mercure. Cela arrive 13 ou 14 fois par siècle."),
 "iss-transit": ("Station devant le Soleil", J, ("Durée", "environ 1 s"), "La Station spatiale file devant le Soleil à 28 000 km/h. Pas le temps de cligner des yeux !"),
 "analemma": ("Terre penchée", J, ("Durée", "365 jours"), "Le Soleil photographié à la même heure pendant un an : il dessine un 8 dans le ciel."),
 "solar-halo": (ICE, J, ("Angle", "22°"), "Des cristaux de glace, dans des nuages très hauts, dessinent un cercle autour du Soleil."),
 "sun-dog": (ICE, J, ("Angle", "22°"), "Deux taches brillantes de chaque côté du Soleil. On les appelle aussi parhélies."),
 "parhelic-circle": (ICE, J, ("Forme", "Cercle"), "Un grand cercle blanc qui peut faire le tour du ciel, à la hauteur du Soleil."),
 "circumzenithal-arc": (ICE, J, ("Forme", "Arc"), "Un sourire de couleurs au-dessus de ta tête. Il n'apparaît que si le Soleil est assez bas."),
 "circumhorizontal-arc": (ICE, J, ("Forme", "Bande"), "Ni feu ni pluie : des cristaux de glace, et un Soleil très haut dans le ciel."),
 "tangent-arc": (ICE, J, ("Forme", "Arc"), "Il se pose sur le haut du halo solaire, et change de forme quand le Soleil monte."),
 "sun-pillar": (ICE, C, ("Forme", "Colonne"), "Une colonne de lumière au-dessus du Soleil couchant, reflétée par des cristaux de glace."),
 "double-rainbow": (DROPS, J, ("Angle", "42° / 51°"), "Regarde bien : dans le deuxième arc, les couleurs sont à l'envers !"),
 "fogbow": (DROPS, J, ("Forme", "Arc"), "Un arc-en-ciel presque blanc : les gouttes du brouillard sont trop petites."),
 "glory": (DROPS, J, ("Où", "Depuis un avion"), "Cherche l'ombre de ton avion sur les nuages : elle est parfois entourée d'anneaux de couleur."),
 "lunar-corona": (DROPS, N, ("Forme", "Disque"), "Des anneaux colorés tout contre la Lune, quand un nuage très fin passe devant elle."),
 "iridescent-clouds": (DROPS, J, ("Forme", "Taches"), "Des gouttes minuscules leur donnent des couleurs de bulle de savon."),
 "lenticular-cloud": ("Vent et montagnes", J, ("Forme", "Soucoupe"), "Avec sa forme de soucoupe, on l'a souvent pris pour un ovni."),
 "mammatus": ("Air froid qui descend", J, ("Forme", "Poches"), "Des poches qui pendent sous les nuages, souvent près d'un gros orage."),
 "crepuscular-rays": ("Ombre des nuages", C, ("Forme", "Rayons"), "Ces rayons sont presque parallèles : c'est la perspective qui les écarte, comme une route."),
 "anticrepuscular-rays": ("Ombre des nuages", C, ("Forme", "Rayons"), "Ces rayons semblent se rejoindre à l'opposé du Soleil : il faut lui tourner le dos pour les voir."),
 "belt-of-venus": ("Ombre de la Terre", C, ("Forme", "Bande"), "Une bande rose face au Soleil couchant. Le bleu en dessous est l'ombre de la Terre."),
 "alpenglow": ("Soleil très bas", C, ("Où", "Montagne"), "Au lever ou au coucher du soleil, les sommets s'allument en rose et en rouge."),
 "airglow": ("Air qui brille", N, ("Altitude", "environ 90 km"), "Même sans Lune ni lampes, la nuit n'est jamais toute noire : l'air brille un peu tout seul."),
 "lightning": (ELEC, JN, ("Température", "30 000 °C"), "Un éclair est cinq fois plus chaud que la surface du Soleil."),
 "earthshine": ("Reflet de la Terre", C, ("Forme", "Croissant"), "La partie sombre de la Lune est éclairée par la Terre. Léonard de Vinci l'avait compris."),
 "full-moon": ("Soleil en face", N, ("Cycle", "29,5 jours"), "Le Soleil éclaire toute la face que nous voyons, toutes les 4 semaines environ."),
 "star-trails": ("Terre qui tourne", N, ("Durée", "plusieurs heures"), "Une très longue photo : la Terre tourne, et les étoiles deviennent des cercles."),
 "meteor": ("Poussières de l'espace", N, ("Vitesse", "jusqu'à 72 km/s"), "Une poussière qui brûle dans l'air, souvent pas plus grosse qu'un grain de sable."),
}
skycat = load("catalog_sky.json")
skycredits = {c["key"]: c for c in load("credits_sky.json", [])}
assert sorted(SKY) == sorted(o["key"][4:] for o in skycat), "SKY et catalog_sky.json n'ont pas les mêmes cartes"
for o in sorted(skycat, key=lambda o: fold(o["name"])):   # rangées par nom français
    key = o["key"]
    assert key not in keys, "clé en double : " + key
    keys.add(key)
    cause, moment, third, flavor = SKY[key[4:]]
    cr = photo_credit(skycredits, key)
    cards.append({
        "key": key, "set": SKY_SET, "name": o["name"], "family": o["family"], "rarity": o["rarity"], "visual": "Star",
        "c1": "8FE3D0", "c2": "2A3A7A", "size": 0.6, "flavor": flavor,
        "stats": [{"label": l, "value": v} for l, v in [("Cause", cause), ("Moment", moment), third]],
        "photo": os.path.splitext(cr["photo"])[0] if cr else "",
        "credit": clean(cr["artist"])[:200] if cr else "",
        "license": cr["license"] if cr else "",
        "source": cr["source"] if cr else "",
    })

# ---------- Set « LA TERRE VUE DE L'ESPACE » : 50 photos de la NASA choisies à la main (catalog_earth.json : nom, famille, rareté, photo) ----------
# Photos : download_nasa.py earth (crédits dans credits_earth.json). Uniquement des photos de la NASA, dans le domaine public.
# clé -> (où, vue depuis, 3e info, phrase)
EARTH_SET = "LA TERRE VUE DE L'ESPACE"
ISS, NAV, SAT = "Station spatiale", "Navette spatiale", "Satellite"
EARTH = {
 "blue-marble": ("Toute la Terre", SAT, ("Diamètre", "12 742 km"), "Notre maison, vue par un satellite qui l'a photographiée bande par bande."),
 "earthrise": ("Au-dessus de la Lune", "Apollo 11", ("Distance", "384 400 km"), "En juillet 1969, l'équipage d'Apollo 11 voit la Terre se lever derrière la Lune."),
 "nile-night": ("Égypte", ISS, ("Longueur", "environ 6 650 km"), "Une fleur de lumière dans le désert : presque tous les Égyptiens vivent près du Nil."),
 "pale-blue-dot": ("Vue des confins", "Voyager 1", ("Distance", "6 milliards de km"), "Ce petit point dans le rayon de lumière, c'est nous, photographiés par Voyager 1 en 1990."),
 "hurricane-isabel": ("Océan Atlantique", ISS, ("Vents", "jusqu'à 270 km/h"), "En 2003, la Station survole l'œil d'Isabel. Au centre, le vent est presque calme."),
 "richat": ("Mauritanie", ISS, ("Diamètre", "environ 40 km"), "On croyait à un cratère d'astéroïde. C'est un dôme de roche usé par le temps."),
 "great-barrier-reef": ("Australie", NAV, ("Longueur", "environ 2 300 km"), "Des milliers de récifs bâtis par de minuscules animaux, et visibles depuis l'espace."),
 "sarychev": ("Îles Kouriles", ISS, ("Date", "juin 2009"), "Quel coup de chance : la Station passait juste au-dessus au début de l'éruption !"),
 "everest": ("Népal et Chine", ISS, ("Altitude", "8 849 m"), "Le plus haut sommet du monde grandit encore, de quelques millimètres par an."),
 "bahamas": ("Bahamas", ISS, ("Profondeur", "quelques mètres"), "Ce n'est pas un tableau : les courants sculptent le sable sous une eau très claire."),
 "betsiboka": ("Madagascar", ISS, ("Longueur", "environ 525 km"), "La terre rouge arrachée par la pluie colore tout le fleuve, jusqu'à la mer."),
 "manicouagan": ("Canada", NAV, ("Âge", "environ 214 millions d'années"), "Un astéroïde a creusé ce cratère. L'eau en a fait un lac en forme d'anneau."),
 "etna": ("Italie", ISS, ("Date", "octobre 2002"), "Un des volcans les plus actifs du monde. Ce jour-là, ses cendres filaient vers l'Afrique."),
 "lena-delta": ("Russie", SAT, ("Surface", "environ 30 000 km²"), "Ces couleurs sont ajoutées. En vrai, ce delta est gelé environ 7 mois par an."),
 "kilimanjaro": ("Tanzanie", ISS, ("Altitude", "5 895 m"), "Le toit de l'Afrique. Il a perdu plus de 80 % de ses glaces en un siècle."),
 "grand-canyon": ("États-Unis", ISS, ("Profondeur", "environ 1 600 m"), "Le fleuve Colorado le creuse depuis 5 ou 6 millions d'années."),
 "uyuni": ("Bolivie", ISS, ("Surface", "environ 10 000 km²"), "Le plus grand désert de sel du monde. La montagne sombre est le volcan Tunupa."),
 "bora-bora": ("Polynésie française", ISS, ("Surface", "environ 30 km²"), "Un vieux volcan qui s'enfonce doucement dans la mer, entouré d'un anneau de corail."),
 "ucayali": ("Pérou", ISS, ("Longueur", "environ 1 800 km"), "Il serpente dans la forêt et change souvent de lit. Plus loin, il devient l'Amazone."),
 "venice": ("Italie", ISS, ("Îles", "plus de 100"), "Une ville bâtie sur l'eau : le Grand Canal dessine un S au milieu des toits."),
 "italy-night": ("Italie", ISS, ("Longueur", "environ 1 200 km"), "La botte se dessine toute seule : beaucoup de villes brillent le long des côtes."),
 "namib": ("Namibie", NAV, ("Âge", "plus de 50 millions d'années"), "Il n'y pleut presque jamais : les animaux boivent le brouillard venu de l'océan."),
 "baikal": ("Russie", ISS, ("Diamètre", "4,4 km"), "Un anneau mystérieux de glace fine, sur le lac le plus profond du monde."),
 "moon-horizon": ("Au-dessus de la Terre", ISS, ("Distance", "384 400 km"), "Entre la Lune et nous, une fine couche bleue : c'est tout l'air que nous respirons."),
 "okavango": ("Botswana", ISS, ("Surface", "jusqu'à 15 000 km²"), "Ce fleuve n'arrive jamais à la mer : il se perd dans le désert du Kalahari."),
 "karman": ("Îles Aléoutiennes", SAT, ("Forme", "Spirales"), "Le vent contourne des îles et laisse des tourbillons. Les couleurs sont ajoutées."),
 "cleveland": ("Alaska", ISS, ("Altitude", "1 730 m"), "En mai 2006, un astronaute le voit fumer et prévient les scientifiques."),
 "dead-sea": ("Moyen-Orient", ISS, ("Altitude", "environ -430 m"), "Le rivage le plus bas du monde. L'eau est si salée qu'on y flotte sans nager."),
 "great-salt-lake": ("États-Unis", ISS, ("Longueur", "environ 120 km"), "Une voie ferrée le coupe en deux. D'un côté, des microbes colorent l'eau en rose."),
 "iceland": ("Atlantique Nord", SAT, ("Surface", "103 000 km²"), "En plein hiver, l'île est toute blanche. Dessous dorment une trentaine de volcans."),
 "ireland": ("Europe", SAT, ("Surface", "environ 84 000 km²"), "On l'appelle l'île d'émeraude : la pluie la garde verte toute l'année."),
 "greenland-lakes": ("Groenland", SAT, ("Mois", "Juin"), "En été, la glace fond en surface et forme des lacs d'un bleu éclatant."),
 "patagonia-glacier": ("Argentine", ISS, ("Mois", "Février"), "La glace coule comme un fleuve très lent, puis se casse en icebergs dans le lac."),
 "london": ("Royaume-Uni", ISS, ("Habitants", "environ 9 millions"), "Cherche le grand anneau de lumière autour de la ville : c'est l'autoroute M25."),
 "tokyo": ("Japon", ISS, ("Habitants", "environ 37 millions"), "Une des plus grandes villes du monde. Vue d'ici, elle brille comme une étoile."),
 "new-york": ("États-Unis", ISS, ("Habitants", "environ 20 millions"), "La bande de terre qui s'avance dans l'océan, c'est Long Island."),
 "sinai": ("Égypte", NAV, ("Surface", "environ 60 000 km²"), "Deux bras de mer entourent ce triangle de désert, entre l'Afrique et l'Asie."),
 "sahara-dust": ("Océan Atlantique", SAT, ("Distance", "plus de 5 000 km"), "Le vent l'emporte jusqu'en Amérique, où elle nourrit la forêt amazonienne."),
 "issaouane": ("Algérie", ISS, ("Surface", "environ 38 000 km²"), "Une mer de sable. Ces dunes ont mis des centaines de milliers d'années à grandir."),
 "ship-tracks": ("Océan Pacifique", SAT, ("Forme", "Traits"), "Chaque trait est un nuage né de la fumée d'un navire."),
 "round-fields": ("Arabie saoudite", NAV, ("Diamètre", "environ 1 km"), "Un long bras d'arrosage tourne autour d'un puits : chaque rond est un champ."),
 "dubai": ("Émirats arabes unis", ISS, ("Îles", "environ 300"), "Un palmier et une carte du monde, dessinés avec du sable posé dans la mer."),
 "gibraltar": ("Espagne et Maroc", ISS, ("Largeur", "environ 14 km"), "D'un côté l'Europe, de l'autre l'Afrique : ici, elles se touchent presque."),
 "galapagos": ("Équateur", SAT, ("Distance", "1 000 km de la côte"), "Leurs animaux uniques ont aidé Charles Darwin à comprendre l'évolution."),
 "ounianga": ("Tchad", ISS, ("Pluie", "moins de 2 mm par an"), "Des lacs en plein Sahara ! Leur eau vient du sous-sol, et les dunes les découpent."),
 "iceberg": ("Géorgie du Sud", ISS, ("Longueur", "11 km"), "Le bleu clair, c'est de l'eau de fonte posée sur la glace."),
 "storm-anvil": ("Afrique", ISS, ("Altitude", "environ 15 km"), "Le nuage monte si haut qu'il s'aplatit, comme contre un plafond invisible."),
 "plankton": ("Atlantique Nord", SAT, ("Mois", "Août"), "Ces volutes bleues sont faites d'algues trop petites pour être vues une par une."),
 "orbital-sunset": ("Océan Indien", ISS, ("Cycle", "environ 90 min"), "À bord de la Station, on voit 16 couchers de soleil par jour !"),
 "kamchatka-ice": ("Russie", ISS, ("Date", "mars 2012"), "Les courants font tourner la glace de mer, comme du lait dans une tasse de café."),
}
earthcat = load("catalog_earth.json")
earthcredits = {c["key"]: c for c in load("credits_earth.json", [])}
assert sorted(EARTH) == sorted(o["key"][6:] for o in earthcat), "EARTH et catalog_earth.json n'ont pas les mêmes cartes"
for o in sorted(earthcat, key=lambda o: fold(o["name"])):   # rangées par nom français
    key = o["key"]
    assert key not in keys, "clé en double : " + key
    keys.add(key)
    where, seen_from, third, flavor = EARTH[key[6:]]
    cr = photo_credit(earthcredits, key)
    cards.append({
        "key": key, "set": EARTH_SET, "name": o["name"], "family": o["family"], "rarity": o["rarity"], "visual": "Ocean",
        "c1": "5FC4F0", "c2": "17406E", "size": 0.7, "flavor": flavor,
        "stats": [{"label": l, "value": v} for l, v in [("Où", where), ("Vue depuis", seen_from), third]],
        "photo": os.path.splitext(cr["photo"])[0] if cr else "",
        "credit": clean(cr["artist"])[:200] if cr else "",
        "license": cr["license"] if cr else "",
        "source": cr["source"] if cr else "",
    })

# ---------- Set « UNIVERS EXTRÊME » : 50 objets choisis à la main (catalog_extreme.json : nom, famille, rareté, photo, crédit) ----------
# Photos : download_sites.py extreme (crédits dans credits_extreme.json). Sites officiels ESA/Hubble, ESA/Webb, ESO, NOIRLab (CC BY 4.0) et NASA (domaine public).
# clé -> (constellation, distance ou autre 2e info, 3e info, phrase)
EXTREME_SET = "UNIVERS EXTRÊME"
EXTREME = {
 "m87-shadow": ("Vierge", "55 millions d'a.-l.", ("Masse", "6,5 milliards de Soleils"), "La toute première photo d'un trou noir, montrée en avril 2019. Au centre, son ombre."),
 "cas-a": ("Cassiopée", "11 000 a.-l.", ("Diamètre", "environ 10 a.-l."), "Une étoile a explosé ici il y a environ 340 ans. Ses débris filent toujours."),
 "cmb": ("Tout le ciel", ("Âge", "13,8 milliards d'années"), ("Température", "-270 °C"), "La plus vieille lumière qu'on puisse voir : l'Univers venait à peine de naître."),
 "sgr-a": ("Sagittaire", "27 000 a.-l.", ("Masse", "4 millions de Soleils"), "Le trou noir géant au centre de notre galaxie, photographié par huit observatoires."),
 "hercules-a": ("Hercule", "2 milliards d'a.-l.", ("Masse", "2,5 milliards de Soleils"), "Son trou noir lance deux jets immenses. En rose, ce sont leurs ondes radio."),
 "first-deep-field": ("Poisson volant", "4,6 milliards d'a.-l.", ("Date", "juillet 2022"), "Un bout de ciel grand comme un grain de sable à bout de bras : des milliers de galaxies !"),
 "mystic-mountain": ("Carène", "7 500 a.-l.", ("Hauteur", "3 a.-l."), "Une montagne de gaz et de poussière. Des étoiles se cachent à l'intérieur."),
 "arp273": ("Andromède", "300 millions d'a.-l.", ("Galaxies", "2"), "La petite a frôlé la grande et l'a déformée. Ensemble, elles dessinent une rose."),
 "cartwheel": ("Sculpteur", "500 millions d'a.-l.", ("Forme", "Anneau"), "Une petite galaxie l'a traversée. Depuis, l'anneau grandit comme une vague dans l'eau."),
 "crab-pulsar": ("Taureau", "6 500 a.-l.", ("Rotation", "30 tours par seconde"), "Au cœur du Crabe, une étoile morte grande comme une ville tourne à toute vitesse."),
 "hand": ("Compas", "17 000 a.-l.", ("Rotation", "7 tours par seconde"), "Une étoile morte d'environ 20 km souffle ce nuage. On dirait une main, c'est un hasard."),
 "vela-remnant": ("Voiles", "800 a.-l.", ("Âge", "environ 11 000 ans"), "Tout ce qui reste d'une étoile géante : des voiles de gaz larges de 100 années-lumière."),
 "boomerang": ("Centaure", "5 000 a.-l.", ("Température", "-272 °C"), "L'endroit naturel le plus froid connu : un degré au-dessus du froid absolu."),
 "hudf": ("Fourneau", ("Galaxies", "environ 10 000"), ("Durée", "environ 11 jours"), "Hubble a fixé un coin de ciel qui semblait vide. Il était rempli de galaxies."),
 "l1527": ("Taureau", "460 a.-l.", ("Âge", "environ 100 000 ans"), "Une étoile bébé se cache au centre. La matière qu'elle rejette éclaire ce sablier."),
 "sn1987a": ("Dorade", "168 000 a.-l.", ("Date", "février 1987"), "En 1987, on a vu cette étoile exploser à l'œil nu. Son anneau brille encore."),
 "earendel": ("Baleine", "28 milliards d'a.-l.", ("Lumière", "12,9 milliards d'années"), "Cachée ici, Earendel est l'étoile la plus lointaine jamais repérée."),
 "hoag": ("Serpent", "600 millions d'a.-l.", ("Diamètre", "120 000 a.-l."), "Un anneau d'étoiles bleues presque parfait. Personne ne sait bien comment il est né."),
 "smiley": ("Grande Ourse", ("Forme", "Anneau d'Einstein"), ("Date", "février 2015"), "Deux galaxies font les yeux. La gravité courbe la lumière et dessine le sourire."),
 "egg": ("Cygne", "environ 3 000 a.-l.", ("Forme", "Faisceaux"), "Une étoile mourante cachée dans la poussière. Sa lumière en sort comme d'un phare."),
 "kepler": ("Ophiuchus", "environ 17 000 a.-l.", ("Date", "octobre 1604"), "La dernière explosion d'étoile de notre galaxie vue à l'œil nu. Kepler l'a étudiée."),
 "hh211": ("Persée", "1 000 a.-l.", ("Vitesse", "environ 300 000 km/h"), "Une étoile en train de naître crache deux jets de gaz, un de chaque côté."),
 "gamma-sky": ("Tout le ciel", ("Durée", "1 an"), ("Vue depuis", "Télescope Fermi"), "Le ciel si nos yeux voyaient les rayons gamma. La ligne brillante est la Voie lactée."),
 "apep": ("Règle", "environ 8 000 a.-l.", ("Vitesse", "12 millions de km/h"), "Un serpent de poussière autour d'étoiles géantes. Son nom vient d'un dieu égyptien."),
 "tadpole": ("Dragon", "420 millions d'a.-l.", ("Queue", "280 000 a.-l."), "Une petite galaxie est passée tout près et lui a arraché cette longue queue d'étoiles."),
 "bullet": ("Carène", "3,8 milliards d'a.-l.", ("Galaxies", "2 amas"), "Deux amas se sont traversés. Leur choc a aidé à prouver que la matière noire existe."),
 "3c273": ("Vierge", "2,5 milliards d'a.-l.", ("Découverte", "1963"), "Le premier quasar reconnu : un trou noir si glouton qu'il éclipse sa galaxie."),
 "hanny": ("Petit Lion", "650 millions d'a.-l.", ("Découverte", "2007"), "Une enseignante, Hanny van Arkel, a repéré ce nuage vert en triant des photos en ligne."),
 "galactic-centre": ("Sagittaire", "27 000 a.-l.", ("Étoiles", "plus de 500 000"), "Le cœur de la Voie lactée. L'infrarouge permet de voir à travers la poussière."),
 "sn1006": ("Loup", "7 000 a.-l.", ("Date", "mai 1006"), "Un ruban de gaz laissé par une étoile si brillante qu'on la voyait en plein jour."),
 "sn0509": ("Dorade", "160 000 a.-l.", ("Diamètre", "23 a.-l."), "Cette bulle fragile est une explosion : elle grandit de 18 millions de km par heure."),
 "e0102": ("Toucan", "200 000 a.-l.", ("Âge", "environ 1 700 ans"), "Au temps des Romains, une étoile a explosé ici. Ses débris forment ce petit nuage bleu."),
 "n49": ("Dorade", "160 000 a.-l.", ("Forme", "Filaments"), "Comme un feu d'artifice figé : chaque filament est un débris d'étoile."),
 "jellyfish-nebula": ("Gémeaux", "5 000 a.-l.", ("Diamètre", "environ 70 a.-l."), "Le souffle d'une étoile explosée pousse les nuages voisins et les fait briller."),
 "magnetar": ("Aigle", "20 000 a.-l.", ("Anneau", "7 a.-l."), "Au milieu de l'anneau, une étoile morte au champ magnétique monstrueux."),
 "wr140": ("Cygne", "5 000 a.-l.", ("Anneaux", "au moins 17"), "Tous les huit ans, deux étoiles se rapprochent et lâchent un anneau de poussière."),
 "ag-carinae": ("Carène", "20 000 a.-l.", ("Diamètre", "5 a.-l."), "Elle brille comme un million de Soleils et lutte sans cesse pour ne pas se détruire."),
 "red-rectangle": ("Licorne", "2 300 a.-l.", ("Forme", "X"), "Dans l'espace, presque tout est rond. Pas elle : ses gaz dessinent un grand X."),
 "calabash": ("Poupe", "5 000 a.-l.", ("Vitesse", "près d'un million de km/h"), "On l'appelle aussi l'œuf pourri : elle contient du soufre, qui sent très mauvais."),
 "ll-pegasi": ("Pégase", "3 000 a.-l.", ("Un tour", "environ 800 ans"), "Regarde à gauche : une étoile mourante laisse une spirale presque parfaite."),
 "hh46": ("Voiles", "1 470 a.-l.", ("Âge", "quelques milliers d'années"), "Deux jeunes étoiles cachées au centre rejettent de la matière des deux côtés."),
 "hh24": ("Orion", "1 350 a.-l.", ("Âge", "quelques milliers d'années"), "Cachée dans la poussière, une étoile vient de naître. Ses jets transpercent le nuage."),
 "orion-bullets": ("Orion", "1 500 a.-l.", ("Vitesse", "400 km/s"), "Des boules de gaz lancées à toute allure laissent ces longues traînées derrière elles."),
 "arp148": ("Grande Ourse", "500 millions d'a.-l.", ("Galaxies", "2"), "Le choc a changé l'une en anneau et l'autre en longue traînée."),
 "arp142": ("Hydre", "326 millions d'a.-l.", ("Galaxies", "2"), "On dirait un pingouin qui garde son œuf. Ce sont deux galaxies qui se tournent autour."),
 "am0644": ("Poisson volant", "300 millions d'a.-l.", ("Diamètre", "150 000 a.-l."), "Un bracelet de jeunes étoiles bleues, né quand une autre galaxie l'a traversée."),
 "jellyfish-galaxy": ("Triangle austral", "220 millions d'a.-l.", ("Vitesse", "7 millions de km/h"), "Elle file si vite que son gaz est arraché en longs filaments bleus."),
 "abell370": ("Baleine", "5 milliards d'a.-l.", ("Galaxies", "plusieurs centaines"), "Sa masse courbe la lumière : les arcs sont des galaxies cachées loin derrière."),
 "macs0717": ("Cocher", "5,4 milliards d'a.-l.", ("Galaxies", "4 amas"), "Quatre amas de galaxies se rentrent dedans. En violet, leur gaz brûlant."),
 "horseshoe": ("Lion", ("Masse", "10 fois la Voie lactée"), ("Découverte", "2007"), "La galaxie du centre plie la lumière d'une autre, bleue, placée juste derrière elle."),
}
extcat = load("catalog_extreme.json")
extcredits = {c["key"]: c for c in load("credits_extreme.json", [])}
assert sorted(EXTREME) == sorted(o["key"][8:] for o in extcat), "EXTREME et catalog_extreme.json n'ont pas les mêmes cartes"
for o in sorted(extcat, key=lambda o: fold(o["name"])):   # rangées par nom français
    key = o["key"]
    assert key not in keys, "clé en double : " + key
    keys.add(key)
    where, second, third, flavor = EXTREME[key[8:]]
    cr = photo_credit(extcredits, key)
    cards.append({
        "key": key, "set": EXTREME_SET, "name": o["name"], "family": o["family"], "rarity": o["rarity"], "visual": "Nebula",
        "c1": "FF9A5C", "c2": "3A1450", "size": 0.7, "flavor": flavor,
        "stats": [{"label": l, "value": v} for l, v in [("Où" if where == "Tout le ciel" else "Constellation", where), second if isinstance(second, tuple) else ("Distance", second), third]],
        "photo": os.path.splitext(cr["photo"])[0] if cr else "",
        "credit": clean(cr["artist"]) if cr else "",   # jamais coupé : la licence CC BY demande le crédit complet
        "license": cr["license"] if cr else "",
        "source": cr["source"] if cr else "",
    })

# Astronautes retirés du jeu (demande de l'utilisateur, 25/12/2026 ; droit à l'image). Pour les remettre : Tools/Astronautes/LISEZMOI.md
WITH_ASTRONAUTS = False
if not WITH_ASTRONAUTS: cards = [c for c in cards if c["set"] != ASTRO_SET]

# Ordre des albums (et des cartes dans le grand album) : du plus proche au plus lointain, puis l'exploration.
# Un nouvel album va à la fin : les zones de combat suivent cet ordre et leur difficulté est réglée une par une.
SET_ORDER = [SET, CONST_SET, STAR_SET, MESSIER_SET, CALDWELL_SET, NGC_SET, EXPLO_SET, ASTRO_SET, SKY_SET, EARTH_SET, EXTREME_SET]
cards.sort(key=lambda c: SET_ORDER.index(c["set"]))   # tri stable : l'ordre dans chaque set ne change pas

# Auteur ou licence absents de l'API de Commons : lus à la main sur la page de la photo (24/12/2026)
MASS2 = "2MASS / UMass / IPAC-Caltech / NASA / NSF"
CREDIT_FIX = {
    "moon:epimetheus": ("NASA / JPL (Cassini)", None), "moon:tethys": (None, "Attribution"),
    "messier:m11": ("NASA", None), "messier:m20": ("Jeff Hester (Arizona State University), Palomar", None),
    "messier:m32": (MASS2, None), "messier:m52": (MASS2, None), "messier:m55": ("NASA", None),
    "messier:m37": ("Ole Nielsen", None), "messier:m38": ("Ole Nielsen", None),
    "caldwell:c12": ("Isaac Newton Group of Telescopes, La Palma / Simon Driver (St. Andrews)", None),
    "messier:m43": ("Rochus Hess, members.aon.at/astrofotografie", None),
    "ngc:2022": ("NASA / ESA Hubble", None), "explo:sputnik-1": ("HPH (Wikimedia Commons)", None),
    "explo:ulysses": ("NASA / JPL", None), "explo:dawn": ("NASA / JPL", None), "explo:perseverance": (None, "Public domain"),
    # auteurs coupés à 200 lettres ou mal lus
    "messier:m41": ("Two Micron All Sky Survey (2MASS), a joint project of the University of Massachusetts and the Infrared Processing and Analysis Center/California Institute of Technology, funded by the National Aeronautics and Space Administration and the National Science Foundation.", None),
    "messier:m47": ("Two Micron All Sky Survey (2MASS), a joint project of the University of Massachusetts and the Infrared Processing and Analysis Center/California Institute of Technology, funded by the National Aeronautics and Space Administration and the National Science Foundation.", None),
    "messier:m101": ("Credit: Image: European Space Agency & NASA Acknowledgements: Project Investigators for the original Hubble data: K.D. Kuntz (GSFC), F. Bresolin (University of Hawaii), J. Trauger (JPL), J. Mould (NOAO), and Y.-H. Chu (University of Illinois, Urbana) Image processing: Davide De Martin (ESA/Hubble) CFHT image: Canada-France-Hawaii Telescope/J.-C. Cuillandre/Coelum NOAO image: George Jacoby, Bruce Bohannan, Mark Hanna/NOAO/AURA/NSF", None),
    "caldwell:c15": ("Bruce Balick (University of Washington), Jason Alexander (University of Washington), Arsen Hajian (U.S. Naval Observatory), Yervant Terzian (Cornell University), Mario Perinotto (University of Florence, Italy), Patrizio Patriarchi (Arcetri Observatory, Italy) and NASA", None),
    "caldwell:c74": ("Image: National Aeronautics and Space Administration (a U.S. federal government agency; https://www.nasa.gov/) European space agency (https://www.esa.int/), Canadian Space Agency (https://www.asc-csa.gc.ca/eng/) Space Telescope Science Institute (https://www.stsci.edu/, science operations center for the Hubble Space Telescope)", None),
    "ngc:1514": ("International Gemini Observatory/NOIRLab/NSF/AURA Image Processing: J. Miller & M. Rodriguez (International Gemini Observatory/NSF NOIRLab), T.A. Rector (University of Alaska Anchorage/NSF NOIRLab), D. de Martin & M. Zamani (NSF NOIRLab)", None),
    "ngc:3324": ("Image: National Aeronautics and Space Administration (a U.S. federal government agency; https://www.nasa.gov/) European space agency (https://www.esa.int/), Canadian Space Agency (https://www.asc-csa.gc.ca/eng/) Space Telescope Science Institute (https://www.stsci.edu/, science operations center for the Hubble Space Telescope)", None),
    "ngc:4676": ("NASA, H. Ford (JHU), G. Illingworth (UCSC/LO), M.Clampin (STScI), G. Hartig (STScI), the ACS Science Team, and ESA. . The ACS Science Team: H. Ford, G. Illingworth, M. Clampin, G. Hartig, T. Allen, K. Anderson, F. Bartko, N. Benitez, J. Blakeslee, R. Bouwens, T. Broadhurst, R. Brown, C. Burrows, D. Campbell, E. Cheng, N. Cross, P. Feldman, M. Franx, D. Golimowski, C. Gronwall, R. Kimble, J. Krist, M. Lesser, D. Magee, A. Martel, W. J. McCann, G. Meurer, G. Miley, M. Postman, P. Rosati, M. Sirianni, W. Sparks, P. Sullivan, H. Tran, Z. Tsvetanov, R. White, and R. Woodruff.", None),
    "caldwell:c52": ("Fabian RRRR, NASA / ESA Hubble Legacy Archive", None),
    "caldwell:c84": ("Fabian RRRR, NASA / ESA Hubble Legacy Archive", None),
    "ngc:7714": ("Fabian RRRR, NASA / ESA Hubble Legacy Archive", None),
    "messier:m61": ("Médéric Boquien, NASA / JPL-Caltech (Spitzer)", None),
    "messier:m74": ("Médéric Boquien, NASA / JPL-Caltech (Spitzer)", None),
}
for c in cards:
    credit, lic = CREDIT_FIX.get(c["key"], (None, None))
    c["credit"] = credit or c["credit"]; c["license"] = lic or c["license"]
    assert not c["photo"] or (c["credit"] and c["license"] and c["source"]), "photo sans auteur, licence ou source : " + c["key"]

# Largeur / hauteur de chaque photo : le jeu met la carte en page avant que la photo soit chargée
from PIL import Image
photo_files = {os.path.splitext(f)[0]: f for f in os.listdir(photos_dir) if not f.endswith(".meta")}
for c in cards:
    if c["photo"]:
        w, h = Image.open(os.path.join(photos_dir, photo_files[c["photo"]])).size
        c["ratio"] = round(w / h, 4)

os.makedirs(os.path.dirname(OUT), exist_ok=True)
json.dump({"set": SET, "cards": cards}, open(OUT, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
from collections import Counter
print(len(cards), "cartes ->", os.path.normpath(OUT))
for s in SET_ORDER:
    print(s, Counter(c["rarity"] for c in cards if c["set"] == s), "sans photo :", [c["key"] for c in cards if c["set"] == s and not c["photo"]])
