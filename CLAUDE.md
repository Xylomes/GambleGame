# Ciel Profond (Gamble Game) — notes pour Claude

> **Message pour Claude, à lire à chaque lancement.** Ce fichier est le mémo du projet : ce qui a déjà été fait, comment le jeu est organisé, et la boîte à idées.
> **Tiens-le à jour** : après chaque travail important, ajoute une ligne dans « Journal » et change le statut des idées concernées.
> L'utilisateur parle français : réponds en français, simplement.

## Le projet
- Jeu mobile (portrait 1080×1920) de **collection de cartes sur le thème de l'espace** : on ouvre des boosters de 5 cartes, on collectionne, on fabrique les cartes manquantes avec de la « poussière d'étoile ».
- **Unity 6.3 (6000.3.9f1)**, URP, Input System, UI uGUI (composant `Text` classique). Scène du jeu : `Assets/Scenes/Main.unity`.
- 5 raretés : Poussière, Lunaire, Stellaire, Nébuleuse, Supernova (60 / 25 / 10 / 4 / 1 %) + version « prismatique ». Système de pitié sur les boosters.
- **30 vraies cartes** du set « Système solaire » (Soleil, 8 planètes, 5 planètes naines, 16 lunes), avec de vraies photos (NASA, domaine public). Les anciennes cartes inventées ont été supprimées le 10/12/2026.
- Cartes : fichier `Assets/Resources/Cards/cards.json`, **fabriqué par `Tools/CardData/build_cards.py`** (pour ajouter ou changer une carte : modifier ce script et le relancer avec `python -I Tools/CardData/build_cards.py`). Photos : `Assets/Resources/Cards/Photos/` (téléchargées avec `Tools/CardData/download.py`, crédits dans `Tools/CardData/credits.json`).
- Chaque carte a un **identifiant stable** (`key`, ex. `planet:mars`) : ne jamais le changer, c'est lui qui est enregistré dans la sauvegarde.
- Dépôt git (branche `main`). Sauvegarde : `Backups/` (copie d'avant la refonte du 10/12/2026, incluse dans le commit `88cf9d6`). Claude lit l'historique directement avec git (pas besoin de Fork).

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
Card3DStudio       (loin de l'écran, x = 5000 : Front/BackCamera + Front/BackCanvas avec le prefab Card filmé,
                    Stage3D : Card (modèle 3D), ViewCamera, 3 lumières, SupernovaFX. Caméras éteintes au repos)
Canvas             (Screen Space - Camera, 1080×1920)
 ├─ World          (ce qui tremble avec le screen shake)
 │   ├─ Background (Starfield : dégradé, 3 nuages, étoiles)
 │   ├─ Card3DDisplay (désactivé : image qui affiche la carte 3D, accrochée sur une carte Supernova quand il le faut)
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
- **Prefab Card** : photo dans le cadre (`ArtBorder/ArtWindow/Art`, entière grâce à un AspectRatioFitter) pour Poussière/Lunaire/Stellaire ; **pleine carte** (`FullArtGroup` : photo + ombre `Shade`) pour Nébuleuse/Supernova (`CardDef.FullArt`). Sous le nom : étiquette `RarityBadge` (famille · rareté, fond sombre + contour couleur de rareté), étoiles, 3 lignes de stats (`Stats/Stat1..3`, Label + Value), phrase. Cartes rares (Nébuleuse/Supernova, non prismatiques) : **bord métallique** `GoldFoil` (texture argentée `Resources/UI/MetalFoil.png` teintée de la couleur de la rareté (l'ancienne texture dorée `GoldFoil.png` n'est plus utilisée), reflets qui suivent l'inclinaison) et bord plus épais (`rareBorder` = 22, sinon `normalBorder` = 14, réglables dans l'Inspector de CardView). **Supernova (non prismatique) : bordure solaire** par-dessus, dans `Front` : `SolarPlasma` (feu qui coule, texture `Assets/Card3D/SolarPlasma.png`), filets dorés `OuterLine` / `InnerLine` (sprite `Assets/Card3D/RoundedLine.png`), étoiles `CornerStar1..4` ; allumée par `CardView.Setup`, animée par `CardView.AnimateSolarBorder` (partout : collection, booster, carte 3D).
- **Carte 3D (Supernova seulement, `CardDef.Is3D`)** : `Card3DStudio` filme le prefab Card (recto/verso → `Assets/Card3D/CardFront/CardBack.renderTexture`), les colle sur le modèle 3D (`Card3D.asset`, tranche couleur de la rareté), et `ViewCamera` filme la carte dans `Card3DView.renderTexture`. `Card3DDisplay` (RawImage) affiche cette image : `AttachTo(carte2D, faceUp)` prend la place exacte de la carte 2D (la carte 2D cache son `flipper` mais reste là pour les animations), `Flip(durée, auMilieu, àLaFin)`, `Detach()` la remet en place. Glisser = tourner (`dragSpeed` 0,1), toucher = `onTap` ou retourner (`tapToFlip`). Utilisée par `OpeningScreen` (révélation en 3D, toucher = continuer) et `CardDetailPopup` (vue détaillée, toucher = retourner). **Toujours appeler `Detach()` avant de détruire la carte 2D** sur laquelle elle est accrochée.
- **Effets Supernova** (`Stage3D/SupernovaFX`, script `Assets/Scripts/UI/SupernovaFX.cs`) : couronne (`CoronaA/B`), `Halo`, braises (`Embers`) et étincelles du retournement (`FlipBurst`) **derrière la carte**, lumière qui tourne (`SweepLight`), tranche qui pulse (pas en prismatique). Matériaux additifs `Assets/Card3D/FX_Glow/FX_Rays/FX_Spark.mat`, mis en **file de rendu 1990** (avant la carte, 2000) par `SupernovaFX.Awake` : la carte recouvre toujours les effets, même quand elle tourne. ⚠ Ne pas régler la file dans l'asset : URP la remet à 3000 au chargement (matériau transparent). `Card3DStudio.Show/Hide` appelle `SupernovaFX.SetCard`, `Card3DDisplay.Flip` appelle `Card3DStudio.Burst`. Pour que la couronne ne soit pas coupée, la vue 3D est plus grande que la carte : `Card3DDisplay` 1400×1750 (texture `Card3DView` pareil, `ViewCamera` FOV 60,2) ; `raycastPadding` garde la zone tactile à 880×1100.
- **Photos** : `Proc.Photo(card)` charge la photo depuis Resources ; `Proc.Art(card)` renvoie la photo si elle existe, sinon l'illustration générée (de secours).
- **Images de l'interface** : PNG dans `Assets/Resources/UI` (Rounded, Circle, Glow, Sparkle, Rays, Shine, Ring, Holo, CardBack, PackArt, Crimp, BgGradient). `Proc.Rounded` etc. les chargent, et les génèrent par code si le fichier manque.
- **Brillance / bloom** : matériaux `Assets/Materials/UI_HDR_x*.mat` (couleur > blanc). `Proc.Hdr(x)` en crée à la volée pour les valeurs qui changent selon la rareté.
- **Animations** : `Tween` (système maison : `Tween.Scale / Move / Fade / Punch / Delay`). **Sons** : `Sfx`, tous fabriqués par code. **Effets** : `Juice` (Shake, Flash, Burst, BloomPulse, HitStop…).
- **Sauvegarde** : `Save.cs` (PlayerPrefs, clé `cielprofond_save_v2`). Enregistre `keys[]` + `counts[]` + `prismCounts[]` ; au chargement, les nombres sont remis dans l'ordre des cartes grâce aux clés (ajouter des cartes ne décale rien). Pendant la partie on utilise `counts[card.id]`. L'ancienne sauvegarde `v1` (cartes inventées) est ignorée.

### Performances (règles à garder)
- **Animer la transparence d'une image UI à chaque image : `graphic.canvasRenderer.SetAlpha(a)`**, pas `graphic.color` (changer `.color` reconstruit la forme à chaque image). Utilisé par `Starfield` (scintillement), `Juice` (particules : taille posée une fois puis `localScale`), `CardView.SetGlow`.
- Ne pas réécrire un `Text` à chaque image : le faire seulement quand la valeur change (ex. `HomeScreen.Refresh`).
- `Card3DStudio` au repos : caméras éteintes, cartes filmées et leurs Canvas désactivés, textures de rendu libérées (`Release`) ; recréées dans `Show`.
- Textures de la carte 3D : faces `CardFront/CardBack` en `B10G11R11` (HDR sans transparence, le matériau est opaque), sans anti-crénelage, profondeur `D24S8` (le stencil sert aux masques UI) ; `Card3DView` reste en `RGBA16F` (transparence nécessaire) avec anti-crénelage ×2.
- Bloom (`PostFX.asset`) en `Downscale = Quarter`.
- Mesurer : dans l'éditeur, `EditorLoop` (~15 ms) est le temps de Unity lui-même, pas du jeu. Le compteur « GC Allocated In Frame » inclut l'éditeur : utiliser le Profiler (colonne GC Alloc du PlayerLoop) pour le jeu seul.

### Astuces pour tester avec Unity MCP
- En mode Play, exécuter `Application.runInBackground = true;`, sinon le jeu avance à peine quand l'éditeur n'est pas au premier plan.
- Si Unity recompile pendant le mode Play, les variables statiques sont remises à zéro (`GameManager.I` devient null) : arrêter et relancer le mode Play.
- Les captures d'écran vont dans `Temp/Screenshots` (pour ne pas encombrer Assets).

## Journal (ce qui a déjà été fait)
- **10/12/2026** — Idée 3 faite : réserve de 10 boosters max, un nouveau toutes les 10 min (`Save.MaxPacks`, `Save.PackInterval`). Le bouton de test « +5 boosters » est gardé dans toutes les versions (**à enlever plus tard**).
- **10/12/2026** — **Refonte complète** : toute l'interface, qui était construite par code au lancement, est maintenant dans la scène `Main` et dans des prefabs (voir plus haut). Testé en mode Play : accueil, ouverture complète d'un booster, ENCORE, collection, filtres, vue détaillée. Pas encore testé à la main : déchirer au doigt, swipe des pages, inclinaison de la carte.
- **10/12/2026** — Le fichier d'idées `Idees/IDEES.md` est devenu ce `CLAUDE.md` (à la racine du projet, pour être lu automatiquement par Claude Code).
- **10/12/2026** — Idée 2 lancée : toutes les décisions pour le test des 30 vraies cartes ont été prises (voir idée 2, « Décidé… 2e série de questions »).
- **10/12/2026** — **Idée 2, test de 30 cartes fait** : les 1030 cartes inventées sont supprimées (`CardGenerator.cs` effacé) ; 30 vraies cartes du système solaire lues dans `cards.json` ; 30 photos NASA/domaine public (Éris, Hauméa, Makémaké : images Hubble floues, gardées à la demande de l'utilisateur) ; identifiants stables + nouvelle sauvegarde `v2` ; prefab Card refait (stats, famille, pleine carte holographique pour Nébuleuse/Supernova). Testé en mode Play : 26 boosters ouverts, collection, sauvegarde. Sauvegarde remise à zéro après le test.
- **10/12/2026** — **Bug corrigé** : après OUVRIR, toucher le booster pendant son animation bloquait l'accueil (plus rien ne marchait) et faisait perdre un booster. Cause : le changement d'écran était dans la fin du tween d'échelle du booster, remplacé par l'animation d'appui du bouton (même objet, même canal). Correction : `Tween.Delay` à part dans `HomeScreen.OpenPack` (même chose pour le bouton CRÉER de `CardDetailPopup`). **Règle : ne jamais mettre une action importante dans le `done` d'un tween sur un objet qui est aussi un bouton** ; utiliser `Tween.Delay`.
- **10/12/2026** — **TEST carte 3D** (pas encore dans le jeu) : scène `Assets/Scenes/Test3DCard.unity` (pas dans les Build Settings) + dossier `Assets/Test3D/` (script `Card3DTest`, modèle `Card3D.asset` 5×7 avec coins de 0,42 et tranche de 0,05, matériaux URP Lit, textures `CardFront/CardBack.renderTexture`). Les faces sont le vrai prefab Card filmé en direct par 2 caméras (`CardRenderRig`) → holo et bord doré animés ; lumières (blanche, or, bleue) pour de vrais reflets ; glisser = tourner, clic/Espace = retourner, N/P = changer de carte. Pour tout enlever : supprimer la scène et le dossier `Assets/Test3D`.
  - Essai couleur de rareté (Soleil) : la tranche (`Edge Rarity Color`, MaterialPropertyBlock sur le matériau n°2) prend la couleur de la rareté ; prismatique = tranche arc-en-ciel. Tranche épaissie à 0,1 (échelle Z = 2 sur l'objet `Card`). Le cadre du recto, lui, est teinté par `CardView` (comme dans le jeu).
  - Sensibilité de rotation réduite (`dragSpeed` 0,25 → 0,1).
  - ✔ **Décidé (10/12/2026) : la carte 3D est réservée à la rareté la plus rare (Supernova).**
  - **Essai « Supernova plus stylée »** (scène de test seulement, objet `SupernovaFX (TEST)`, script `Assets/Test3D/SupernovaFX.cs`) : couronne solaire (2 couches de rayons `CoronaA/B` qui tournent en sens inverse et respirent, orange-rouge HDR), halo, braises qui montent (`Embers`), étincelles au retournement (`FlipBurst`), lumière qui tourne autour de la carte (`SweepLight`), tranche qui pulse. Actif seulement pour les Supernova. Matériaux additifs `Assets/Test3D/FX_*.mat` (URP Particles/Unlit). Pas encore dans le jeu : à intégrer si l'utilisateur valide.
  - **Essai « bordure solaire »** (même scène de test, objets `(TEST)` ajoutés dans `Front` de la carte filmée `Card (Front)`) : `SolarPlasma` (texture `Assets/Test3D/SolarPlasma.png`, feu qui coule à la place du métal), filets dorés `OuterLine` / `InnerLine` (sprite `Assets/Test3D/RoundedLine.png`, qui respirent), 4 étoiles `CornerStar1..4` qui scintillent. Pilotés par `SupernovaFX` (Supernova seulement). Pas encore dans le jeu.
  - Particules (`Embers`, `FlipBurst`) placées **derrière la carte** (z = 0,4 et 0,3 ; la carte est à z = 0, la caméra devant à z = -11,5) ; boîte d'émission des braises affinée (profondeur 0,2) et leur bruit coupé sur l'axe Z pour qu'elles ne repassent pas devant.
  - Les fichiers 3D (modèle, matériaux, textures de rendu) ont été déplacés dans `Assets/Card3D/` (la scène de test les utilise toujours). `Assets/Test3D/` ne contient plus que le script de test.
- **10/12/2026** — **Carte 3D intégrée au jeu pour les Supernova** : dans le booster, une Supernova se retourne en vraie 3D puis on peut la tourner au doigt (toucher = continuer) ; dans la vue détaillée de la collection, elle s'affiche en 3D (glisser = tourner, toucher = retourner ; création = retournement 3D). Les autres raretés restent en 2D. Testé en mode Play (booster forcé à 5 Supernova, rotation, rangement en 2D, récapitulatif, vue détaillée, retour en 2D pour Mars) ; la partie de l'utilisateur a été sauvegardée avant le test et restaurée après.
- **10/12/2026** — **Bord de la couleur de la rareté pour toutes les cartes** (dans le jeu) : Poussière/Lunaire/Stellaire l'avaient déjà ; le bord métallique de Nébuleuse/Supernova (`GoldFoil`) est maintenant teinté de la couleur de la rareté (`CardView.foilWhiten` = 0,15 : 0 = couleur pure, 1 = argent ; la texture est grise car une texture dorée teintée donnait de fausses couleurs, ex. Mars rose au lieu de violet). La tranche de la carte 3D suit aussi la couleur de la rareté.
- **10/12/2026** — Cartes rares plus visibles (demande de l'utilisateur) : la ligne famille · rareté est sur une étiquette sombre avec un contour de la couleur de la rareté (lisible sur les photos) ; bord en feuille d'or métallique et plus épais pour Nébuleuse et Supernova.

- **10/12/2026** — **Effets Supernova intégrés au jeu** (couronne, halo, braises et étincelles derrière la carte, lumière qui tourne, tranche qui pulse) : objet `SupernovaFX` copié de la scène de test dans `Card3DStudio/Stage3D`, script déplacé dans `Assets/Scripts/UI/` (il marche toujours dans la scène de test). La « bordure solaire » a été intégrée juste après (voir ligne suivante). Testé en mode Play dans la vue détaillée (Soleil) : effets visibles, plus de coupure, étincelles au retournement, tout s'éteint à la fermeture. Pas testé : la révélation dans un booster.

- **10/12/2026** — **Bordure solaire intégrée au jeu (Supernova seulement)** : plasma qui coule dans le bord, filets dorés qui respirent, 4 étoiles qui scintillent aux coins, ajoutés sur la face avant filmée de `Card3DStudio` et pilotés par `SupernovaFX`. Textures déplacées de `Assets/Test3D/` vers `Assets/Card3D/`. Testé en mode Play (vue détaillée du Soleil : bordure visible, tout s'éteint à la fermeture). Visible seulement sur la carte 3D (vue détaillée, révélation dans le booster), pas sur les petites cartes 2D de la collection.
- **10/12/2026** — **Bordure solaire sur toutes les cartes Supernova** (demande de l'utilisateur : la collection montrait encore l'ancien bord) : les 7 objets sont passés dans le prefab `Card`, animés par `CardView` (code retiré de `SupernovaFX`) ; les copies posées à la main (carte filmée de Main, scène de test) sont supprimées. Testé en mode Play : seul le Soleil l'a dans la grille, elle s'anime, et la vue 3D l'a toujours.
- **10/12/2026** — **Ajout des 1000 cartes commencé** (arrêt à 16h30 demandé par l'utilisateur) : 1er lot = **catalogue de Messier (110 objets, set « Ciel profond »)**.
  - `Tools/CardData/fetch_messier.py` → `catalog_messier.json` : les 110 objets lus sur Wikidata (nom FR, type, constellation, distance, magnitude, photo Commons, nombre de langues Wikipédia = célébrité, de 45 à 118). 110/110 trouvés, tous avec photo. 6 sans nom français (ex. M3 → garder « M3 »). Distances en unités mélangées (pc, kpc, Mpc, années-lumière) : à convertir en années-lumière.
  - `Tools/CardData/check_licenses.py <catalogue>` : ajoute licence + auteur de chaque photo (API Commons). Résultat Messier : **43 domaine public/CC0, 34 CC BY, 34 CC BY-SA**.
  - ✔ **Décidé (10/12/2026) : le jeu ne sera pas publié → les licences et crédits des photos ne sont pas un problème.** Toutes les photos (domaine public, CC BY, CC BY-SA) peuvent être utilisées, sans crédit sur la carte. On garde quand même les infos de crédit dans les données (gratuit, utile si un jour ça change).
  - **Prochaines étapes** : `build_cards.py` doit lire les catalogues (stats auto : type, constellation, distance en a.-l. ; rareté selon les langues), écrire 110 phrases d'ambiance (pas copiées de Wikipédia), télécharger les photos, vérifier en planche-contact ; puis constellations, étoiles, exploration.
  - Recherche par nom dans la collection : code écrit dans `CollectionScreen` (`SetSearch`, champ `searchField`), **pas encore de champ dans la scène** (à faire).
- **10/12/2026** — **Préparation du jeu pour 1000 cartes (1re partie, arrêtée à 16h30 à la demande de l'utilisateur)** :
  - Photos : script éditeur `Assets/Editor/CardPhotoImporter.cs` → toute photo de `Resources/Cards/Photos` est importée en **1024 px max**, compressée, sans mipmaps (automatique pour les futures photos).
  - Mémoire : `Proc.Photo` ne garde plus que les **40 dernières photos** utilisées (`Resources.UnloadAsset` sur les plus anciennes).
  - **Un set par carte** : champ `"set"` dans `cards.json` (écrit par `build_cards.py`), `CardDef.set` / `setNumber` / `SetCount`, `CardDatabase.Sets` et `InSet(set)`. Le bas de la carte, la vue détaillée et les silhouettes affichent le numéro **dans le set** (ex. 04/30). `CardDef.Number` reste le numéro dans le grand album. `CardDatabase.SetName` supprimé.
  - **Collection** : bouton `Btn_Album` (scène, sous le titre, On Pressed → `CollectionScreen.NextSet`) qui passe du **grand album « TOUTES LES CARTES »** à chaque set, puis revient. Progression, barre et compteurs des filtres suivent l'album choisi. `Progress`, `ProgressBar`, `Filters` descendus de 90 px, grille raccourcie d'autant.
  - Testé : compilation sans erreur, photos ≤ 1024 px, sets lus (Soleil 1/30, Éris 30/30), bouton d'album en mode Play (TOUTES LES CARTES → SYSTÈME SOLAIRE → retour).
  - **Reste à faire** : recherche par nom, filtre par famille, tri ; vérifier la grille sur un vrai écran portrait (dans la Game view non portrait de l'éditeur, la 1re rangée de cartes dépasse en haut) ; scripts automatiques (catalogues → cartes, recherche de photos) ; raretés automatiques ; puis les cartes elles-mêmes.
- **10/12/2026** — Préparation de l'ajout de **1000 cartes** : liste de ce qui bloque dans le code écrite dans l'idée 2 (« 7 bis »). Nouvelle idée 5 notée : version alternative ultra-rare des cartes les plus rares.
- **10/12/2026** — **Nom du set et numéro de la carte lisibles** (ils étaient à moitié cachés sous le bord épais des cartes rares) : dans le prefab `Card`, `Set` et `Number` remontés à 28–50 px du bas (au-dessus du bord de 22), blancs à 90 % (avant 45 %) avec un contour noir (`Outline`). Testé en mode Play (Soleil en vue détaillée).
- **10/12/2026** — **Bug corrigé : coin carré de la photo visible sur les cartes pleine carte** (Nébuleuse/Supernova, ex. Terre en 3D) : `FullArtGroup` du prefab `Card` coupait la photo en rectangle (`RectMask2D` seulement). Ajout d'un `Mask` arrondi invisible sur `FullArtGroup` (même sprite `Rounded` découpé que `Inner`) → la photo suit les coins arrondis. Testé en mode Play (Terre en 3D penchée : coins propres).
- **10/12/2026** — **Optimisation** (demande de l'utilisateur : « que ça lag beaucoup moins ») : voir « Performances » plus haut. Mesuré au Profiler en mode Play (temps du jeu, hors éditeur) : accueil ~7,5 ms → ~0,7 ms par image (reconstruction UI 1,4 ms → ~0 ; attente GPU 3,9 ms → ~0) ; vue 3D < 3 ms ; booster ~1 ms en moyenne (un seul pic ~9 ms quand les 5 cartes apparaissent). Aucune allocation mémoire par image dans le jeu. Mémoire des textures 3D réduite (faces 2× plus légères, sans MSAA) et libérée au repos. Sauvegarde de l'utilisateur copiée avant le test du booster et remise après.
- **10/12/2026** — **Rotation au doigt de la carte 3D : sens horizontal inversé** (demande de l'utilisateur : glisser à droite la tournait à gauche). Plusieurs essais dans `Card3DDisplay.OnDrag` (et `Card3DTest`). Réglage actuel (pas encore confirmé par l'utilisateur à la souris) : `drag += (-delta.x, delta.y)` → **la carte regarde là où va le doigt** (glisser à droite = elle regarde à droite ; glisser vers le bas = elle regarde vers le bas).
- **10/12/2026** — **Bug corrigé : le halo passait devant la carte quand on la tourne** (la moitié qui part en arrière passait derrière le halo et les rayons). Correction : matériaux `FX_*` dessinés avant la carte (file 1990), déplacés de `Assets/Test3D/` vers `Assets/Card3D/`. 1er essai raté : la file réglée dans l'asset était remise à 3000 par URP au chargement → réglée au lancement dans `SupernovaFX.Awake`. Testé en mode Play (carte penchée en diagonale, et à moitié retournée à 60°) : plus rien devant.
- **10/12/2026** — **Bug corrigé : scripts manquants** sur `HomeScreen/Floater` (`Bob` : le booster de l'accueil ne flottait pas) et `World/SafeArea` (zone sûre des écrans à encoche inactive). Cause : `Spinner`, `Bob`, `SafeArea` et `TiltInput` étaient tous dans `Misc.cs`, et Unity n'accroche un composant que si le fichier porte le nom de la classe. Correction : `Misc.cs` renommé `Spinner.cs` (même GUID, les `Spinner` restent branchés) + `Bob.cs`, `SafeArea.cs`, `TiltInput.cs` ; composants rebranchés avec leurs réglages. Testé en mode Play : le booster flotte, plus d'avertissement. **Règle : une classe MonoBehaviour = un fichier du même nom.**

## À faire / points ouverts
- Enlever le bouton de test « +5 » (`Btn_Debug+5 (TEMPORAIRE)` dans HomeScreen, méthode `HomeScreen.AddDebugPacks`) avant une sortie.
- Idée 2 (en cours) : le test de 30 cartes marche. **Reste à faire : l'écran « Crédits photos »** (dans la scène Main, avec les crédits de `cards.json`). Ensuite : ajouter plus de cartes (sets, étape 1 du plan).
- Astronautes avec vrais noms/photos : vérifier le droit à l'image avant une sortie publique.

---

# Boîte à idées

Chaque idée : date, description, statut.
Statuts : 💡 à creuser · 📋 validée (à faire) · 🚧 en cours · ✅ faite · ❌ abandonnée

## Idées

### 1. Plus de cartes — 💡
*Ajoutée le 10/12/2026*
Rajouter encore plus de cartes au jeu.
- État actuel : 30 vraies cartes (système solaire). Les cartes inventées ont été supprimées le 10/12/2026.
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

### 5. Version alternative ultra-rare des cartes les plus rares — 💡
*Ajoutée le 10/12/2026*
Pour les cartes les plus rares, une **chance infime** de l'obtenir dans une **autre version** (ex. autre photo, autre style ou effet spécial).
- À définir : quelles raretés (Supernova seulement ? Nébuleuse aussi ?), la chance exacte, à quoi ressemble l'« autre version », si elle compte à part dans la collection.
- Existe déjà : la version **prismatique** (2 % de chance pour toutes les cartes, `RarityInfo.PrismaticChance`). La nouvelle version serait bien plus rare et réservée aux cartes les plus rares.
