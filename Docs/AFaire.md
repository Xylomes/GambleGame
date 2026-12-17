# À faire / points ouverts

- **Écran Réglages (idée 6)** : fait le 15/12/2026 ; musique de fond ajoutée le 16/12/2026. La console de debug et les boutons +5 / +2 SPÉ ne sont visibles qu'en cheat mode (17/12/2026).
- **Hyper Supernova : dans le jeu (15/12/2026)**. Son unique fait le 16/12/2026. Reste : à tester à la main : rotation au doigt pendant la transformation, dos fissuré en retournant une Hyper dans la collection ; vérifier sur téléphone que l'anneau n'est pas coupé.
- **Combat (15/12/2026)** : jouable (écrans faits). Sons et écran des titres faits le 16/12/2026. Reste : équilibrage en jouant, limite de combats par jour (à décider), 50 cartes pour débloquer (à ajuster si besoin, `SkyMap.CardsToUnlock`).
- **Pour reprendre (17/12/2026)** : 614 cartes en 7 albums (album NGC ajouté le 17/12/2026), tout est testé et dans le jeu. Prochaine collection possible :
  - **Étoiles célèbres** (~50 : Sirius, Bételgeuse, Véga, Polaris…) : difficile, une étoile n'est qu'un point sur une photo (photos du ciel autour ?).
  - Méthode qui marche : liste (Wikidata) → `check_licenses.py` → `download_photos.py <nom> grandes` puis `download_photos.py <nom>` → planche-contact dans Unity (`execute_code`, image dans `Temp/Screenshots`) → `build_cards.py` → test en mode Play (sauvegarde copiée avant, remise après). Surveillance du téléchargement : **une seule alerte à la fin ou si bloqué** (demande de l'utilisateur, pour économiser des tokens ; pas de message toutes les 2 min).
- **Photos à améliorer** (14 remplacées le 16/12/2026) : restent Borrelly (floue) et Herschel (pas le télescope) : rien de mieux sur Commons.
- **À relire par l'utilisateur** (écrit par Claude de mémoire, pas revérifié une par une) : phrases et stats de `flavor_messier.json`, `flavor_exploration.json`, `flavor_caldwell.json`, `flavor_constellations.json`, `flavor_ngc.json` (relu une fois par Claude le 17/12/2026), tables `SOLAR2`, `ASTRO`, `C_NAMES`, `C_DIST`, `C_STAR` de `build_cards.py`.
- Collection : vérifier sur un vrai téléphone (clavier qui s'ouvre pour la recherche, grille en portrait). Idées possibles : tri « obtenues récemment » (il faudrait enregistrer la date d'obtention dans la sauvegarde).
- Avant une sortie : enlever la case CHEAT MODE (ou la cacher) ; les boutons +5 / +2 SPÉ n'apparaissent qu'avec elle.
- Astronautes avec vrais noms/photos : vérifier le droit à l'image avant une sortie publique (pas un problème tant que le jeu n'est pas publié).
