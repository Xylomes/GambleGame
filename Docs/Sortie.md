# Sortie publique

Audit du 24/12/2026 (remplace la décision du 10/12/2026 « le jeu ne sera pas publié »). Ce n'est pas un avis juridique.

## Droits : bilan
| Élément | État |
|---|---|
| Sons (33) et musique | ✅ fabriqués par nos scripts (`Tools/Sons/make.py`, `Tools/Music/make_music.py`) |
| Police Chakra Petch | ✅ SIL OFL 1.1 (`Assets/Art/UI/ChakraPetch-OFL.txt`), citée dans les crédits |
| Bahnschrift (logo, sachets) | ✅ dans des images seulement : Microsoft permet les logos ; ne jamais mettre le fichier de police dans le jeu |
| Icônes, drapeaux, tour, booster, effets | ✅ dessinés par nos scripts ou dans Blender |
| Photos des sachets, de l'icône, des fonds | ✅ domaine public ou CC BY, sauf le fond Constellations de l'accueil et le fond Caldwell de la fiche d'une carte (C33) (CC BY-SA) ; le sachet Astronautes (McCandless) n'est plus dans le jeu |
| 768 photos de cartes | ✅ aucune licence « non commercial » ou « sans modification » ; 24 remplacées le 24/12/2026 |

Licences relues une par une sur Wikimedia Commons (API) le 24/12/2026.

### Photos remplacées (24, le 24/12/2026)
- **Pourquoi** : 15 venaient du relevé DSS ([usage commercial interdit sans autorisation](https://gsss.stsci.edu/zzzoldwebsite/dss/data_use.html), même si Wikimedia les dit libres), 3 du logiciel Stellarium, 1 était en GFDL 1.2 (McNaught), 1 d'origine douteuse (`ngc:292`), et 4 montraient le visage d'astronautes (`apollo-8`, `apollo-11`, `apollo-13`, `shenzhou-5`).
- **16 viennent de Wikimedia Commons** : domaine public, CC0, CC BY ou CC BY-SA. Vérifier la description, pas seulement la licence : certaines photos « CC0 » reprennent le DSS.
- **8 viennent du relevé 2MASS** (service hips2fits du CDS, `CDS/P/2MASS/color`) : `achernar`, `alioth`, `castor`, `mintaka`, `spica`, `uy-scuti`, `c37`, `c98`. Images du CDS sous licence ODbL 1.0 (usage commercial permis, source à citer) ; la galerie 2MASS se dit dans le domaine public, mais ses pages ne parlent pas d'usage commercial.
- Les images DSS publiées par l'ESO, l'ESA ou NOIRLab eux-mêmes en CC BY (Bételgeuse, Acrux…) sont gardées.

### Sources peu sûres, dans la version normale seulement
`astronaut:gagarin` (photo TASS), `astronaut:titov` (auteur inconnu), `astronaut:savitskaya` (origine soviétique, mise en ligne par un tiers).

### Album « La Terre vue de l'espace » (50 photos, 25/12/2026)
- Toutes viennent de la photothèque officielle de la NASA (images.nasa.gov) : domaine public. Légende, crédit et informations du fichier original lus un par un.
- **Refusé** : satellites privés (Maxar, Planet…), autres agences, dessins d'artistes, visages, logos. Par prudence, aussi les photos d'astronautes d'autres agences prises à bord de la Station (Alexander Gerst, Chris Hadfield).
- **Ce qu'on ne sait pas** : pour plusieurs photos de la Station, la légende dit seulement « un membre de l'équipage », sans nom. La NASA les publie comme les siennes, sans réserve.
- La NASA demande de ne pas laisser croire qu'elle soutient le jeu : ne pas mettre son nom ni son logo en avant dans la boutique.
- Photo source de chaque carte : `Tools/CardData/credits_earth.json`.

### Album « Univers extrême » (50 photos, 25/12/2026)
- Licences : 44 en CC BY 4.0, 6 en Public domain. Pages officielles relues le 25/12/2026 : ESA/Hubble, ESA/Webb, ESO et NOIRLab publient en CC BY 4.0, usage commercial permis **si le crédit est complet et lisible** (ne jamais le raccourcir) ; NASA : domaine public.
- **Refusé** : dessins d'artistes et simulations, visages, logos, relevé DSS (la photo en couleur de SN 1006 de l'ESO en contient). Pages propres au NRAO pas vérifiées : Hercule A est prise sur le site ESA/Hubble, qui la publie en CC BY.
- Photos recadrées (permis par la CC BY) ; le logo Fermi du « Ciel en rayons gamma » est caché par du noir. « Première lumière » : carte WMAP, domaine public.
- Nom « Sabre laser » évité (marque de Star Wars) : la carte s'appelle « Jets de HH 24 ».
- Booster : Cassiopée A, photo de Webb en CC BY 4.0, créditée avec sa carte.
- Photo source de chaque carte : `Tools/CardData/credits_extreme.json`.

### Astronautes : retirés du jeu
Décision de l'utilisateur : retirés de la version publique le 24/12/2026, puis **de toutes les versions le 25/12/2026** (1.25). Gardés dans `Tools/Astronautes/`, hors des APK. ⚠ Les APK normales jusqu'à la 1.24 les contiennent encore : ne pas les publier. Raison :
Une photo libre ne donne pas le droit à l'image de la personne.
- **28 vivants** : tereshkova, aldrin, duke, schmitt, savitskaya, chretien, bluford, merbold, musgrave, sharma, krikalev, jemison, eileen-collins, hadfield, haignere, wakata, scott-kelly, tito, whitson, yang-liwei, wang-yaping, cristoforetti, gerst, peake, pesquet, koch, hurley, isaacman. En France il faut leur accord, même célèbres.
- **18 décédés** : moins risqué en France, mais la NASA rappelle que les héritiers peuvent garder des droits.
- **NASA** (https://www.nasa.gov/nasa-brand-center/images-and-media/) : nom et image des employés actuels interdits sur un produit commercial ; ne pas laisser croire à un soutien de la NASA ; logo interdit sans accord (il apparaît sur des combinaisons et des engins : ne pas le mettre dans l'icône ni les images de la boutique).
- Il reste des noms dans des phrases (Gagarine sur Vostok 1, Yang Liwei sur Shenzhou 5) : des faits historiques, sans photo. Les fiches des 46 astronautes ne sont plus dans `cards.json`.

### CC BY-SA (215 cartes, dont les 88 constellations)
Autorisé dans un jeu vendu si les crédits sont complets. Les photos recadrées restent sous leur licence. Le reste du jeu n'est normalement pas concerné, mais Creative Commons n'a pas de règle claire pour les jeux.

## Fait le 24/12/2026
- Écran Crédits : auteur, licence et fichier d'origine pour les 768 photos (`CREDIT_FIX` dans `build_cards.py` complète ce que Commons ne donne pas ; le script s'arrête si une photo n'a pas de crédit), police, musique, liens des licences, 6 langues.
- **Version publique** : menu Unity « Supernova TCG > Fabriquer l'APK publique » (`Assets/Editor/PublicBuild.cs`, voir Architecture). Sans triche (768 cartes, 10 albums depuis « Univers extrême »).
- **Identifiant public** : `com.xylomes.supernovatcg` (accord de l'utilisateur), mis par `PublicBuild` pendant la fabrication seulement ; les autres versions gardent `com.DefaultCompany.SupernovaTCG`. Les deux s'installent côte à côte : passer sa partie avec « Sauvegarder ma partie ».
- **Internet** : la permission INTERNET est de nouveau dans les APK depuis les statistiques (`Docs/Statistiques.md`). Rien n'est envoyé sans l'accord du joueur ; crédits, page de confidentialité et fiche corrigés.
- **Page de confidentialité** (français et anglais) : `Docs/Boutique/confidentialite.html`, pas encore en ligne. Phrase aussi dans les crédits du jeu, 6 langues.
- **Fiche Google Play** : `Docs/Boutique/fiche.md` (textes français et anglais, réponses aux formulaires) et `Docs/Boutique/images/` (icône, bannière, 7 captures).

## Reste à faire
1. Essayer l'APK publique sur téléphone (`APK/Publique/`).
2. **Mettre en ligne la page de confidentialité** : pas maintenant (décision de l'utilisateur, 24/12/2026), mais obligatoire avant la sortie ; adresse de contact mise (xylomes1@gmail.com, donnée par l'utilisateur) ; vérifier le nom de l'éditeur (le même que sur Google Play), publier, puis donner l'adresse à Google.
3. **Clé de signature** : l'utilisateur la crée avec le guide `Docs/Boutique/cle-de-signature.md` et garde le mot de passe (jamais dans git).
4. **Fichier Google Play (AAB)** : menu « Supernova TCG > Fabriquer le fichier Google Play (AAB) », prêt ; à lancer par l'utilisateur une fois sa clé créée. Numéro d'envoi tiré de la version (1.21 → 1021).
5. ~~Nouvelle APK publique avec l'identifiant définitif et les statistiques~~ : faite, 1.21 (24/12/2026).
6. **Compte Google Play** : 25 $, 18 ans minimum, pièce d'identité ; nom légal et adresse affichés. Compte personnel : 12 testeurs pendant 14 jours d'affilée avant la sortie.
7. Formulaires : sécurité des données, classification du contenu, public visé, publicités. Les chances des boosters ne sont exigées que s'ils s'achètent. Réponses proposées dans `Docs/Boutique/fiche.md`.
8. Relire les traductions et les textes écrits de mémoire, vérifier le nom « Supernova TCG » dans les bases de marques (INPI, EUIPO) : une recherche web rapide n'a rien trouvé d'identique.

Sources Google : [niveau d'API](https://support.google.com/googleplay/android-developer/answer/11926878), [test fermé](https://support.google.com/googleplay/android-developer/answer/14151465), [confidentialité](https://support.google.com/googleplay/android-developer/answer/9859455), [identifiant](https://support.google.com/googleplay/android-developer/answer/9859152).
