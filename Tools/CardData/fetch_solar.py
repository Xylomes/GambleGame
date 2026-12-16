# Récupère les nouvelles cartes du set « SYSTÈME SOLAIRE » (autres lunes, astéroïdes, comètes) depuis Wikidata
# et les écrit dans Tools/CardData/catalog_solar.json. Les 30 premières cartes du set restent écrites à la main dans build_cards.py.
# Utilisation (depuis la racine du projet) :  python -I Tools/CardData/fetch_solar.py
# puis : check_licenses.py (licences des photos), download_photos.py solar, build_cards.py
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # python -I n'ajoute pas le dossier du script
from fetch_exploration import fetch

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "catalog_solar.json")

# (clé stable — ne jamais la changer, titre Wikipédia anglais, famille affichée sur la carte)
ITEMS = [
 # Lunes
 ("moon:amalthea", "Amalthea (moon)", "Lune de Jupiter"),
 ("moon:hyperion", "Hyperion (moon)", "Lune de Saturne"),
 ("moon:tethys", "Tethys (moon)", "Lune de Saturne"),
 ("moon:dione", "Dione (moon)", "Lune de Saturne"),
 ("moon:phoebe", "Phoebe (moon)", "Lune de Saturne"),
 ("moon:janus", "Janus (moon)", "Lune de Saturne"),
 ("moon:epimetheus", "Epimetheus (moon)", "Lune de Saturne"),
 ("moon:pan", "Pan (moon)", "Lune de Saturne"),
 ("moon:atlas", "Atlas (moon)", "Lune de Saturne"),
 ("moon:prometheus", "Prometheus (moon)", "Lune de Saturne"),
 ("moon:pandora", "Pandora (moon)", "Lune de Saturne"),
 ("moon:daphnis", "Daphnis (moon)", "Lune de Saturne"),
 ("moon:helene", "Helene (moon)", "Lune de Saturne"),
 ("moon:ariel", "Ariel (moon)", "Lune d'Uranus"),
 ("moon:umbriel", "Umbriel", "Lune d'Uranus"),
 ("moon:oberon", "Oberon (moon)", "Lune d'Uranus"),
 ("moon:proteus", "Proteus (moon)", "Lune de Neptune"),
 ("moon:nix", "Nix (moon)", "Lune de Pluton"),
 ("moon:dimorphos", "Dimorphos", "Lune d'astéroïde"),
 # Astéroïdes
 ("asteroid:vesta", "4 Vesta", "Astéroïde"),
 ("asteroid:pallas", "2 Pallas", "Astéroïde"),
 ("asteroid:hygiea", "10 Hygiea", "Astéroïde"),
 ("asteroid:gaspra", "951 Gaspra", "Astéroïde"),
 ("asteroid:ida", "243 Ida", "Astéroïde"),
 ("asteroid:mathilde", "253 Mathilde", "Astéroïde"),
 ("asteroid:eros", "433 Eros", "Astéroïde"),
 ("asteroid:itokawa", "25143 Itokawa", "Astéroïde"),
 ("asteroid:ryugu", "162173 Ryugu", "Astéroïde"),
 ("asteroid:bennu", "101955 Bennu", "Astéroïde"),
 ("asteroid:lutetia", "21 Lutetia", "Astéroïde"),
 ("asteroid:steins", "2867 Šteins", "Astéroïde"),
 ("asteroid:didymos", "65803 Didymos", "Astéroïde"),
 ("asteroid:dinkinesh", "152830 Dinkinesh", "Astéroïde"),
 ("asteroid:toutatis", "4179 Toutatis", "Astéroïde"),
 ("asteroid:arrokoth", "486958 Arrokoth", "Objet de Kuiper"),
 # Comètes
 ("comet:halley", "Halley's Comet", "Comète"),
 ("comet:hale-bopp", "Comet Hale–Bopp", "Comète"),
 ("comet:67p", "67P/Churyumov–Gerasimenko", "Comète"),
 ("comet:shoemaker-levy-9", "Comet Shoemaker–Levy 9", "Comète"),
 ("comet:tempel-1", "Tempel 1", "Comète"),
 ("comet:hartley-2", "103P/Hartley", "Comète"),
 ("comet:wild-2", "81P/Wild", "Comète"),
 ("comet:borrelly", "19P/Borrelly", "Comète"),
 ("comet:hyakutake", "Comet Hyakutake", "Comète"),
 ("comet:mcnaught", "Comet McNaught", "Comète"),
 ("comet:neowise", "Comet NEOWISE", "Comète"),
 ("comet:tsuchinshan-atlas", "Comet Tsuchinshan–ATLAS", "Comète"),
 ("comet:borisov", "2I/Borisov", "Comète interstellaire"),
]

# Photos choisies à la main quand celle de Wikidata ne va pas (trop petite, GIF, images radar)
PHOTO_FIX = {
 "asteroid:vesta": "Vesta Full-Frame.jpg",
 "asteroid:ryugu": "Asteroid Ryugu (ann19006a).jpg",
 "asteroid:hygiea": "SPHERE image of Hygiea (eso1918a).jpg",
 "asteroid:pallas": "Pallas - Potw2008a.jpg",
 "asteroid:steins": "2867 Steins.jpg",
 "comet:halley": "Halley's comet (halley gpo 386001-cc).tiff",   # en hauteur : remplit la pleine carte
 "asteroid:didymos": "Last image showing all of Didymos & Dimorphos by DART (cropped).png",
 "asteroid:eros": "Eros - PIA02923 (color).jpg",
 "asteroid:toutatis": "Asteroid 4179 Toutatis close-up.jpg",
 "moon:oberon": "Oberon - PIA00034.jpg",
 "moon:atlas": "Atlas color PIA21449.png",
}

if __name__ == "__main__":
    fetch(ITEMS, PHOTO_FIX, OUT)
