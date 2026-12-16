# Récupère les astronautes (2e lot du set « EXPLORATION ») depuis Wikidata → Tools/CardData/catalog_astronauts.json
# Utilisation (depuis la racine du projet) :  python -I Tools/CardData/fetch_astronauts.py
# puis : check_licenses.py (licences des photos), download_photos.py astronauts, build_cards.py
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # python -I n'ajoute pas le dossier du script
from fetch_exploration import fetch

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "catalog_astronauts.json")

# (clé stable — ne jamais la changer, titre Wikipédia anglais, famille affichée sur la carte)
ITEMS = [
 # Les pionniers
 ("astronaut:gagarin", "Yuri Gagarin", "Cosmonaute"),
 ("astronaut:titov", "Gherman Titov", "Cosmonaute"),
 ("astronaut:shepard", "Alan Shepard", "Astronaute"),
 ("astronaut:glenn", "John Glenn", "Astronaute"),
 ("astronaut:tereshkova", "Valentina Tereshkova", "Cosmonaute"),
 ("astronaut:leonov", "Alexei Leonov", "Cosmonaute"),
 ("astronaut:ed-white", "Ed White (astronaut)", "Astronaute"),
 # Apollo
 ("astronaut:armstrong", "Neil Armstrong", "Astronaute"),
 ("astronaut:aldrin", "Buzz Aldrin", "Astronaute"),
 ("astronaut:collins", "Michael Collins (astronaut)", "Astronaute"),
 ("astronaut:lovell", "Jim Lovell", "Astronaute"),
 ("astronaut:borman", "Frank Borman", "Astronaute"),
 ("astronaut:anders", "William Anders", "Astronaute"),
 ("astronaut:conrad", "Pete Conrad", "Astronaute"),
 ("astronaut:bean", "Alan Bean", "Astronaute"),
 ("astronaut:young", "John Young (astronaut)", "Astronaute"),
 ("astronaut:duke", "Charles Duke", "Astronaute"),
 ("astronaut:cernan", "Gene Cernan", "Astronaute"),
 ("astronaut:schmitt", "Harrison Schmitt", "Astronaute"),
 # Navette, stations et ISS
 ("astronaut:savitskaya", "Svetlana Savitskaya", "Cosmonaute"),
 ("astronaut:chretien", "Jean-Loup Chrétien", "Spationaute"),
 ("astronaut:sally-ride", "Sally Ride", "Astronaute"),
 ("astronaut:bluford", "Guion Bluford", "Astronaute"),
 ("astronaut:merbold", "Ulf Merbold", "Astronaute"),
 ("astronaut:musgrave", "Story Musgrave", "Astronaute"),
 ("astronaut:mccandless", "Bruce McCandless II", "Astronaute"),
 ("astronaut:sharma", "Rakesh Sharma", "Cosmonaute"),
 ("astronaut:polyakov", "Valeri Polyakov", "Cosmonaute"),
 ("astronaut:krikalev", "Sergei Krikalev", "Cosmonaute"),
 ("astronaut:jemison", "Mae Jemison", "Astronaute"),
 ("astronaut:eileen-collins", "Eileen Collins", "Astronaute"),
 ("astronaut:hadfield", "Chris Hadfield", "Astronaute"),
 ("astronaut:haignere", "Claudie Haigneré", "Spationaute"),
 ("astronaut:wakata", "Koichi Wakata", "Astronaute"),
 ("astronaut:scott-kelly", "Scott Kelly (astronaut)", "Astronaute"),
 ("astronaut:tito", "Dennis Tito", "Touriste spatial"),
 ("astronaut:whitson", "Peggy Whitson", "Astronaute"),
 ("astronaut:yang-liwei", "Yang Liwei", "Taïkonaute"),
 ("astronaut:wang-yaping", "Wang Yaping", "Taïkonaute"),
 ("astronaut:cristoforetti", "Samantha Cristoforetti", "Astronaute"),
 ("astronaut:gerst", "Alexander Gerst", "Astronaute"),
 ("astronaut:peake", "Tim Peake", "Astronaute"),
 ("astronaut:pesquet", "Thomas Pesquet", "Spationaute"),
 ("astronaut:koch", "Christina Koch", "Astronaute"),
 ("astronaut:hurley", "Doug Hurley", "Astronaute"),
 ("astronaut:isaacman", "Jared Isaacman", "Astronaute privé"),
]

# Photos choisies à la main quand celle de Wikidata ne va pas (trop petite, photo récente sans rapport avec l'espace)
PHOTO_FIX = {
 "astronaut:titov": "Gherman Titov 1961 (cropped).jpg",
 "astronaut:mccandless": "Bruce McCandless II during EVA in 1984.jpg",
 "astronaut:tereshkova": "RIAN archive 612748 Valentina Tereshkova.jpg",
 "astronaut:savitskaya": "Savitskaya welding.jpg",   # 1re sortie dans l'espace d'une femme (1984)
 "astronaut:haignere": "Claudie Haigneré 2009.jpg",
 "astronaut:yang-liwei": "Shenzhou 5 walkout Yang Liwei.png",
}

if __name__ == "__main__":
    fetch(ITEMS, PHOTO_FIX, OUT)
