# Ciel Profond (Gamble Game) — notes pour Claude

> **Message pour Claude, à lire à chaque lancement.** Ce fichier est le mémo du projet : ce qui a déjà été fait, comment le jeu est organisé, et la boîte à idées.
> **Tiens-le à jour** : après chaque travail important, ajoute une ligne dans « Journal » et change le statut des idées concernées.
> L'utilisateur parle français : réponds en français, simplement.

## Le projet
- Jeu mobile (portrait 1080×1920) de **collection de cartes sur le thème de l'espace** : on ouvre des boosters de 5 cartes, on collectionne, on fabrique les cartes manquantes avec de la « poussière d'étoile ».
- **Unity 6.3 (6000.3.9f1)**, URP, Input System, UI uGUI (composant `Text` classique). Scène du jeu : `Assets/Scenes/Main.unity`.
- 5 raretés : Poussière, Lunaire, Stellaire, Nébuleuse, Supernova (60 / 25 / 10 / 4 / 1 %) + version « prismatique ». Système de pitié sur les boosters.
- 1030 cartes : 30 faites à la main + 1000 générées (`Assets/Scripts/Data/CardGenerator.cs`). Les illustrations sont dessinées par code (`Proc.Art`). **Va changer** : elles seront toutes remplacées par ~30 vraies cartes du système solaire (idée 2, en cours).
- Dépôt git (branche `main`). Sauvegarde locale non suivie par git : `Backups/` (copie d'avant la refonte du 10/12/2026).

## Règle importante : le jeu est construit dans la scène, pas par code
L'utilisateur veut **utiliser la Hierarchy et la scène**. Toute nouvelle interface se fait dans la scène `Main` ou dans un prefab, avec des références `[SerializeField]` réglées dans l'Inspector. Ne pas revenir à une interface construite par code (`Gui.*`).
Seules les choses variables ou aléatoires sont créées au lancement : étoiles du fond, particules, illustrations des cartes, cartes dans le booster et pages de l'album (créées à partir des prefabs).

### Hierarchy de la scène Main
```
Main Camera        (HDR + post-processing activés)
EventSystem        (InputSystemUIInputModule)
GameManager        (GameManager : liste des écrans + écran de départ ; Juice : tremblement, flash, particules, bloom)
Audio              (Sfx + 13 AudioSources ; la dernière = "riser")
PostFX             (Volume global → Assets/Settings/PostFX.asset : Bloom + Vignette)
Canvas             (Screen Space - Camera, 1080×1920)
 ├─ World          (ce qui tremble avec le screen shake)
 │   ├─ Background (Starfield : dégradé, 3 nuages, étoiles)
 │   └─ SafeArea / Screens
 │        ├─ HomeScreen        (titre, booster flottant, OUVRIR, COLLECTION, SON, bouton +5 temporaire)
 │        ├─ CollectionScreen  (progression, filtres par rareté, grille 3×3 paginée, flèches, MES CARTES, RETOUR)
 │        │    └─ CardDetail   (vue d'une carte en grand + bouton CRÉER)
 │        └─ OpeningScreen     (Stage où apparaissent le booster et les cartes, textes, ENCORE / CONTINUER)
 └─ FX             (flash blanc + particules, par-dessus tout)
```

### Comment ça marche
- **Écrans** : chaque écran hérite de `GameScreen` (dans `GameManager.cs`). `GameManager.Show<T>()` désactive l'ancien écran avec un fondu et active le nouveau. `OnShow()` remet l'écran à zéro à chaque affichage.
- **Boutons** : composant `JuicyButton` (prefab `Button`). L'action se règle dans l'Inspector, dans le champ **On Pressed** (UnityEvent), qui appelle une méthode publique de l'écran (ex. `HomeScreen.OpenPack`). Le champ `onClick` (code) sert seulement aux cases de la collection.
- **Prefabs** (`Assets/Prefabs`) : `Button`, `DustCounter`, `Card` (`CardView.Setup` y met les infos de la carte), `Pack` (`PackView`), `CollectionCell`.
- **Images de l'interface** : PNG dans `Assets/Resources/UI` (Rounded, Circle, Glow, Sparkle, Rays, Shine, Ring, Holo, CardBack, PackArt, Crimp, BgGradient). `Proc.Rounded` etc. les chargent, et les génèrent par code si le fichier manque.
- **Brillance / bloom** : matériaux `Assets/Materials/UI_HDR_x*.mat` (couleur > blanc). `Proc.Hdr(x)` en crée à la volée pour les valeurs qui changent selon la rareté.
- **Animations** : `Tween` (système maison : `Tween.Scale / Move / Fade / Punch / Delay`). **Sons** : `Sfx`, tous fabriqués par code. **Effets** : `Juice` (Shake, Flash, Burst, BloomPulse, HitStop…).
- **Sauvegarde** : `Save.cs` (PlayerPrefs, clé `cielprofond_save_v1`). Les cartes possédées sont rangées par numéro (`counts[id]`, `prismCounts[id]`).

### Astuces pour tester avec Unity MCP
- En mode Play, exécuter `Application.runInBackground = true;`, sinon le jeu avance à peine quand l'éditeur n'est pas au premier plan.
- Si Unity recompile pendant le mode Play, les variables statiques sont remises à zéro (`GameManager.I` devient null) : arrêter et relancer le mode Play.
- Les captures d'écran vont dans `Temp/Screenshots` (pour ne pas encombrer Assets).

## Journal (ce qui a déjà été fait)
- **10/12/2026** — Idée 3 faite : réserve de 10 boosters max, un nouveau toutes les 10 min (`Save.MaxPacks`, `Save.PackInterval`). Le bouton de test « +5 boosters » est gardé dans toutes les versions (**à enlever plus tard**).
- **10/12/2026** — **Refonte complète** : toute l'interface, qui était construite par code au lancement, est maintenant dans la scène `Main` et dans des prefabs (voir plus haut). Testé en mode Play : accueil, ouverture complète d'un booster, ENCORE, collection, filtres, vue détaillée. Pas encore testé à la main : déchirer au doigt, swipe des pages, inclinaison de la carte.
- **10/12/2026** — Le fichier d'idées `Idees/IDEES.md` est devenu ce `CLAUDE.md` (à la racine du projet, pour être lu automatiquement par Claude Code).
- **10/12/2026** — Idée 2 lancée : toutes les décisions pour le test des 30 vraies cartes ont été prises (voir idée 2, « Décidé… 2e série de questions »). Le travail commence après le commit de l'utilisateur.

## À faire / points ouverts
- Enlever le bouton de test « +5 » (`Btn_Debug+5 (TEMPORAIRE)` dans HomeScreen, méthode `HomeScreen.AddDebugPacks`) avant une sortie.
- Idée 2 (en cours) : petit test de ~30 cartes du système solaire d'abord. Avant : identifiants stables dans la sauvegarde (voir idée 2, point 6).
- Astronautes avec vrais noms/photos : vérifier le droit à l'image avant une sortie publique.

---

# Boîte à idées

Chaque idée : date, description, statut.
Statuts : 💡 à creuser · 📋 validée (à faire) · 🚧 en cours · ✅ faite · ❌ abandonnée

## Idées

### 1. Plus de cartes — 💡
*Ajoutée le 10/12/2026*
Rajouter encore plus de cartes au jeu.
- État actuel : 1030 cartes (30 faites à la main + 1000 générées dans `Assets/Scripts/Data/CardGenerator.cs`).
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
- *Étoiles célèbres*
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

**8. Points juridiques à vérifier avant une sortie publique**
- Respecter la licence de chaque photo, avec les crédits dans le jeu.
- Ne pas utiliser les logos NASA/ESA. Ne pas laisser croire que le jeu est officiel ou soutenu par une agence spatiale.
- **Astronautes** (choix fait : vrais noms et photos) : ce sont de vraies personnes. Utiliser leur nom et leur visage dans un jeu commercial peut demander leur accord (droit à l'image), surtout pour les personnes vivantes. À vérifier avant la sortie ; options de repli si besoin :
  - se limiter aux missions et aux engins ;
  - faire des cartes « hommage » sans photo de visage ;
  - créer des astronautes fictifs ;
  - demander conseil à un juriste avant la sortie.

### 3. Boosters : réserve de 10 max, un nouveau toutes les 10 min — ✅
*Ajoutée le 10/12/2026 · faite le 10/12/2026*
Pouvoir stocker jusqu'à 10 boosters, et en recevoir un nouveau toutes les 10 minutes.
- Fait : `MaxPacks = 10` et `PackInterval = 10 min` dans `Assets/Scripts/Data/Save.cs` (avant : 3 max, un toutes les 4 min).
- Le bouton de test « +5 » de l'accueil (`HomeScreen.cs`) est gardé **dans toutes les versions** pour l'instant → **à enlever plus tard**.

### 4. Système de combat contre des bots — 💡
*Ajoutée le 10/12/2026*
Utiliser les cartes de sa collection pour se battre contre des bots (IA).
- À définir : règles du combat (stats des cartes : attaque / défense / PV / coût ?), taille du deck, déroulé d'un tour, niveaux de difficulté des bots, récompenses (boosters, poussière…).
