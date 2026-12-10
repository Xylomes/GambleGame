# Fabrique Assets/Resources/Cards/cards.json à partir de la liste ci-dessous + credits.json (photos).
# Utilisation (depuis la racine du projet) :  python -I Tools/CardData/build_cards.py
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

os.makedirs(os.path.dirname(OUT), exist_ok=True)
json.dump({"set": SET, "cards": cards}, open(OUT, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
from collections import Counter
print(len(cards), "cartes ->", os.path.normpath(OUT))
print(Counter(c["rarity"] for c in cards))
