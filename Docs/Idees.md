# Boîte à idées

Chaque idée : date, description, statut.
Statuts : 💡 à creuser · 📋 validée (à faire) · 🚧 en cours · ✅ faite · ❌ abandonnée

## Idées

### 1. Plus de cartes — 💡
*Ajoutée le 10/12/2026*
Rajouter encore plus de cartes au jeu.
- État actuel : 614 vraies cartes en 7 albums (17/12/2026, + NGC). Les cartes inventées ont été supprimées le 10/12/2026.
- → Le plan pour ajouter des milliers de cartes **réelles** est détaillé dans l'idée 2.

### 2. Cartes d'objets spatiaux réels, avec de vraies photos — 🚧
*Ajoutée le 10/12/2026 · précisée le 10/12/2026*
On garde le thème espace, mais les cartes représentent de **vrais objets de l'espace**, illustrés par de **vraies photos** (au lieu des illustrations générées par code) :
- **Vraies constellations** : Orion, Grande Ourse, Cassiopée, Scorpion…
- **Vraies étoiles** : Sirius, Bételgeuse, Véga, Polaris, Proxima du Centaure…
- **Vraies planètes** : Mercure, Vénus, Terre, Mars, Jupiter, Saturne, Uranus, Neptune (+ planètes naines : Pluton, Cérès…)
- **Vrais satellites naturels (lunes)** : la Lune, Europe, Io, Titan, Encelade, Phobos…
- **Satellites artificiels / engins spatiaux** : ISS, Hubble, James Webb, Voyager, Spoutnik…
- **Astronautes** : ex. Youri Gagarine, Neil Armstrong, Thomas Pesquet…
- Notes techniques :
  - Photos : la plupart des images NASA sont dans le domaine public ; ESA / ESO souvent en licence CC BY (citer la source). Importer comme textures et remplacer `Proc.Art(card)` / `Proc.RequestArt` par la photo de la carte.
  - Raretés : voir le plan ci-dessous (rareté selon la célébrité de l'objet).
  - Astronautes = vraies personnes : vérifier le droit d'utiliser leur nom/visage dans un jeu (la NASA interdit de suggérer une caution officielle). Choix fait : vrais noms et photos (voir plus bas).
- ✔ **Décidé (10/12/2026) : les cartes réelles REMPLACENT les cartes inventées.**
  - Les 1000 cartes générées (`CardGenerator.cs`) disparaîtront, ainsi que les 30 cartes faites à la main (confirmé plus bas).
  - Le nom du jeu « Ciel Profond » peut rester.
  - Le système de raretés, les boosters, la poussière, le craft et le game feel sont gardés tels quels.
  - ~~Sauvegardes existantes converties en poussière ou en boosters~~ → remplacé par la décision plus bas : **on repart à zéro**.
- ✔ **Décidé (10/12/2026, 2e série de questions) :**
  - Les **30 cartes faites à la main sont aussi remplacées** : tout devient réel.
  - **Astronautes : vrais noms et vraies photos.** ⚠ Vérifier le droit à l'image avant une sortie publique (voir point 8 du plan).
  - **Sauvegardes : on repart à zéro** (pas de conversion), car le jeu n'est pas encore sorti.
  - **Première étape = petit test d'environ 30 cartes (système solaire)** pour valider tout le système (JSON, photos, identifiants stables, crédits) avant de grossir.
  - Contenu du test : Soleil, 8 planètes, 5 planètes naines, ~16 lunes principales.
  - **Pour le test, on enlève TOUTES les cartes actuelles** (les 1000 générées + les 30 faites à la main) : le jeu ne contient plus que les ~30 vraies cartes.
  - **Affichage de la photo** : dans le cadre actuel pour les cartes peu rares ; **pleine carte avec effet holographique pour les plus rares** (Nébuleuse et Supernova).
  - Sur chaque carte : **2-3 stats réelles + une phrase/anecdote** écrite par nous. Pas de crédit sur la carte : les crédits vont dans un écran « Crédits photos » (photos NASA, domaine public).
  - **Photos** : Claude les cherche et les télécharge (NASA, domaine public) puis les importe dans Unity.

#### Plan de travail : ajouter ÉNORMÉMENT de cartes réelles (plusieurs milliers)

**Le principe :** on ne tape pas les cartes à la main. Un **script hors du jeu** télécharge les vraies données dans des catalogues scientifiques publics, fabrique un fichier de cartes, et le jeu lit ce fichier. On peut ainsi passer de 100 à 10 000 cartes sans toucher au code du jeu.

**1. D'où viennent les objets (et combien il y en a)** — chiffres approximatifs, à revérifier :

| Famille | Source des données | Nombre possible |
|---|---|---|
| Constellations | Liste officielle de l'UAI (Union astronomique internationale) | 88 |
| Planètes + planètes naines | NASA / UAI | 8 + ~5 |
| Lunes (satellites naturels) | NASA JPL (Saturne seule en a plus de 270) | plusieurs centaines |
| Étoiles nommées | Liste officielle des noms d'étoiles de l'UAI | ~500 |
| Autres étoiles | Catalogues HYG / Hipparcos / Yale Bright Star | des milliers |
| Nébuleuses, amas, galaxies | Catalogues Messier (110), Caldwell (109), NGC (~7 800) | des milliers |
| Exoplanètes | NASA Exoplanet Archive | plus de 6 000 |
| Astéroïdes et comètes nommés | Minor Planet Center / JPL | plus de 20 000 |
| Satellites artificiels, sondes, télescopes, stations | Wikidata, catalogue NASA NSSDCA | plusieurs centaines |
| Astronautes | Wikidata | ~700 personnes allées dans l'espace |

→ Potentiel : **plus de 30 000 cartes**. On n'a pas besoin de tout prendre d'un coup.

**2. Les photos**
- **Sources** : NASA Image Library (domaine public, avec une API), ESA/Hubble et ESA/Webb (CC BY 4.0), ESO (CC BY 4.0), Wikimedia Commons (licence à vérifier image par image, l'API la donne).
- **Le problème** : seule une petite partie des objets a une vraie belle photo (planètes, lunes principales, nébuleuses célèbres, sondes, astronautes). La plupart des étoiles, exoplanètes et astéroïdes n'en ont pas : ce sont des points lumineux, ou on ne les a jamais photographiés.
- **La solution** : **photo réelle quand elle existe, sinon illustration générée à partir des vraies données**. Par exemple, la couleur d'une étoile vient de sa vraie température (Bételgeuse rouge, Rigel bleue), et la taille dessinée vient de sa vraie taille. Le générateur d'illustrations actuel (`Proc.cs`) sert déjà à ça.
- Ça fait aussi une rareté naturelle : une carte avec une vraie photo est plus « spéciale ».
- **Crédits obligatoires** : écran « Crédits photos » dans le jeu. Pour le test, les photos sont NASA (domaine public), donc pas de crédit sur les cartes (décidé). Si on utilise plus tard des photos ESA/ESO/Wikimedia en CC BY, il faudra revoir ça : le crédit doit être bien visible, peut-être sur la carte.

**3. Ce qu'on met sur chaque carte (vraies infos)**
- Nom (en français quand il existe), famille, rareté, photo/illustration.
- 2-3 stats réelles selon la famille : distance, taille, température, nombre de lunes, date de découverte ou de lancement, découvreur, nationalité de l'astronaute, durée passée dans l'espace…
- Une phrase d'ambiance ou anecdote. **Attention** : ne pas recopier Wikipédia (sa licence oblige à partager le jeu sous la même licence). On écrit nos propres phrases à partir des données : modèles de phrases, ou rédaction assistée puis relue.
- Ces stats serviront plus tard au **système de combat** (idée 4) : par exemple la masse donne l'attaque et la taille les PV.

**4. Rareté = célébrité de l'objet**
- On mesure la célébrité automatiquement, par exemple avec le nombre de langues dans lesquelles l'objet a une page Wikipédia (donnée fournie par Wikidata).
- Les objets très célèbres sont les plus rares et les plus désirables : Terre, Lune, Saturne, Soleil, ISS, James Webb, Neil Armstrong, Gagarine, M87*, Voie lactée → **Supernova / Nébuleuse**.
- Les objets peu connus (astéroïde numéro 12 345, exoplanète obscure) sont la masse des cartes → **Poussière / Lunaire**.
- On garde les taux actuels (60 / 25 / 10 / 4 / 1 %).
- Quelques cartes « événements » ultra-rares possibles : Apollo 11, premier trou noir photographié, Spoutnik 1…

**5. Organisation en sets (extensions)**
Avec des milliers de cartes, un seul album serait décourageant. On découpe en sets, chacun avec son album, son % de complétion et une récompense quand il est complété :
- *Système solaire* (planètes, lunes, Soleil)
- *Constellations* (les 88)
- *Étoiles célèbres* : **fait le 20/12/2026** (50 cartes, album « ÉTOILES CÉLÈBRES ») : photo du ciel autour de l'étoile quand elle existe, raretés selon la célébrité, une zone de combat, nouveau rôle Brasier.
- *Ciel profond* (Messier, NGC : nébuleuses, galaxies, amas)
- *Exploration* (sondes, télescopes, stations, fusées, astronautes)
- *Exoplanètes*
- *Petits corps* (astéroïdes, comètes)

Des boosters « tous sets » et des boosters de set précis (ex. booster *Système solaire*).

**6. Ce qu'il faut changer dans le jeu (technique)**
- **Fichier de cartes externe** : `CardDatabase` lit un fichier JSON (généré par le script) au lieu des lignes `Add(...)` dans le code.
- **Identifiants stables** : chaque carte a un identifiant texte qui ne change jamais (ex. `planet:mars`, `star:HIP27989`, `astronaut:gagarin`). La sauvegarde stocke ces identifiants au lieu des numéros actuels, sinon ajouter des cartes décale tout. Pas de conversion des anciennes sauvegardes : on repart à zéro (nouvelle clé de sauvegarde).
- **Poids de l'appli** : 10 000 photos embarquées = plusieurs centaines de Mo, trop lourd pour un téléphone. Solution :
  - petites miniatures (ou rien) embarquées dans l'appli ;
  - photo en bonne qualité téléchargée depuis un serveur la première fois qu'on obtient ou qu'on ouvre la carte, puis gardée sur le téléphone (Unity Addressables en mode distant, ou téléchargement simple avec cache) ;
  - les illustrations générées ne pèsent rien.
- **Collection** : avec autant de cartes, il faut une **barre de recherche**, des onglets par set, des tris (numéro, rareté, nom, récentes), et des filtres par famille.
- **Booster** : tirage par set et par rareté ; le système de pitié reste le même.

**7. Étapes proposées**
1. **Étape 1 (~300 cartes, toutes avec photo)** : système solaire complet (planètes, planètes naines, lunes principales, Soleil), 88 constellations, ~50 étoiles célèbres, les 110 objets de Messier, ~40 sondes/télescopes/stations célèbres. Mise en place du fichier JSON, des identifiants stables, des sets et de l'écran de crédits.
2. **Étape 2 (~3 000 cartes)** : toutes les étoiles nommées par l'UAI, toutes les lunes connues, les plus beaux objets NGC/Caldwell, les exoplanètes célèbres, les missions spatiales, les astronautes (vrais noms et photos, décidé le 10/12/2026). Ajout de la recherche, des tris et du téléchargement des photos.
3. **Étape 3 (10 000 cartes et plus)** : exoplanètes, astéroïdes et comètes nommés, en illustrations générées à partir des vraies données. Nouveaux sets publiés comme des « extensions » au fil du temps.

**7 bis. Préparation du passage à 1000 cartes (10/12/2026)** — ce qui bloque aujourd'hui, vu dans le code :
- **Poids des photos** : 30 photos importées en 2048 px max → ~1–4 Mo chacune dans l'appli. ×1000 = plusieurs Go. → Réimporter en **1024 px max** (la carte fait ~880 px à l'écran en vue 3D), compression mobile (ASTC). Même ainsi ~300–500 Mo : il faudra **téléchargement à la demande** (idée 2, point 6) ou une partie en illustrations générées.
- **Mémoire** : `Proc.Photo` garde chaque photo chargée pour toujours (`photoCache`). En feuilletant 1000 cartes, tout reste en mémoire → crash sur téléphone. → Libérer les photos qui ne sont plus affichées (comme `artCache`, qui garde déjà un nombre limité d'illustrations).
- **Collection** : grille 3×3 → 112 pages pour 1000 cartes. → Ajouter onglets par set, filtre par famille, recherche par nom, tri.
- **Sets** : `cards.json` n'a qu'un seul set (`"set"` global, `CardDatabase.SetName`). → Le set doit devenir un champ de chaque carte (affiché en bas de la carte, numéro `n/total du set`).
- **Fabrication des cartes** : `build_cards.py` liste les cartes à la main (une ligne par carte). OK pour 30, pas pour 1000. → Script qui lit les catalogues (Wikidata, listes UAI, Messier…) et écrit les stats automatiquement ; les phrases d'ambiance à écrire par lots.
- **Photos** : `download.py` a un choix de photo écrit à la main par carte. → Recherche automatique (NASA Image Library, Wikimedia Commons avec licence lue par l'API), puis vérification rapide en planche-contact.
- **Raretés** : choisies à la main. → Calcul automatique selon la célébrité (nombre de langues Wikipédia), puis ajustement pour garder 60/25/10/4/1 % du nombre de cartes.
- ✔ **Décidé (10/12/2026) pour les 1000 cartes :**
  - **Familles** : Étoiles + constellations, Ciel profond (Messier, NGC/Caldwell), Exploration (sondes, télescopes, stations, fusées, astronautes). **Lunes et petits corps (astéroïdes, comètes) : plus tard** (à garder en mémoire).
  - **Photo réelle obligatoire** sur chaque carte (pas d'illustration générée). ⚠ Limite : la plupart des étoiles n'ont pas de vraie photo (ce sont des points) ; il faudra peut-être des photos du ciel autour de l'étoile, ou moins d'étoiles et plus de ciel profond/exploration pour atteindre 1000.
  - **Sets** : un set par thème (chacun son album et son %), **et en plus un grand album avec toutes les cartes et son pourcentage total**.
  - **Photos embarquées dans l'appli** (réduites à 1024 px, compression mobile). Téléchargement à la demande éventuellement plus tard.

**8. Points juridiques à vérifier avant une sortie publique**
- Respecter la licence de chaque photo, avec les crédits dans le jeu.
- Ne pas utiliser les logos NASA/ESA. Ne pas laisser croire que le jeu est officiel ou soutenu par une agence spatiale.
- **Astronautes** (✖ retirés de toutes les versions le 25/12/2026, demande de l'utilisateur ; gardés dans `Tools/Astronautes/`) : ce sont de vraies personnes. Utiliser leur nom et leur visage dans un jeu commercial peut demander leur accord (droit à l'image), surtout pour les personnes vivantes. À vérifier avant la sortie ; options de repli si besoin :
  - se limiter aux missions et aux engins ;
  - faire des cartes « hommage » sans photo de visage ;
  - créer des astronautes fictifs ;
  - demander conseil à un juriste avant la sortie.

### 3. Boosters : réserve de 10 max, un nouveau toutes les 10 min — ✅
*Ajoutée le 10/12/2026 · faite le 10/12/2026*
Pouvoir stocker jusqu'à 10 boosters, et en recevoir un nouveau toutes les 10 minutes.
- Fait : `MaxPacks = 10` et `PackInterval = 10 min` dans `Assets/Scripts/Data/Save.cs` (avant : 3 max, un toutes les 4 min).
- Le bouton de test « +5 » de l'accueil (`HomeScreen.cs`) est gardé **dans toutes les versions** pour l'instant → **à enlever plus tard**.

### 4. Système de combat contre des bots — ✅ (jouable depuis le 15/12/2026, équilibrage à faire en jouant)
*Ajoutée le 10/12/2026 · règles décidées le 15/12/2026*
Utiliser les cartes de sa collection pour se battre contre des bots (IA).
- ✔ **Décidé (15/12/2026) :**
  - **Combat automatique** : on prépare son équipe, puis le combat se joue tout seul en animation (on regarde).
  - **Équipe de 5 cartes** : le joueur choisit les cartes **et leur ordre** (la 1re, devant, prend les coups) ; **bonus de synergie** quand plusieurs cartes sont du même type ou du même album.
  - **Stats de combat = rareté + type** (pas les vraies données, qui ne se comparent pas d'un album à l'autre). Les cartes rares sont plus fortes, chaque type a son style.
  - **Pas de niveaux de cartes** : une carte a toujours la même force ; les doubles restent pour la poussière. **Seule exception : une carte prismatique est un peu plus forte** (ex. +10 %).
  - **Progression : une carte du ciel à niveaux**, de plus en plus durs, avec un **boss** au bout de chaque zone. Le 1er passage d'un niveau rapporte plus.
  - **Récompenses** : poussière d'étoile, boosters, **titres spéciaux** (boss) et **boosters spéciaux** : booster d'un album (5 cartes d'un album choisi) et booster garanti rare (au moins une Nébuleuse ou Supernova).
- ✔ **Proposition de Claude, validée par l'utilisateur le 15/12/2026** (les chiffres restent à équilibrer) :
  - Stats : **PV**, **Attaque**, **Vitesse** (qui frappe en premier). Base selon la rareté : Poussière ×1, Lunaire ×1,15, Stellaire ×1,3, Nébuleuse ×1,5, Supernova ×1,75 ; prismatique +10 %. Petite variation par carte (calculée à partir de sa clé, toujours la même) pour que deux cartes de même rareté et même type ne soient pas identiques.
  - Rôle de chaque type (`CardDatabase.Kinds`) :
    - Planètes et lunes = **Gardien** : beaucoup de PV, protège l'équipe.
    - Petits corps = **Éclair** : très rapides, peu de PV (les comètes frappent les premières).
    - Galaxies = **Colosse** : PV et attaque élevés, mais lentes.
    - Nébuleuses = **Pouponnière** : soignent l'allié de devant.
    - Amas d'étoiles = **Essaim** : plusieurs petits coups.
    - Constellations = **Guide** : augmentent l'attaque de toute l'équipe au début du combat.
    - Engins spatiaux = **Tireur** : visent la carte la plus faible, même au fond.
    - Astronautes = **Pilote** : bonus aux engins spatiaux de l'équipe.
  - Chaque **Supernova** a un pouvoir unique (ex. le Soleil explose quand il est K.O. et blesse toute l'équipe adverse).
  - Synergies : 2 / 3 / 4 cartes du même type ou du même album → bonus de plus en plus fort.
  - Carte du ciel : zones = albums (Système solaire, Constellations, Ciel profond…), ~10 niveaux par zone, boss = une Supernova de l'album. Les bots utilisent les cartes de l'album de leur zone.
- ✅ **Moteur écrit et équilibré une 1re fois (15/12/2026)** : `Assets/Scripts/Battle/` (voir « Comment ça marche »).
- ✅ **Bots, carte du ciel, récompenses et boosters spéciaux écrits (15/12/2026)**, sans écran.
- ✅ **Écrans faits (15/12/2026)** : carte du ciel, préparation de l'équipe, combat animé, récompenses, boosters spéciaux depuis l'accueil. Combat débloqué à 50 cartes différentes. **Remplacé le 25/12/2026 par le nouveau combat (idée 16), dès 10 cartes.**
- ✅ Titres : fenêtre TITRES sur la carte du ciel (16/12/2026).
- Limite de combats par jour : **non** (décidé le 18/12/2026). Reste : équilibrage fin en jouant.

### 5. Version alternative ultra-rare des cartes les plus rares — ✅ (Hyper Supernova, 15/12/2026)
- ✅ **Révélation spéciale des Supernova et des Hyper (25/12/2026)** : cercles gravés + trou noir, choisie par l'utilisateur parmi 5 propositions animées.
*Ajoutée le 10/12/2026*
Pour les cartes les plus rares, une **chance infime** de l'obtenir dans une **autre version** (ex. autre photo, autre style ou effet spécial).
- À définir : quelles raretés (Supernova seulement ? Nébuleuse aussi ?), la chance exacte, à quoi ressemble l'« autre version », si elle compte à part dans la collection.
- Existe déjà : la version **prismatique** (0,5 % de chance par carte depuis le 10/12/2026, avant 2 %, `RarityInfo.PrismaticChance`). La nouvelle version serait bien plus rare et réservée aux cartes les plus rares.
- 📋 **« Hyper Supernova »** (proposée par l'utilisateur, décidée le 15/12/2026) : une sorte de prismatique réservée aux Supernova, hyper rare et très forte contre les bots.
  - ✔ **Chance : 1 Supernova sur 50** est Hyper. ⚠ Corrigé le 15/12/2026 : ça fait environ **1 Hyper tous les 770 boosters** (et non 200 comme annoncé quand l'utilisateur a choisi : une Supernova sort environ 1 fois tous les 15 boosters, pas tous les 4). ✔ Reconfirmé par l'utilisateur : on garde 1 sur 50 (hyper rare voulu).
  - ✔ **Pas de cumul** : une Supernova est soit normale, soit prismatique, soit Hyper (l'Hyper remplace le prismatique).
  - ✔ **Combat : PV et attaque +30 %** (au lieu de +10 % pour le prismatique) **et pouvoir unique renforcé** (ex. le Soleil explose deux fois plus fort, la comète de Halley revient à 100 % de ses PV) ; à écrire dans `BattleStats` / `Battle.Sim`, puis à vérifier avec l'outil d'équilibrage.
  - ✔ **Look** (tout à la fois) : feu **bleu-blanc très chaud** (bordure solaire et couronne bleu-blanc au lieu d'orange) ; **plus d'effets** (couronne plus grande, plus de braises, éclairs ou anneau qui tourne autour de la carte) ; **révélation spéciale** dans le booster (fort tremblement, flash, son unique, texte « HYPER SUPERNOVA ! ») ; **photo animée** (scintillement ou ondulation de chaleur sur la photo).
  - ✔ **Collection : un album secret « HYPER »** (changé par l'utilisateur le 15/12/2026, remplace « comptée à part ») : un album à part avec les 15 Supernova en version Hyper, et son propre %. **Il est invisible tant qu'on n'a aucune Hyper** (le bouton d'album ne le propose pas, les albums normaux ne changent pas) ; **dès qu'on obtient la 1re Hyper dans un booster, l'album apparaît** (moment à mettre en scène : « Nouvel album découvert : HYPER »). Dedans, les Hyper pas encore obtenues sont des silhouettes. Le % des albums normaux et du grand album ne change pas. Sauvegarde : nouveau tableau, comme `prismCounts` (ex. `hyperCounts`).
  - ✔ **Pas de fabrication** : elle sort seulement des boosters, par chance.

### 6. Écran Réglages avec une console de debug — ✅ (15/12/2026 ; musique ajoutée le 16/12/2026)
*Ajoutée le 15/12/2026 (demande de l'utilisateur)*
✔ **Précisé par l'utilisateur (15/12/2026)** : un simple **bouton Réglages** sur l'accueil (remplace le bouton SON), qui ouvre un écran (dans la scène `Main`) avec, de haut en bas :
- **Volume de la musique** (curseur) — ⚠ il faut d'abord **ajouter une musique de fond** au jeu (il n'y en a pas : tous les sons actuels sont des effets fabriqués par code dans `Sfx`) ;
- **Volume des effets sonores (SFX)** (curseur) ;
- volumes enregistrés dans la sauvegarde ;
- **en dessous : la boîte de texte de commandes de debug** : on tape une commande (ex. `/give hyper`, exemple de l'utilisateur) puis Entrée, et le jeu l'exécute ; une ligne de réponse s'affiche en dessous (« OK : … » ou « Commande inconnue »).
- Commandes proposées par Claude (à valider) :
  - `/give hyper` : donne une Hyper Supernova (au hasard, ou `/give hyper sun` pour une précise) ;
  - `/give <clé ou nom>` : donne une carte (ex. `/give planet:mars`) ; `/give all` : toute la collection ;
  - `/pack hyper` : le prochain booster contient une Hyper Supernova (pour tester la révélation spéciale) ;
  - `/packs <n>` : ajoute n boosters (remplacerait le bouton « +5 » temporaire de l'accueil) ;
  - `/dust <n>` : ajoute de la poussière d'étoile ;
  - `/pack supernova` ou `/pack prism` : force la rareté ou la version du prochain booster ;
  - `/win <zone> <niveau>` : gagne un niveau de la carte du ciel ;
  - `/reset` : remet la sauvegarde à zéro (avec confirmation).
- ✔ **Décidé (17/12/2026)** : la console de debug n'est visible que si la case **CHEAT MODE** est cochée (sinon cachée, comme les boutons +5 / +2 SPÉ).

### 7. Changer le nom du jeu — ✅ « Supernova TCG » (choisi par l'utilisateur le 15/12/2026)
*Ajoutée le 15/12/2026 (demande de l'utilisateur : « Ciel Profond » ne lui plaît pas)*
L'utilisateur choisira plus tard. Idées proposées par Claude :
- **Courts et percutants** : *Astralis*, *Nébula*, *Orbites*, *Céleste*, *Supernova !*
- **Qui disent « cartes de l'espace »** : *Cosmocartes*, *Astrodeck*, *Starpack*, *Cosmodex*, *Atlas Stellaire*
- **Qui racontent la collection** : *Cosmos en poche*, *Poussière d'étoiles*, *Chasseurs d'étoiles*, *L'Univers en cartes*, *Collectionneurs de cosmos*
- **Clin d'œil aux boosters** : *Pluie d'étoiles*, *Boosters cosmiques*, *Big Bang Pack*
- À vérifier avant de choisir : que le nom n'est pas déjà pris par un autre jeu ou une appli (stores Google et Apple), et qu'il tient sur l'écran d'accueil du téléphone (~12 lettres).
- ⚠ Ce qui change si on renomme : le titre de l'accueil (scène `Main`), le nom du produit dans Unity (Project Settings), ce fichier. **Ne pas changer la clé de sauvegarde** `cielprofond_save_v2` (sinon les joueurs perdent leur partie) ni les noms de fichiers/dossiers.

### 8. Ouverture d'un booster : montrer combien de cartes il reste — ✅ (16/12/2026 : « CARTE n / 5 » + 5 points, voir le Journal)
*Ajoutée le 16/12/2026 (demande de l'utilisateur, après le test sur téléphone)*
Pendant l'ouverture d'un booster, afficher combien de cartes il reste à retourner, pour savoir où on en est.
- Idées de présentation (à choisir) :
  - un compteur « 2/5 » ou « Encore 3 cartes » en haut ou en bas de `OpeningScreen` ;
  - 5 petits points ou 5 petits dos de carte qui s'allument / disparaissent à chaque carte retournée ;
  - la pile du booster qui diminue visiblement (cartes empilées derrière celle qu'on regarde).
- Bonus possible : la dernière carte annoncée (« Dernière carte ! »), pour faire monter le suspense.
- À faire dans la scène (objet dans `OpeningScreen`, mis à jour par `OpeningScreen` à chaque carte), pas par code.

### 9. Cadeaux quand on complète un album — ✅ (23/12/2026)
Proposée par Claude, validée par l'utilisateur. Paliers à 25 / 50 / 75 / 100 %. Laissé de côté : dos de carte exclusifs.

### 10. Choisir l'album de ses boosters — ✅ (23/12/2026)
Album favori sur l'accueil : environ 1 carte sur 2 en vient.

### 11. Missions du jour et série de connexion — ✅ (23/12/2026)
3 missions par jour + cadeau sur 7 jours.

### 12. Autres idées proposées le 23/12/2026 — 💡
**Faits le 23/12/2026** : cadre doré pour les doubles (5 exemplaires, décoratif car « pas de niveaux de cartes » est décidé), un pouvoir à déclencher pendant le combat, tour sans fin, quiz avec les photos, vitrine de 6 cartes sur l'accueil, 18 événements liés au vrai ciel (étoiles filantes, anniversaires spatiaux).

- **Refaire toute l'interface** (demande du 23/12/2026) : 3 propositions dessinées (A Observatoire, B Programme spatial, C Système vivant), https://claude.ai/artifact/SZhqbyboaNaYXXMpEWYnZW. L'utilisateur préfère la **A** (23/12/2026) ; 3 variantes de la A dessinées au même endroit (A1 Horizon, A2 Astrolabe, A3 Plein cadre), il aime la **A1 et la A3** : mélange construit dans la scène d'essai `Assets/Scenes/TestUI.unity` (interface seule), **en attente de son avis** ; rien n'est changé dans le jeu. **Dans `Main` le 23/12/2026** (mélange A1 + A3) ; la mosaïque n'a pas plu (rareté pas assez visible) : vraies cartes gardées, bandeau de rareté ajouté. À retravailler avec l'utilisateur quand il aura tout vu.

### 13. Jeu en plusieurs langues — ✅ (23/12/2026)
- Français, anglais, espagnol, allemand, italien, portugais du Brésil ; choix dans les Réglages avec un drapeau. Pas d'API de traduction (décidé avec l'utilisateur).

### 14. Écran des nouveautés après une mise à jour — ✅ (23/12/2026)
- Idée de l'utilisateur : une fenêtre qui dit tout ce qu'il y a dans la mise à jour. Pas demandé : un bouton pour la relire.

### 15. Refaire le logo de l'APK — ✅ (23/12/2026)
- Choix de l'utilisateur parmi 3 : la nébuleuse du Crabe dans le hublot doré, avec l'étoile du jeu. Non retenus : étoile avec orbite, carte noire et or.
- Le titre « SUPERNOVA TCG » de l'accueil est resté violet et blanc.

### 16. Refonte des combats — ✅ (demandée par l'utilisateur le 23/12/2026, dans toutes les versions depuis la 1.24)
**25/12/2026 : l'utilisateur a fait enlever l'ancien combat ; Conquête est le seul combat, pour tout le monde.** Ce qui suit raconte les étapes.

Après essai sur téléphone, il n'aime ni les animations ni le déroulement. Combats fermés (« Work in progress ») en attendant ; 3 façons de jouer à essayer dans `Tools/Combat/index.html` (page jouable) : **Conquête** (3 lieux, 5 tours, énergie ; conseillée), **Duel** (1 contre 1 avec énergie et triangle de types), **Défi** (comparer les vrais chiffres des cartes). **Choix de l'utilisateur (23/12/2026) : Conquête.** Essai jouable, caché derrière `/combat 1234` (cheat mode) ; l'ancien combat est rouvert pour tout le monde en attendant (23/12/2026).

**Suite de Conquête : choix de l'utilisateur (24/12/2026)**, maquettes dans `Tools/Combat/da/index.html?s=1|2|3` :
- **Style : « Face à face »** (n° 2) : joueur à gauche, adversaire à droite, une planète par lieu au milieu, anneau qui se remplit de la couleur de celui qui mène.
- **Règles à ajouter** : un pouvoir par type de carte, et une explosion une fois par partie (« coup Supernova »). Pas retenus : lieux surprenants, combos.
- **Animations** : spectaculaires mais **rapides** (« sinon on se fait vite chier »).
- **Où** : la carte du ciel (8 zones, 10 niveaux) avec une règle spéciale par boss ; poussière, boosters et titres à gagner. Pas de ligues.
- **On doit voir tout de suite le type de chaque carte en combat** (étoile, galaxie, planète…) : « là c'est pas super clair » (demande de l'utilisateur, 24/12/2026). Prévu : une icône par type, toujours au même endroit sur la carte, la même dans le paquet, les lieux et l'aide.
- **Pouvoirs, acceptés le 24/12/2026** : Planètes et lunes = Gravité (-1 à chaque carte adverse du lieu) ; Petits corps = Orbite (change de lieu une fois) ; Galaxies = Expansion (+1 par tour) ; Nébuleuses = Berceau (la prochaine carte coûte 1 de moins) ; Amas = Groupe (+1 par autre carte à soi sur le lieu) ; Engins = Sonde (pioche 1 carte) ; Astronautes = Mission (+3 si on perd sur ce lieu en la posant) ; Constellations = Guide (+1 sur les 2 autres lieux) ; Étoiles = Lumière (+1 à chacune de ses autres cartes du lieu). Explosion : double les points d'une carte posée, mais le joueur ne peut plus rien poser sur ce lieu. Équilibre à simuler.
- **Étapes 1 et 2 faites le 24/12/2026** (pouvoirs, Explosion, icônes, écran, animations, tuto, 6 langues). **Étape 3, première partie faite le 24/12/2026** : carte du ciel, tour, difficulté, récompenses.
- **Règle spéciale de chaque boss : ✅ validées par l'utilisateur et faites le 24/12/2026** (la règle vaut pour les deux camps sauf si c'est écrit, et elle est annoncée avant la partie) :
  1. Terre, « Terrain connu » : les bonus des lieux sont doublés.
  2. Orion, « Nuit noire » : un seul lieu est visible au 1er tour, puis un de plus à chaque tour.
  3. Bételgeuse, « Supernova » : à la fin du tour 3, le lieu du milieu explose et ses cartes disparaissent.
  4. Galaxie d'Andromède, « Collision » : au tour 4, les cartes des lieux du haut et du bas échangent leur place.
  5. Nébuleuse de la Carène, « Pouponnière » : le boss reçoit une petite carte gratuite à chaque tour.
  6. Falaises cosmiques, « Brouillard » : les cartes du boss restent cachées jusqu'au dernier tour.
  7. Télescope Hubble, « Il voit tout » : le boss voit tes cartes avant de poser les siennes.
  8. Thomas Pesquet, « Apesanteur » : toutes les cartes peuvent changer de lieu, comme avec Orbite.
- **Changé après simulation** par rapport aux pouvoirs acceptés (trop faibles, moins de 30 % de parties gagnées) : Orbite = peut bouger **à chaque tour**, +2 par voyage ; Berceau = -1 énergie **et +2 points** ; Sonde = +1 aux cartes en main, en plus de la carte. Résultat : 39 à 53 % selon le type. Orbite à +3 : 82 % en abusant des comètes, donc refusé.
- Jouer au hasard gagne 7 % des parties, toujours la plus forte carte 15 %, 10 Supernova 0 %.

**Retours après essai du jeu (24/12/2026)** — ✅ fait le 24/12/2026 (un plus gros retour est prévu le 25/12/2026) :
- **Mettre le logo du type de carte juste en dessous de chaque lieu.** Exemple de l'utilisateur : Mars aime bien les engins, donc afficher le petit logo « engin » juste sous Mars, pour comprendre tout de suite quelles cartes y vont. Aujourd'hui c'est seulement écrit, et les logos ne sont pas clairs.
- Résultat : jusqu'à 2 logos sous la planète. « Disque de poussière » aime une rareté et non un type : une étoile de la couleur de Poussière et une de Lunaire (choix de Claude, à confirmer).

### 17. Changer tous les sons — ✅ 24/12/2026 (demandée par l'utilisateur le 23/12/2026)
- Avant, les effets étaient fabriqués par code dans `Assets/Scripts/Core/Sfx.cs` ; la musique est `Assets/Audio/Music/SpaceAmbient.wav`.
- **24/12/2026 : 5 ambiances proposées ; choix de l'utilisateur : Cristal pour les menus et les boosters, Cinéma pour les combats. C'est dans le jeu.** Page d'écoute : `Tools/Sons/index.html` (29 sons par ambiance + les sons actuels) : 1 Cristal, 2 Cockpit, 3 Cinéma, 4 Matière, 5 Rétro. La musique actuelle reste.
- Sons fabriqués par `Tools/Sons/make.py` (Python + numpy), accordés à la musique (ré majeur ; les sons actuels sont en do). Refaire la page : `make.py <dossier>`, `page.py bandes <dossier>`, `mp3.ps1 <dossier>`, `page.py page <dossier>` (les sons actuels demandent les `.f32` extraits de Unity).
- Vrais sons enregistrés possibles à la place : Kenney (CC0 : Casino Audio, Interface Sounds, Sci-fi Sounds), OpenGameArt (papier, CC0). Demander avant de télécharger.
- Les sons de combat sont dans les propositions ; ceux de l'ancien combat (manche, élan, coup, esquive, soin, retour) sont partis avec lui le 25/12/2026.

### 18. Statistiques de jeu (Unity Analytics) — ✅ (24/12/2026 ; liste exacte des événements : `Docs/Statistiques.md`)
But : voir où les joueurs s'arrêtent. Les chiffres sont pour l'utilisateur seulement.
- **Prix** : gratuit jusqu'à 50 000 joueurs par mois, puis environ 0,0036 $ par joueur ; environ 500 événements conseillés par joueur et par mois ([prix](https://unity.com/products/gaming-services/pricing), [FAQ](https://docs.unity.com/ugs/en-us/manual/analytics/manual/faq)). Tableau de bord avec entonnoirs (« funnels ») ; événements bruts gardés 13 mois.
- **Flags proposés** (événement : où dans le code → ce qu'on apprend) :

| Événement | Où | Ce qu'on apprend |
|---|---|---|
| `tuto_etape` (numéro) | `Tutorial.Open` | l'étape où on abandonne |
| `tuto_passe` (numéro) | `Tutorial.Skip` | qui saute le tuto, et quand |
| `booster_ouvert` (album, nombre total, spécial) | `Booster.Open` et boosters spéciaux | combien de boosters avant d'arrêter |
| `reserve_vide` | `HomeScreen.OpenPack`, quand il reste 0 | si l'attente fait partir les gens (utile pour l'idée 19) |
| `ecran` (nom) | `GameManager.Show` | les écrans utilisés ou ignorés |
| `jeu_quitte` (dernier écran, durée) | `GameManager.OnApplicationPause` | où on ferme le jeu |
| `combat_debut` (zone, niveau, tour ou carte du ciel) | `DeckScreen.Fight` | si le combat est essayé |
| `combat_fin` (zone, niveau, résultat, boss) | `ConquestScreen.ShowResult` | niveaux trop durs ou trop faciles |
| `combat_abandon` (zone, niveau, tour) | `ConquestScreen.Back` avant la fin | parties lâchées en route |
| `carte_fabriquee` (rareté) | `Save.Craft` | si la poussière sert |
| `recompense` (cadeau, mission, album, quiz, événement) | `Daily`, `AlbumRewards`, `Quiz`, `SkyEvents` | ce qui fait revenir |
| `reglage` (langue, couleur) | `SettingsScreen` | couleur et langue préférées |

- **Les 3 entonnoirs à regarder d'abord** : tuto (étape par étape) ; 1er booster → 5e → 20e → premier combat ; niveaux de la carte du ciel. Plus le retour le lendemain et après 7 jours.
- **Ne jamais envoyer** : nom, texte tapé, code de sauvegarde.
- **Consentement** : demander avant (oui ou non), et pouvoir changer dans les Réglages. Sans accord, rien n'est collecté : `EndUserConsent` / `AnalyticsIntent` ([doc](https://docs.unity.com/en-us/analytics/privacy-and-consent/manage-data-privacy)). La [CNIL](https://www.cnil.fr/fr/cookies-solutions-pour-la-mesure-daudience) dispense certaines mesures d'audience de consentement, mais à des conditions strictes ; rien trouvé qui dise que Unity Analytics les remplit, donc on demande. On ne verra que ceux qui disent oui. En France, avant 15 ans il faut aussi [l'accord d'un parent](https://www.cnil.fr/fr/recommandation-4-rechercher-le-consentement-dun-parent-pour-les-mineurs-de-moins-de-15-ans).
- **Collecté tout seul par Unity** : adresse IP et numéro d'installation, entre autres ([liste](https://docs.unity.com/en-us/analytics/privacy-and-consent/privacy-overview)). À déclarer à Google ([réponses proposées par Unity](https://docs.unity.com/en-us/analytics/privacy-and-consent/google-data-safety)).
- **Quand** : au plus tard pour le test fermé avec les 12 testeurs, c'est là que ça sert le plus.

### 19. Pub au choix : « +5 boosters » — 💡 (demandée par l'utilisateur le 24/12/2026, rien n'est codé)
Pas de pub imposée : un bouton « +5 » sur l'accueil, on regarde une pub, on gagne 5 boosters. C'est le format « avec récompense » (rewarded).
- **Réglage proposé, à décider** : bouton visible seulement quand la réserve est vide, 2 fois par jour au plus. 5 boosters = 50 min d'attente (1 toutes les 10 min, 10 max). Sans limite, l'attente ne sert plus à rien et la collection se finit trop vite.
- **Règles AdMob** ([page](https://support.google.com/admob/answer/7313578)) : le joueur accepte avant ; il peut quitter la pub ; refuser ne bloque rien ; la récompense annoncée est donnée ; elle reste dans le jeu et ne s'échange pas. **Récompense au hasard permise** si on dit avant la pub que c'est du hasard, avec toutes les récompenses possibles faciles à voir. Le jeu n'affiche les chances nulle part : ajouter une petite fenêtre (60 / 25 / 10 / 4 / 1 %).
- **Google Play** : les pubs choisies par le joueur échappent à la règle des 15 secondes ([page](https://support.google.com/googleplay/android-developer/answer/9857753)). Si des enfants sont visés, règles bien plus strictes ([Familles](https://support.google.com/googleplay/android-developer/answer/9893335)) : garder 13 ans et plus.
- **Consentement en Europe** : outil certifié par Google obligatoire pour les pubs personnalisées ([page](https://support.google.com/admob/answer/13554116)). Même les pubs non personnalisées utilisent des identifiants et demandent un accord là où la loi l'exige ([page](https://support.google.com/admob/answer/7676680)). Proposition : pubs **non personnalisées** seulement, avec l'outil de Google (UMP).
- **Quel réseau** : AdMob seul, le plus simple. Unity Ads en direct : Unity prévient que les résultats peuvent baisser depuis avril 2026 et conseille LevelPlay ([doc](https://docs.unity.com/en-us/ads-unity/4.19.0/sdk-integration/rewarded-ads)), trop lourd pour débuter.
- **Combien ça rapporte** : environ 9 $ pour 1 000 pubs vues en Europe sur Android ([estimation](https://blog.playio.co/mobile-game-ecpm-benchmarks-2026), sources peu sûres, sans doute moins en non personnalisé). 100 joueurs × 1 pub par jour ≈ 27 $ par mois.
- **À vérifier par l'utilisateur avant** : âge minimum et compte de paiement AdMob, déclaration des revenus, lois sur les « loot boxes » dans les pays visés.
- **Flags** : `pub_proposee`, `pub_acceptee`, `pub_finie`, `pub_echec`.

**Ce que 18 et 19 changent tous les deux** : remettre la permission INTERNET (`PublicBuild`), refaire la page de confidentialité, la phrase des crédits (6 langues), le formulaire « Sécurité des données » et la fiche Google Play, qui promet aujourd'hui « sans publicité, sans achat, sans internet ». Le jeu doit rester jouable hors connexion.
**Ordre conseillé** : 18 d'abord, test avec les 12 testeurs, puis 19 si `reserve_vide` montre que l'attente gêne.

### 20. Nouvelle collection de cartes : 6 thèmes proposés — ✅ « Merveilles du ciel », « La Terre vue de l'espace » et « Univers extrême » faits (25/12/2026) ; les 3 autres restent des idées
Compté sur Wikimedia Commons : photo principale de l'article Wikipédia anglais, licence libre pour un jeu vendu (pas de NC, ND ni GFDL seule), au moins 600 px. Les descriptions et les images restent à vérifier une par une (voir `Docs/Sortie.md`).

| Thème | Photos libres / sujets testés | À savoir |
|---|---|---|
| **Merveilles du ciel** (aurores, éclipses, halos, étoiles filantes) — **conseillé** | 39 / 50 | aucun album ne ressemble à ça ; surtout CC BY-SA (crédits obligatoires) |
| **Paysages d'ailleurs** (Olympus Mons, Grande Tache rouge, cratères) | 56 / 69 | presque tout en domaine public ; beaucoup de photos grises |
| ✅ **Univers extrême** (trous noirs, restes de supernovas, galaxies lointaines), fait avec 50 photos | 52 / 68 | retirer les doublons (M87, Persée A, Quintette de Stephan) ; proche des albums Ciel profond, Caldwell et NGC |
| ✅ **La Terre vue de l'espace** (ouragans, volcans, deltas), fait avec 50 photos de la NASA | 47 / 60, dont environ 27 prises de l'espace | les autres photos à chercher chez la NASA ou Copernicus |
| **Météorites et cratères** | 43 / 57 | beaucoup de cailloux sur fond blanc |
| **Observatoires** | 50 / 60 | des bâtiments ; l'ELT est une image de synthèse, à remplacer |

- **Écarté** : exoplanètes, car il n'existe presque pas de vraies photos (dessins d'artiste).
- **Un album, c'est aussi** : booster 3D, dos de carte, zone de combat avec 10 niveaux et règle de boss, textes en 6 langues, crédits.
- Outils et résultats de la recherche : `Temp/Themes/` (pas dans git).

**Liste proposée pour « Merveilles du ciel » (25/12/2026)** : 50 cartes dans `Tools/CardData/catalog_sky.json` (clé, nom, famille, rareté, photo, licence, auteur). 3 Supernova, 4 Nébuleuse, 7 Stellaire, 12 Lunaire, 24 Poussière (comme Étoiles célèbres).
- Photos regardées une par une en petit ; écartés : tableau, gravure, simulation (« parade des planètes »), carte dessinée de la Voie lactée.
- Photos faibles : Grande Conjonction 2020 (très noire), Sylphe rouge (minuscule sur la photo), Rayon vert (montage de 16 images), Transit de Mercure (point très petit).
- Décidé avec l'utilisateur (25/12/2026) : type « Phénomènes » ajouté, booster **Aurore** choisi parmi 3 (Aurore, Éclipse, les deux).
- En réserve : Géminides, Êta aquarides, Lune et Vénus, sous-soleil, crépuscule, mirage.
