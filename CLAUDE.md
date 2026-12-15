# Supernova TCG (ex-« Ciel Profond », dossier GambleGame) — notes pour Claude

> **Message pour Claude, à lire à chaque lancement.** Ce fichier est le mémo du projet : ce qui a déjà été fait, comment le jeu est organisé, et la boîte à idées.
> **Tiens-le à jour** : après chaque travail important, ajoute une ligne dans « Journal » et change le statut des idées concernées.
> L'utilisateur parle français : réponds en français, simplement.

## Le projet
- Jeu mobile (portrait 1080×1920) de **collection de cartes sur le thème de l'espace** : on ouvre des boosters de 5 cartes, on collectionne, on fabrique les cartes manquantes avec de la « poussière d'étoile ».
- **Unity 6.7 (6000.7.0f1)**, URP, Input System, UI uGUI (composant `Text` classique). Scène du jeu : `Assets/Scenes/Main.unity`.
- 5 raretés : Poussière, Lunaire, Stellaire, Nébuleuse, Supernova (60 / 25 / 10 / 4 / 1 %) + version « prismatique ». Système de pitié sur les boosters.
- **421 vraies cartes en 5 sets (albums)** : « Système solaire » (78 : Soleil, 8 planètes, 5 planètes naines, 35 lunes, 16 astéroïdes, 13 comètes), « Ciel profond » (les 110 objets de Messier), « Caldwell » (les 109 objets de Caldwell), « Exploration » (78 engins spatiaux), « Astronautes » (46). Toutes avec une vraie photo (NASA, ESA, Wikimedia Commons). Les anciennes cartes inventées ont été supprimées le 10/12/2026.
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
 │        ├─ HomeScreen        (titre, booster flottant, OUVRIR, COLLECTION, COMBAT, RÉGLAGES, BOOSTERS SPÉCIAUX, bouton +5 temporaire)
 │        ├─ CollectionScreen  (album, progression, filtres par rareté, recherche + TYPE + TRI, grille 3×3 paginée, flèches, MES CARTES, RETOUR)
 │        │    └─ CardDetail   (vue d'une carte en grand + bouton CRÉER)
 │        ├─ OpeningScreen     (Stage où apparaissent le booster et les cartes, textes, ENCORE / CONTINUER)
 │        ├─ SettingsScreen    (volumes, console de debug, fenêtre COMMANDES)
 │        ├─ SkyMapScreen      (carte du ciel : zone, < >, chemin de 10 LevelNode, RETOUR)
 │        ├─ TeamScreen        (adversaires, ton équipe (5 cases), synergies, CONSEILLÉE / RANGER, tes cartes par pages, COMBAT !)
 │        └─ BattleScreen      (Arena : 5 + 5 cases, manche, bannière, chiffres de dégâts, ×1/×2/×4, PASSER, ResultPanel)
 └─ FX             (flash blanc + particules, par-dessus tout)
```

### Comment ça marche
- **Écrans** : chaque écran hérite de `GameScreen` (dans `GameManager.cs`). `GameManager.Show<T>()` désactive l'ancien écran avec un fondu et active le nouveau. `OnShow()` remet l'écran à zéro à chaque affichage.
- **Boutons** : composant `JuicyButton` (prefab `Button`). L'action se règle dans l'Inspector, dans le champ **On Pressed** (UnityEvent), qui appelle une méthode publique de l'écran (ex. `HomeScreen.OpenPack`). Le champ `onClick` (code) sert seulement aux cases de la collection.
- **Prefabs** (`Assets/Prefabs`) : `Button`, `DustCounter`, `Card` (`CardView.Setup` y met les infos de la carte), `Pack` (`PackView`), `CollectionCell`.
- **Prefab Card** : photo dans le cadre (`ArtBorder/ArtWindow/Art`, entière grâce à un AspectRatioFitter) pour Poussière/Lunaire/Stellaire ; **pleine carte** (`FullArtGroup` : photo + ombre `Shade`) pour Nébuleuse/Supernova (`CardDef.FullArt`). Sous le nom : étiquette `RarityBadge` (famille · rareté, fond sombre + contour couleur de rareté), étoiles, 3 lignes de stats (`Stats/Stat1..3`, Label + Value), phrase. Cartes rares (Nébuleuse/Supernova, non prismatiques) : **bord métallique** `GoldFoil` (texture argentée `Resources/UI/MetalFoil.png` teintée de la couleur de la rareté (l'ancienne texture dorée `GoldFoil.png` n'est plus utilisée), reflets qui suivent l'inclinaison) et bord plus épais (`rareBorder` = 22, sinon `normalBorder` = 14, réglables dans l'Inspector de CardView). **Supernova (non prismatique) : bordure solaire** par-dessus, dans `Front` : `SolarPlasma` (feu qui coule, texture `Assets/Card3D/SolarPlasma.png`), filets dorés `OuterLine` / `InnerLine` (sprite `Assets/Card3D/RoundedLine.png`), étoiles `CornerStar1..4` ; allumée par `CardView.Setup`, animée par `CardView.AnimateSolarBorder` (partout : collection, booster, carte 3D).
- **Carte 3D (toutes les cartes depuis le 15/12/2026, `CardDef.Is3D` = vrai ; avant : Supernova seulement)** : `Card3DStudio` filme le prefab Card (recto/verso → `Assets/Card3D/CardFront/CardBack.renderTexture`), les colle sur le modèle 3D (`Card3D.asset`, tranche couleur de la rareté), et `ViewCamera` filme la carte dans `Card3DView.renderTexture`. `Card3DDisplay` (RawImage) affiche cette image : `AttachTo(carte2D, faceUp)` prend la place exacte de la carte 2D (la carte 2D cache son `flipper` mais reste là pour les animations), `Flip(durée, auMilieu, àLaFin)`, `Detach()` la remet en place. Glisser = tourner (`dragSpeed` 0,1), toucher = `onTap` ou retourner (`tapToFlip`). Utilisée par `OpeningScreen` (chaque carte du booster se retourne en 3D, toucher = continuer ; rangée, elle redevient une petite carte 2D) et `CardDetailPopup` (vue détaillée, toucher = retourner). **Toujours appeler `Detach()` avant de détruire la carte 2D** sur laquelle elle est accrochée.
- **Effets Supernova** (`Stage3D/SupernovaFX`, script `Assets/Scripts/UI/SupernovaFX.cs`) : couronne (`CoronaA/B`), `Halo`, braises (`Embers`) et étincelles du retournement (`FlipBurst`) **derrière la carte**, lumière qui tourne (`SweepLight`), tranche qui pulse (pas en prismatique). Matériaux additifs `Assets/Card3D/FX_Glow/FX_Rays/FX_Spark.mat`, mis en **file de rendu 1990** (avant la carte, 2000) par `SupernovaFX.Awake` : la carte recouvre toujours les effets, même quand elle tourne. ⚠ Ne pas régler la file dans l'asset : URP la remet à 3000 au chargement (matériau transparent). `Card3DStudio.Show/Hide` appelle `SupernovaFX.SetCard`, `Card3DDisplay.Flip` appelle `Card3DStudio.Burst`. Pour que la couronne ne soit pas coupée, la vue 3D est plus grande que la carte : `Card3DDisplay` 1400×1750 (texture `Card3DView` pareil, `ViewCamera` FOV 60,2) ; `raycastPadding` garde la zone tactile à 880×1100.
- **Photos** : `Proc.Photo(card)` charge la photo depuis Resources ; `Proc.Art(card)` renvoie la photo si elle existe, sinon l'illustration générée (de secours).
- **Images de l'interface** : PNG dans `Assets/Resources/UI` (Rounded, Circle, Glow, Sparkle, Rays, Shine, Ring, Holo, CardBack, PackArt, Crimp, BgGradient). `Proc.Rounded` etc. les chargent, et les génèrent par code si le fichier manque.
- **Brillance / bloom** : matériaux `Assets/Materials/UI_HDR_x*.mat` (couleur > blanc). `Proc.Hdr(x)` en crée à la volée pour les valeurs qui changent selon la rareté.
- **Animations** : `Tween` (système maison : `Tween.Scale / Move / Fade / Punch / Delay`). **Sons** : `Sfx`, tous fabriqués par code. **Effets** : `Juice` (Shake, Flash, Burst, BloomPulse, HitStop…).
- **Combat** : moteur dans `Assets/Scripts/Battle/`, écrans `SkyMapScreen` → `TeamScreen` → `BattleScreen` (voir le Journal du 15/12/2026). `BattleStats.For(carte, prismatique)` donne PV / Attaque / Vitesse = base × rareté × rôle (± 8 % selon la clé de la carte) ; rôle = grand type (`RoleOf`). `Battle.Run(équipeJoueur, équipeBot, graine)` joue tout le combat d'un coup et renvoie la liste des événements (`BattleEvent` : Buff, Attack, Hit, Dodge, Heal, KO, Power, Revive, Round, End ; combattants 0..4 = joueur, 5..9 = bot) que l'écran de combat animera. Même graine = même combat. Pouvoirs des Supernova : `Battle.Powers` (clé → nom, effet) + code dans `Battle.Sim`. **Tous les chiffres d'équilibrage sont en haut de `BattleStats` et de `Battle`.** Outil d'équilibrage : menu **Supernova TCG > Combat : équilibrage** (`Assets/Editor/BattleBalance.cs`, rapport dans `Temp/battle_balance.txt`). ⚠ Une nouvelle Supernova n'a pas de pouvoir tant qu'on ne l'ajoute pas dans `Battle.Powers` (le rapport le signale).
  - **Bots** (`BattleBots`) : `TeamFor(zone, niveau)` = 5 cartes de l'album de la zone, toujours les mêmes pour un niveau (graine fixe) ; difficulté en « points » (1 point = une carte monte d'une rareté, 0 à 20) : `ZoneStart` / `ZoneEnd` (courbe qui monte vite puis lentement, plafond 18), boss = une Supernova de l'album + 1 point. `Arrange` range une équipe (Gardien devant, Pouponnière derrière). `BestTeam` = équipe conseillée (essaie toutes les équipes de 5 parmi les 10 meilleures cartes, synergies comprises). `OwnedCards` = cartes du joueur.
  - **Carte du ciel** (`SkyMap`) : une zone par album (ordre des albums), 10 niveaux, le 10e = boss. `LevelUnlocked`, `ZoneUnlocked`, `Cleared`. `Win(zone, niveau)` enregistre et donne les récompenses (`BattleReward`) : poussière (10 + 2 × difficulté, ×3 au 1er passage) ; 1er passage des niveaux 3, 6, 9 : un booster ; 1er passage du boss : titre (`SkyMap.Title`) + booster de l'album + booster rare. `Lose()` compte les défaites.
  - **Sauvegarde** : `SaveData.zones` (progression par nom d'album), `titles`, `specialPacks` (boosters spéciaux en réserve), `battlesWon/Lost`. Les anciennes sauvegardes se chargent (listes vides).
  - **Boosters spéciaux** (`Booster`) : `Open(album, rare)` ; `OpenSpecial(i)` ouvre le n° i de la réserve ; textes `"album:<SET>"` / `"rare"` (`SpecialAlbum`, `SpecialRare`, `SpecialName`).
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
- **10/12/2026** — **Passage à Unity 6.7 (6000.7.0f1)** (avant 6000.3.9f1 ; paquets mis à jour par Unity, dont Input System 1.18 → 6.7, URP 17.3 → 17.7). Vérifié : compilation sans erreur, scène Main et prefabs sans script manquant, matériaux OK, photos toujours en 1024 px. Seul changement de code : `CardView.card` passé de `[HideInInspector]` à `[System.NonSerialized]` (nouvel avertissement UAC1001 de Unity 6.7). Testé en mode Play : accueil, ouverture complète d'un booster, récapitulatif, collection (album, pages), vue détaillée 3D du Soleil avec la couronne. L'erreur « PlayerLoop called recursively » vient de l'outil de capture d'écran de Unity MCP, pas du jeu. Pas de sauvegarde avant le test, donc celle du test a été effacée.
- **10/12/2026** — **110 cartes Messier ajoutées (set « CIEL PROFOND », 140 cartes en tout)** :
  - Photos : `Tools/CardData/download_messier.py`, devenu `download_photos.py messier` (relançable) → `Resources/Cards/Photos/messier_mN.jpg|png` + `credits_messier.json`. Téléchargées d'abord dans `Tools/CardData/_download/` (ignoré par git) puis déplacées à la fin : **Unity se fermait** quand il importait des photos à moitié écrites directement dans `Assets`. Wikimedia renvoie **429 (trop de demandes, blocage de 10 min)** si on demande une largeur non standard : demander **1280 px** (taille standard), Unity réduit à 1024.
  - `build_cards.py` lit `catalog_messier.json` : nom français (+ surnoms dans `NAMES`), famille selon le type (`FAMILY` pour les exceptions), stats Catalogue (seulement si l'objet a un nom) / Constellation / Distance en a.-l. (`DIST_FIX` corrige M95 et M104, faux dans Wikidata). Phrases d'ambiance écrites par Claude dans `flavor_messier.json`. Rareté = objets nommés d'abord, puis nombre de langues Wikipédia : 2 Supernova (Pléiades, Andromède), 6 Nébuleuse (dont M87 forcée dans `RARITY_FIX`), 11 Stellaire, 27 Lunaire, 64 Poussière. Clés `messier:m1` … `messier:m110`.
  - Prefab `Card` : `Set` et `Number` rapprochés du centre (marge 58 au lieu de 34) car l'étoile du coin de la bordure solaire cachait « 31/110 ».
  - Testé en mode Play : 140 cartes, 2 albums, collection Ciel profond, Andromède en 3D, 400 boosters tirés (78 % de Messier, les 140 cartes sortent). Sauvegarde de test effacée.
  - **Les 110 photos sont dans le jeu** : 7 récupérées au 2e passage du script, et 11 bloquées par Wikimedia (M55, 58, 61, 64, 65, 66, 74, 93, 94, 98, 99) téléchargées à la main par l'utilisateur, puis rangées par le script (il ne retélécharge pas une photo déjà présente dans `_download`). Vérifié dans Unity : 110 photos lues, aucune au-dessus de 1024 px, aucune carte sans photo.
  - **Reste** : planche-contact des photos ; 4 photos très petites (M40 150 px, M73 192 px, M93 300 px, M103 314 px), à remplacer si elles sont floues sur la carte ; M61 et M74 sont des images infrarouges (Spitzer), aux couleurs inhabituelles. Phrases d'ambiance à relire par l'utilisateur.
- **10/12/2026** — **78 cartes « EXPLORATION » ajoutées (218 cartes en tout, 3 albums)** : satellites, missions habitées, vaisseaux, stations, fusées, télescopes, sondes, rovers (pas encore d'astronautes : 2e lot à faire, voir droit à l'image).
  - `Tools/CardData/fetch_exploration.py` : liste choisie à la main (`ITEMS` : clé `explo:…`, titre Wikipédia anglais, famille) → Wikidata (API `wbgetentities`) → `catalog_exploration.json`. `PHOTO_FIX` remplace les mauvaises photos de Wikidata (dessin pour R-7, timbre pour Venera 7, Gagarine 176 px pour Vostok 1, WebP pour Chandrayaan-3 : **Unity ne lit pas le WebP**). Herschel : image de nébuleuse prise par Herschel (pas de bonne photo du télescope). Saliout 1 : timbre soviétique gardé (rien de mieux). Voyager 1 et 2 ont la même image ; Apollo 8/11/13 = portraits des équipages.
  - `download_messier.py` est devenu **`download_photos.py <nom>`** (lit `catalog_<nom>.json`, écrit `credits_<nom>.json`), 8 s entre deux photos (~20 photos en 2 min = blocage 429 de Wikimedia). Bug corrigé : un JPEG qui finit par un retour à la ligne était pris pour une photo coupée et retéléchargé sans fin.
  - `build_cards.py` : fonctions communes `load`, `rarities`, `photo_credit` ; section Exploration avec `EXPLO_NAMES` (noms courts), `AGENCY` (agence écrite à la main, l'opérateur de Wikidata étant trop irrégulier), `YEAR_FIX` (dates absentes). Stats : Lancement (ou 1er vol pour les fusées), Agence, Masse. Rareté par nombre de langues Wikipédia : 3 Supernova (ISS, Hubble, Apollo 11), 5 Nébuleuse, 8 Stellaire, 20 Lunaire, 42 Poussière. Phrases dans `flavor_exploration.json`.
  - Testé en mode Play : 218 cartes, 3 albums, aucune carte sans photo, ISS en 3D, 600 boosters tirés (36 % d'Exploration, les 218 cartes sortent). Sauvegarde de l'utilisateur copiée avant et remise après.
- **10/12/2026** — **Prismatique plus rare** (demande de l'utilisateur) : `RarityInfo.PrismaticChance` 2 % → **0,5 % par carte** (environ 1 booster sur 40).
- **10/12/2026** — **Collection « Système solaire » complétée : 48 cartes ajoutées (78 dans le set, 266 en tout)** : 19 lunes (Hypérion, Téthys, Dioné, Pan, Obéron, Dimorphos…), 16 astéroïdes (Vesta, Bénou, Ryugu, Arrokoth…), 13 comètes (Halley, Hale-Bopp, Tchouri, Shoemaker-Levy 9, 2I/Borisov…). Clés `moon:…`, `asteroid:…`, `comet:…`. Rangées juste après les 30 premières (numéros 31 à 78 du set, les 30 premières gardent leur numéro).
  - `fetch_exploration.py` : le code est devenu une fonction `fetch(items, photo_fix, out)`, réutilisée par **`fetch_solar.py`** (liste `ITEMS` + `PHOTO_FIX`) → `catalog_solar.json`. La date prend aussi la date de découverte (P575).
  - `build_cards.py` : table `SOLAR2` (nom, rareté, stats, phrase écrits à la main, comme les 30 premières). **Rareté choisie à la main** (le nombre de langues Wikipédia mettait Pallas, floue, en Nébuleuse) : Supernova = comète de Halley ; Nébuleuse = Hale-Bopp, Tchouri ; 5 Stellaire, 12 Lunaire, 28 Poussière.
  - Photos : `download_photos.py solar` (un blocage 429 de Wikimedia au milieu : arrêt, relance 11 min plus tard). Planche-contact faite : 10 photos remplacées dans `PHOTO_FIX` (trop petites, GIF, radar, texte écrit dessus, montage). Restent petites ou floues faute de mieux : Pallas, Hygie (images de télescope au sol), Šteins, Borrelly.
  - Testé en mode Play : 266 cartes, aucune sans photo, album 78/78, comète de Halley en 3D, 800 boosters tirés (30 % de Système solaire, les 266 cartes sortent). Sauvegarde de l'utilisateur copiée avant et remise après.

- **10/12/2026** — **46 astronautes ajoutés (312 cartes en tout)**, d'abord dans le set « EXPLORATION », puis **dans leur propre set « ASTRONAUTES »** (demande de l'utilisateur ; `ASTRO_SET` dans `build_cards.py`, numéros 1 à 46 ; Exploration revient à 78 ; testé : 4 albums, Gagarine 1/46, ISS 19/78) : pionniers (Gagarine, Titov, Terechkova, Leonov…), Apollo (Armstrong, Aldrin, Collins, Cernan…), navette et ISS (Sally Ride, Chrétien, Haigneré, Pesquet, Cristoforetti, Hadfield…), touristes et privés (Tito, Isaacman). Clés `astronaut:…`. Famille : Astronaute, Cosmonaute, Spationaute, Taïkonaute, Touriste spatial, Astronaute privé.
  - **`fetch_astronauts.py`** (utilise `fetch()` de `fetch_exploration.py`, qui lit maintenant aussi le temps passé dans l'espace, P2873) → `catalog_astronauts.json`. `PHOTO_FIX` : Titov (photo de 1961), McCandless (sa sortie avec le fauteuil à réaction), Terechkova (photo de 1963 au lieu d'une photo récente au parlement russe).
  - `build_cards.py` : table `ASTRO` (nom, pays, année du 1er vol, phrase, écrits à la main) ; stats Pays / 1er vol / Dans l'espace (Wikidata en minutes → « 1 h 48 », « 25 h 18 » sous 2 jours, sinon « 679 jours » ; `TIME_FIX` pour Whitson et Isaacman, pas à jour dans Wikidata). Rareté par nombre de langues Wikipédia : 2 Supernova (Gagarine, Armstrong), 2 Nébuleuse (Terechkova, Aldrin), 5 Stellaire + Pesquet forcé en Stellaire (`ASTRO_RARITY_FIX`, très connu en France), 11 Lunaire, le reste Poussière.
  - Photos : `download_photos.py astronauts`, 46/46 sans blocage. Planche-contact faite : presque tous en portrait officiel en combinaison. Restent moyennes faute de mieux : Savitskaïa (âgée, 2018), Haigneré (dans un salon, 2014), Yang Liwei (en chemise).
  - Testé en mode Play : 312 cartes, aucune sans photo, Gagarine en 3D, noms longs réduits automatiquement (« Samantha Cristoforetti », Best Fit), 1000 boosters tirés (13 % d'astronautes, les 312 cartes sortent). Sauvegarde de l'utilisateur copiée avant et remise après.

- **10/12/2026** — **109 cartes « CALDWELL » ajoutées (421 cartes en tout, 5 albums)** : le catalogue de Caldwell (la suite de Messier, beaucoup d'objets du ciel du Sud), dans son propre album, rangé après Ciel profond. Clés `caldwell:c1` … `caldwell:c109`.
  - `fetch_messier.py` sert maintenant aux deux catalogues : `python -I Tools/CardData/fetch_messier.py caldwell` → `catalog_caldwell.json` (table `CATALOGS` ; un élément Wikidata qui porte deux numéros, ex. toute la nébuleuse du Voile pour C33 et C34, est ignoré). `PHOTO_FIX` : 14 photos remplacées après la planche-contact (presque noires, texte écrit dessus, image en rayons X).
  - `build_cards.py`, section Caldwell : `C_NAMES` (noms français et surnoms écrits à la main), `C_CODE` (NGC/IC pour les objets sans nom), `C_FAMILY` (types de Wikidata faux ou absents), `C_DIST` (distances absentes), `C_RARITY_FIX`. `m_family` et `m_distance` prennent ces tables en paramètre. Stats : Catalogue (Caldwell N) / Constellation / Distance. Phrases dans `flavor_caldwell.json`. Rareté : Supernova = Nébuleuse de la Carène, Nébuleuse de l'Hélice ; Nébuleuse = Œil de Chat, Centaurus A, Omega du Centaure, Rosette, Tarentule (choisies à la main) ; puis 11 Stellaire, 27 Lunaire par célébrité (objets nommés d'abord), 64 Poussière.
  - **Photos** (`download_photos.py`) : Wikimedia sert les photos de 1280 px ou moins en **original**, et bloque les originaux beaucoup plus vite (429, 10 min) que les miniatures. Nouveau : `download_photos.py caldwell grandes` (seulement les grandes, rapide), puis un passage normal pour les petites, avec 1 min entre deux petites et 5 min d'attente après un refus. Résultat : 109/109 sans blocage.
  - Testé en mode Play : 421 cartes, aucune sans photo, aucune au-dessus de 1024 px, 5 albums, Carène en 3D (92/109), 1000 boosters tirés (26 % de Caldwell, les 421 cartes sortent). Sauvegarde de l'utilisateur copiée avant et remise après.
  - Restent moyennes : beaucoup d'amas ouverts (juste des étoiles sur fond noir, c'est leur aspect réel) ; C108 (NGC 4372) presque noire ; C53 (Galaxie du Fuseau) avec un encadré en rayons X dans un coin.

- **15/12/2026** — **Collection plus pratique** (421 cartes = 47 pages) : nouvelle rangée sous les filtres de rareté, dans la scène :
  - `SearchField` (InputField, On Value Changed → `CollectionScreen.SetSearch`) : cherche dans le nom **et le numéro de catalogue** (`CardDef.searchText` : « m31 », « C14 », « Caldwell 14 »), sans tenir compte des accents ni des majuscules.
  - `Btn_Type` (→ `NextKind`) : 7 grands types qui regroupent les ~50 familles (`CardDatabase.Kinds`, `KindOf`, champ `CardDef.kind`) : planètes et lunes (48), petits corps (30), galaxies (75), nébuleuses (41), amas d'étoiles (103), engins spatiaux (78), astronautes (46). Ne propose que les types utiles dans l'album choisi.
  - `Btn_Tri` (→ `NextSort`) : numéro, rareté (les plus rares d'abord), nom (A→Z).
  - Bouton doré = filtre ou tri actif. Tout se remet à zéro en ouvrant la collection.
  - Haut de l'écran remonté (titre, album, progression, filtres) pour faire de la place ; la grille ne perd que 45 px.
  - **Bug corrigé : la grille dépassait en haut et en bas** : sa taille était calculée avant que `SafeArea` règle l'écran. `CollectionScreen.FitGrid` la recalcule quand la zone change (`LateUpdate`).
  - **Bug corrigé : `SafeArea`** envoyait toute l'interface hors de l'écran dans l'éditeur (`Screen.safeArea` 1080×2160 pour une Game view de 321×531) : zone bornée à l'écran, recalculée aussi quand l'écran change de taille.
  - Testé en mode Play (types, tris, recherche, album Astronautes, captures). Sauvegarde de l'utilisateur copiée avant et remise après.

- **15/12/2026** — **Constellations (88 cartes, set « CONSTELLATIONS », rangé après Système solaire)** : **fini et dans le jeu (509 cartes, 6 albums)**. Style choisi par l'utilisateur : les photos de Wikidata **telles quelles** (vrai ciel nocturne, lignes de la constellation et nom latin écrits dessus, presque toutes de la même série, CC BY-SA, ~435×640 px). `fetch_constellations.py` (88 abréviations officielles → clé `constellation:ori` ; le Cancer n'est que « constellation du zodiaque » dans Wikidata, d'où les 2 types dans la requête ; `PHOTO_FIX` : Cancer, Cygne). `build_cards.py` : `C_STAR` (étoile la plus brillante, écrite à la main), surface + rang, origine (Wikidata, `C_ORIGIN_FIX`), famille « Constellation » / « Constellation du zodiaque », rareté 2 / 4 / 9 choisies à la main + 22 Lunaire par célébrité ; cartes rangées par nom français ; `SET_ORDER` range les albums (les numéros du grand album ont changé, pas la sauvegarde). Nouveau type « CONSTELLATIONS » dans le filtre de la collection. Phrases dans `flavor_constellations.json`.
  - Photos : `download_photos.py constellations` (toutes petites, donc passage lent : 1 min entre deux photos), 88/88 sans blocage en ~1 h 15. Planche-contact : style uniforme, tout est lisible. 22 photos sont en largeur (dont Croix du Sud et Scorpion, en pleine carte : recadrées). Serpent : la photo ne montre que la queue (« Serpens Cauda »).
  - Testé en mode Play : album 88/88, Croix du Sud en pleine carte, Orion en 3D (couronne + bordure solaire), 1000 boosters tirés (17 % de constellations, les 88 sortent). Sauvegarde de l'utilisateur copiée avant et remise après.
- **15/12/2026** — « million » au singulier sous 2 (`m_distance` : « 1,6 million d'a.-l. »).
- **15/12/2026** — **Combat (idée 4) : règles décidées avec l'utilisateur, puis moteur écrit** (voir « Comment ça marche » et l'idée 4). Équilibrage par simulation (~8 000 combats) : en équipes mélangées, chaque rôle gagne 45–51 % ; une rareté au-dessus gagne ~80 % ; chaque Supernova (+ 4 Stellaire) bat une équipe avec une Nébuleuse 62–87 % du temps ; 9 manches en moyenne ; avec le Gardien devant, la même équipe gagne à tous les coups (l'ordre compte). Pas encore d'écran.

- **15/12/2026** — **Combat, 2e partie : bots, carte du ciel, récompenses, boosters spéciaux** (toujours sans écran ; voir « Comment ça marche »). Synergies réduites (même type +20 % max, même album +15 % max) : les bots d'un seul album les cumulaient (+55 %) et battaient même 5 Supernova. Difficulté réglée par simulation (joueur moyen sur 10 collections après k boosters, équipe conseillée) : zone 1 commencée vers 10 boosters, son boss battu ~7 fois sur 10 vers 50 ; zones 2 à 4 entre 25 et 100 ; Exploration et Astronautes = fin de jeu (~1 victoire sur 2 avec 100 à 400 boosters). Testé sur une sauvegarde de test : 10 niveaux, récompenses, titre, déblocage de la zone suivante, booster d'album (5 cartes du Système solaire), booster rare (50/50 avec une Nébuleuse ou mieux), ancienne sauvegarde chargée sans erreur. Sauvegarde de l'utilisateur copiée avant et remise après.

- **15/12/2026** — **TEST « Hyper Supernova » (look seulement, pas encore dans le jeu)** : nouvelle scène `Assets/Scenes/TestHyper.unity` (copie de `Test3DCard`, pas dans les Build Settings), Soleil affiché. Objet `HyperFX (TEST)` (script `Assets/Test3D/HyperTest.cs`) qui passe par-dessus la Supernova normale (`Card3DTest` + `SupernovaFX`) :
  - feu **bleu-blanc** : bordure solaire (texture `Assets/Test3D/HyperPlasma.png`, fabriquée à partir de `SolarPlasma.png`), filets, étoiles des coins et de rareté, cadre, contour de l'étiquette (« HYPER SUPERNOVA »), couronne et halo, tranche qui pulse plus fort, lumière qui tourne, braises (2,5× plus nombreuses) et étincelles ;
  - **couronne 25 % plus grande**, **anneau en orbite** (`Ring`, matériau `FX_HyperRing.mat`, passe devant puis derrière la carte), **éclairs** qui jaillissent du bord (`Bolt1..6`, LineRenderer, `FX_HyperBolt.mat`) ;
  - **photo animée** : shader UI `Assets/Test3D/HyperHeat.shader` (ondulation de chaleur, reflet bleu-blanc qui passe, petits scintillements), matériau `HyperHeat.mat` posé sur `FullArt` ;
  - **révélation directe** (touche E, avant R) : carte de dos qui se charge (tremblement qui monte, éclairs plus rapides, couronne qui gonfle, lueur), puis flash bleu-blanc, gros tremblement, retournement avec 250 étincelles, texte « HYPER SUPERNOVA ! » (`HyperRevealUI (TEST)`). **Pas encore de son** (à créer dans `Sfx`).
  - Touches : R = transformation, E = révélation directe, H = Hyper oui / non (comparer avec la Supernova normale), ← / → = les 15 Supernova. Caméra reculée (z = -15,5) pour voir la couronne et l'anneau.
  - **Dos Hyper** (demande de l'utilisateur) : bord de plasma bleu (`HyperPlasma (TEST)`, motif du dos réduit à 22 px du bord), emblème et lueur bleu-blanc, et **fissures de lumière** qui partent de l'emblème (`HyperCracks (TEST)` : texture de données `Assets/Test3D/HyperCracks.png` fabriquée en Python (R = trait, G = lueur, B = distance au centre), shader additif `HyperCracks.shader`, `_Progress` = avancée). Au repos, de petites fissures grésillent autour de l'emblème ; pendant la charge de la révélation, elles s'étendent jusqu'aux bords et brillent de plus en plus, puis la carte se retourne. Ces deux objets sont ajoutés dans la carte filmée `Card (Back)` de la scène de test (pas dans le prefab). ⚠ Le `_Progress` est réglé sur `materialForRendering` (la copie faite par le `Mask` du dos), pas sur le matériau lui-même.
  - **Transformation (idée de l'utilisateur, touche R)** : la carte sort d'abord comme une **Supernova normale** (dos normal, orange), reste calme ~2 s (`calmTime`), puis **anomalie** ~2,4 s (`anomalyTime`) : le bleu gagne la couronne, le halo, la tranche, les filets et la bordure (`HyperPlasmaFront (TEST)` : plasma bleu posé sur l'orange dans `Card (Front)`, sa transparence suit le mélange), des éclairs apparaissent, ça tremble de plus en plus, l'écran blanchit, et la carte clignote entre orange et bleu (`glitchChance`). Puis **explosion** : flash, la carte fait un tour complet sur elle-même (`Card3DTest.Spin`), tout passe en Hyper sous le flash, l'anneau apparaît en rebondissant, texte « HYPER SUPERNOVA ! ». L'ancienne révélation (dos fissuré) est sur la touche E.
  - Technique : `HyperTest.blend` (0 = Supernova, 1 = Hyper) mélange les couleurs posées par `SupernovaFX` / `CardView` avec les couleurs Hyper dans `LateUpdate` ; `SetLook(bool)` fait les changements « tout ou rien » (photo, couleurs fixes, dos, braises). Emblème du dos : pas de matériau HDR (le bloom faisait apparaître le fond carré du sprite `Sparkle`).
  - `Card3DTest` : `ShowCard`, `Flip` rendus publics, `FaceUp` et `Spin(tours)` ajoutés. Tous les réglages (couleurs, tailles, vitesses) sont dans l'Inspector de `HyperTest`.
  - Testé en mode Play : Soleil et Andromède en Hyper, retour à la normale avec H, révélation, texte. **À valider par l'utilisateur** avant de l'intégrer au jeu. Pour tout enlever : supprimer la scène et les fichiers `Hyper*` / `FX_Hyper*` de `Assets/Test3D`. À décider : montrer le dos Hyper avant le retournement donne un indice (le jeu teinte déjà le dos de la couleur de la rareté juste avant de retourner).

- **15/12/2026** — **Hyper Supernova intégrée au jeu** (idée 5) :
  - **Tirage** : `RarityInfo.HyperChance` = 1 Supernova sur 50 (jamais prismatique en même temps), doublon ×5 de poussière (`HyperDustMultiplier`), ne se fabrique pas. `Pull.hyper`. Test : `Booster.ForceHyper = true` → la dernière carte du prochain booster est une Hyper.
  - **Sauvegarde** : `SaveData.hyperCounts` (rangé par clé comme `prismCounts`, les anciennes sauvegardes se chargent) ; `Save.Owned` compte les Hyper ; `Save.OwnsHyper`, `Save.UniqueHyper`.
  - **Look** (prefab `Card`) : `CardView.Setup(carte, prisme, face, hyper)` / `SetHyper(bool)` ; nouveaux objets `Front/HyperPlasma` (plasma bleu posé sur l'orange, transparence = `CardView.hyperBlend`), `Back/HyperBackPlasma`, `Back/HyperCracks` (fissures) ; photo qui ondule (matériau `HyperHeat`) ; cadre, étoiles, étiquette « HYPER SUPERNOVA » bleu-blanc (`RarityInfo.HyperColor`). Fichiers déplacés de `Assets/Test3D/` vers **`Assets/Card3D/Hyper/`** (textures, shaders, matériaux ; la scène de test marche toujours).
  - **3D** : `SupernovaFX.SetCard(carte, prisme, hyper)` : couronne/halo/tranche/lumière bleu-blanc, couronne ×1,25, braises ×2,5, **anneau** (`SupernovaFX/HyperRing`, file 3000 : passe devant et derrière la carte) et **éclairs** (`SupernovaFX/HyperBolts/Bolt1..6`). `hyperBlend`, `charge`, `ringGrow` pour la transformation. `Card3DStudio.Show(c, prism, hyper)`, `SetHyperBlend`, `BecomeHyper`, `SetRingGrow` ; `Card3DDisplay.Spin`, `Studio`.
  - **Booster** (`OpeningScreen.HyperTransformation`) : la carte sort comme une Supernova normale (étiquette « SUPERNOVA »), calme 2 s, anomalie 2,4 s (le bleu gagne, éclairs, tremblement, clignotement), explosion (flash, tour complet, tout passe en Hyper, anneau qui rebondit, `Sfx.Hyper`), puis « HYPER SUPERNOVA ! » et, à la 1re, « NOUVEL ALBUM DÉCOUVERT : HYPER ! ». Durées réglables dans l'Inspector d'`OpeningScreen`.
  - **Collection** : ~~album secret à part~~ → **bouton « HYPER » dans la rangée des filtres de rareté** (`Filters/Filter_Hyper`, `SetFilter(5)`, demande de l'utilisateur le 15/12/2026) : caché tant qu'on n'a aucune Hyper, puis les 7 boutons se resserrent (`chipSpacingWithHyper`, `chipWidthWithHyper`). Montre les Supernova de l'album choisi en version Hyper (silhouettes pour les manquantes), compteur « n/15 ». Partout dans la collection, une carte s'affiche dans **sa meilleure version** (la Hyper si on l'a), avec une étiquette **« HYPER »** (`CollectionCell.hyperBadge`, prefab `CollectionCell`) sauf dans le filtre HYPER (décidé avec l'utilisateur : on garde le bouton HYPER à part pour son compteur n/15). La vue détaillée montre aussi la Hyper si on l'a, et le nombre d'exemplaires de chaque version. Vue détaillée : version Hyper en 3D, « Exemplaires Hyper : n », pas de bouton CRÉER. 1re Hyper : « COLLECTION HYPER DÉBLOQUÉE ! ».
  - **Dos** : fissures de lumière sur **tout le dos** (demande de l'utilisateur ; texture `HyperCracks.png` refaite, script `Tools/CardData/make_hyper_cracks.py`) avec des éclairs qui courent de l'emblème vers les bords (`_Pulse`, `_PulseSpeed` du shader `HyperCracks`, matériau à `_Progress` = 1,05).
  - **Combat** : `BattleStats.HyperBonus` = +30 % PV et attaque ; `TeamCard.hyper` ; `Fighter.P(normal, hyper)` = pouvoir renforcé (Soleil 2× plus fort, Halley revient à 100 %, Lune ralentit plus, Pléiades, Orion, Andromède, Apollo 11, Hubble, Carène, Œil de Chat, Terre, Gagarine, Armstrong, ISS, Grande Ourse). Équipe avec le Soleil Hyper : gagne 100 % contre la même équipe avec un Soleil normal. `BattleBots.OwnedCards` prend la version Hyper si on l'a.
  - Testé en mode Play dans Main : booster forcé (Gagarine Hyper), les 3 étapes de la transformation, récapitulatif, album HYPER (1/15), vue détaillée 3D Hyper (anneau, éclairs, couronne bleue). Sauvegarde de l'utilisateur copiée avant (`Temp/SaveBackup/`) et remise après.

- **15/12/2026** — **Écran Réglages + console de debug** (idée 6) : bouton `Btn_REGLAGES` de l'accueil (l'ancien bouton SON, → `HomeScreen.ShowSettings`) ; écran `SettingsScreen` dans la scène (`Screens/SettingsScreen`) : curseur **musique** (enregistré dans `Sfx.MusicVolume`, mais **il n'y a pas encore de musique**), curseur **effets sonores** (`Sfx.Volume` / `Sfx.SetVolume`, appliqué à chaque son ; remplace l'ancien MUET), **console** (champ `CommandField`, Entrée ou bouton OK → `DebugCommands.Run`, réponses dans `OutputPanel/Output`, 16 lignes). Commandes : `/aide`, `/give hyper [carte]`, `/give <clé ou nom> [prism|hyper]`, `/give all`, `/pack hyper|prism|supernova|nebuleuse|stellaire|lunaire` (`Booster.ForceHyper / ForcePrism / ForceRarity`), `/packs n`, `/dust n`, `/win <zone> <niveau>`, `/reset oui`. Testé en mode Play (toutes les commandes, captures). Sauvegarde de l'utilisateur copiée avant et remise après. **Bouton COMMANDES** (à droite de « CONSOLE DE DEBUG », demande de l'utilisateur) : ouvre `HelpPanel` (fenêtre « COMMANDES » avec les 10 commandes et leur explication, lignes créées à partir de `HelpPanel/Window/List/RowTemplate`) ; toucher une commande l'écrit dans la console (curseur à la fin, il reste à compléter ou appuyer sur OK) ; FERMER ou toucher le fond ferme. La liste vient de `DebugCommands.Entries` (même texte pour `/aide`) : **pour une nouvelle commande, ajouter une ligne dans `Entries`**. ⚠ Modifier un bouton venu du prefab `Button` dans la scène : passer par `SerializedObject` (sinon Unity remet l'ancienne valeur, ex. le texte « SON »).

- **15/12/2026** — **Écrans de combat (idée 4)** : on peut jouer contre les bots.
  - **Accueil** : bouton **COMBAT** (sous COLLECTION ; OUVRIR et le minuteur remontés). **Verrouillé tant qu'on n'a pas 50 cartes différentes** (demande de l'utilisateur : `SkyMap.CardsToUnlock` = 50, `SkyMap.Unlocked`) : bouton gris « COMBAT 10/50 cartes », qui frétille, et le minuteur affiche la raison 3 s. Bouton **BOOSTERS SPÉCIAUX xN** (en haut, caché s'il n'y en a pas) → `HomeScreen.OpenSpecial` → `OpeningScreen.pendingSpecial` = n° du booster spécial à ouvrir.
  - **Carte du ciel** (`SkyMapScreen`) : nom de la zone, < > pour changer de zone, niveaux battus / 10, titre du boss (doré si gagné), « Zone verrouillée ». Chemin de 10 `LevelNode` (prefab `Assets/Prefabs/LevelNode.prefab` : gris + cadenas = verrouillé, violet qui pulse = à jouer, doré + étoile = battu, boss = photo de la Supernova dans un rond). Les niveaux sont placés **en proportion de la hauteur** (ancres) : le chemin s'adapte à l'écran.
  - **Préparation** (`TeamScreen`) : les 5 adversaires, ton équipe (5 cases, la carte de gauche est devant ; toucher une case retire la carte), synergies en texte (même calcul que `Battle`), **ÉQUIPE CONSEILLÉE** (`BattleBots.BestTeam`), **RANGER** (`BattleBots.Arrange`), tes cartes (les plus fortes d'abord, 8 par page, prefab `TeamPickCell` : rôle, PV, ATQ, étiquette « ÉQUIPE »), **COMBAT !**. La dernière équipe est **enregistrée** (`SaveData.team`, clés des cartes ; la 1re fois = équipe conseillée). La liste rapetisse si l'écran est court.
  - **Combat** (`BattleScreen`) : `Battle.Run` (graine au hasard) puis rejoue les événements : la carte qui attaque fonce sur sa cible, dégâts en rouge, soins en vert, « ESQUIVE », « K.O. » (carte grisée), « RETOUR ! » (Halley), bannière au centre pour les synergies et les pouvoirs des Supernova (nom de la carte + pouvoir), « MANCHE n ». Prefab `FighterView` (carte + barre de PV + rôle). Vitesse **×1 / ×2 / ×4** (gardée), **PASSER** (montre l'état final). Fin : **VICTOIRE !** avec les récompenses de `SkyMap.Win` (poussière, ×3 au 1er passage, boosters, boosters spéciaux, titre, nouvelle zone) ou **DÉFAITE** (conseils) ; REJOUER (même niveau) / CONTINUER (carte du ciel).
  - Testé en mode Play : verrou à 10 cartes, carte du ciel, préparation (équipe conseillée, synergies), combat animé (bannières, pouvoir d'Armstrong, attaques, dégâts), PASSER, victoire et récompense, niveaux battus et boss (la Terre), booster spécial d'album ouvert depuis l'accueil (5 cartes du Système solaire). Sauvegarde de l'utilisateur copiée avant (`Temp/SaveBackup/save_before_battle_test.json`) et remise après.
  - Pas encore testé à la main : toucher les cartes pour composer l'équipe, changer de page, la vitesse ×4 jusqu'au bout, une défaite. Pas de son propre au combat (sons existants réutilisés). Pas encore de limite de combats par jour, ni d'endroit où voir ses titres (à part sur la carte du ciel).

- **15/12/2026** — **Case « CHEAT MODE » dans les Réglages** (demande de l'utilisateur) : `SettingsScreen/CheatToggle` (Toggle → `SettingsScreen.SetCheatMode`), enregistrée à part dans PlayerPrefs (`cheat_mode`, comme les volumes, pas dans la partie ; décochée par défaut). Cochée, l'accueil montre **+5** (`Btn_Cheat+5`, l'ancien bouton temporaire) et **+2 SPÉ** (`Btn_Cheat+SPE` → `HomeScreen.AddDebugSpecialPacks` : un booster d'album au hasard + un booster rare) sur une 2e ligne sous RÉGLAGES (`HomeScreen.cheatButtons`). Bloc console descendu de 80 px. Testé en mode Play ; sauvegarde et case remises comme avant.

- **15/12/2026** — **Bug corrigé : photos noires dans la préparation du combat** (signalé par l'utilisateur) après plusieurs pages de « tes cartes ». Cause : `Proc.Photo` ne garde que 40 photos et libère les plus anciennes, même si elles sont encore affichées (les adversaires et ton équipe). Correction : `TeamScreen.BuildPage` rappelle `Proc.Photo` pour les 10 cartes des équipes avant de charger une page. **Règle : un écran qui garde des cartes visibles pendant qu'on en charge beaucoup d'autres doit faire pareil** (commentaire corrigé dans `Proc.Photo`). Testé en mode Play (8 pages tournées, photos toujours là).

- **15/12/2026** — **Retours du 1er test sur téléphone (Xiaomi, écran 920×2000, plus allongé que 1080×1920)** :
  - **Reflet blanc des cartes** (`Card/Flipper/Front/Shine`) : il cachait presque toute la carte et suivait l'inclinaison. Gardé à la demande de l'utilisateur mais **plus fin** (90 px au lieu de 170), **plus discret** (transparence 0,08 + 0,04 × rareté, prismatique 0,3 ; HDR 1,2) et **plus lié à l'inclinaison** : il traverse la carte tout seul toutes les `CardView.shinePeriod` = 4 s (décalé d'une carte à l'autre). Toujours caché sur la carte 3D (`Card3DStudio.Show`).
  - **Écran coupé à gauche et à droite** (filtres, recherche, boutons) : le `CanvasScaler` du Canvas était en « Match 0,5 », qui rétrécit la largeur sur les écrans allongés. Passé en **Expand** : la largeur fait toujours au moins 1080, l'écran s'allonge en hauteur.
  - APK : `Builds/CielProfond.apk` (ignoré par git), fabriqué par `BuildPipeline.BuildPlayer` (Android, IL2CPP ARM64, ~420 Mo, ~4 min). Le projet est maintenant sur la plateforme Android. Installation sur Xiaomi : copier l'APK dans `Download` (écran déverrouillé, mode USB « Transfert de fichiers »), l'ouvrir, autoriser les sources inconnues.

- **15/12/2026** — **Nouveau nom : « Supernova TCG »** (choisi par l'utilisateur, idée 7) **+ logo + icône** :
  - `Tools/Logo/make_logo.py` (Python + Pillow, police Bahnschrift de Windows) fabrique `Assets/Art/Logo/Logo.png` (titre « SUPERNOVA / TCG » : dégradé blanc-bleu puis or, contour sombre, halo violet, anneau autour de « TCG », étoiles) et `Assets/Art/Logo/AppIcon.png` (1024 px : carte penchée à bord doré avec une étoile, sur une nébuleuse ; sans texte). **Pour changer le nom : modifier `LINES` dans le script et le relancer.**
  - Accueil : l'image `HomeScreen/Logo` remplace l'ancien texte `Title` (`HomeScreen.title` est maintenant un `Graphic`). Booster (`Pack.prefab`) : image du logo (`Body/Logo`, à la place du texte, 416 px de large = 80 % de la 1re taille, choisi par l'utilisateur). Accueil : logo 900 px de large, son haut à -235 (sous RÉGLAGES et les boutons de triche, qu'il cachait), sous-titre descendu avec lui. Dos des cartes : `CardDatabase.GameName` = « SUPERNOVA TCG ». Menu de l'éditeur : « Supernova TCG ».
  - Project Settings : `productName` = « Supernova TCG » (nom sous l'icône du téléphone), icône par défaut = `AppIcon.png` ; **icône adaptative Android** (Android 8+, sinon le téléphone montre l'icône Unity) = `AppIconBack.png` (fond) + `AppIconFront.png` (carte réduite à 72 %, aussi utilisée comme icône monochrome), fabriquées par le même script. **Gardés exprès** : l'identifiant Android `com.DefaultCompany.CielProfond` (sinon ce serait une autre appli sur le téléphone, sans la partie) et la clé de sauvegarde `cielprofond_save_v2`. L'album « CIEL PROFOND » (Messier) garde son nom.
  - ⚠ **Dans l'éditeur, les PlayerPrefs sont rangées sous le nom du produit** : en le changeant, la sauvegarde PC a « disparu » (restée sous l'ancien nom). Remise à partir de `Temp/SaveBackup/save_before_shine_test.json` ; les volumes et le cheat mode de l'éditeur sont revenus aux valeurs par défaut. Pas de problème sur téléphone (rangé par identifiant Android). **Ne plus changer `productName` sans recopier la sauvegarde.**

- **15/12/2026** — **Prismatique : vrai bord arc-en-ciel** (l'utilisateur trouvait le prismatique « gris » : bord pastel blanchi par le bloom, couleur de rareté perdue, bandes holo qui ternissaient la photo). Toute carte prismatique utilise maintenant le calque de bord `GoldFoil` avec la texture `Resources/UI/PrismFoil.png` (arc-en-ciel vif en diagonale, se répète sans couture) qui tourne (`CardView.prismFoil` / `metalFoil`), bord épais (`rareBorder`), HDR 1,2 ; holo sur la photo allégé (0,3 → 0,14) ; l'ancien cadre pastel qui changeait de couleur est supprimé. Testé en mode Play (Vénus et Mars, normales et prismatiques côte à côte).

- **15/12/2026** — **Bug corrigé : vue détaillée d'une carte 2D** (ex. Mars) : en glissant, les bandes holographiques et le bord métallique glissaient bien plus que la carte (qui ne fait que s'écraser). `CardDetailPopup.Update` : `cv.extraTilt = tilt × 0,3` (avant × 1,5). Les cartes 3D ne sont pas concernées. Testé en mode Play (Mars penchée).

- **15/12/2026** — **Toutes les cartes en vraie 3D** (demande de l'utilisateur, « ça sera plus simple ») : le bug de la vue détaillée des cartes 2D venait du faux effet 3D (`CardDetailPopup` écrasait la carte en largeur jusqu'à la moitié, sans perspective : la photo semblait glisser et se déformer ; la 1re correction, `extraTilt` × 0,3, ne réglait que les reflets). `CardDef.Is3D` renvoie maintenant toujours vrai : vue détaillée et révélation dans le booster en 3D pour toutes les raretés (tranche de la couleur de la rareté). Couronne, braises, bordure solaire restent réservées aux Supernova (`SupernovaFX` vérifie la rareté). Testé en mode Play : Aigle (Lunaire) en 3D penchée avec perspective, booster complet (5 cartes retournées en 3D, rangées en 2D, récapitulatif). Le code du faux effet 3D de `CardDetailPopup` reste mais ne sert plus.

## À faire / points ouverts
- **Écran Réglages (idée 6)** : fait le 15/12/2026. Reste : **ajouter une musique de fond** (le curseur existe déjà) ; décider si la console reste dans la version finale ; le bouton « +5 » est maintenant caché sauf en cheat mode.
- **Hyper Supernova : dans le jeu (15/12/2026)**. Reste : un vrai son unique (aujourd'hui `Sfx.Hyper` = deux « boum » + le son prismatique) ; à tester à la main : rotation au doigt pendant la transformation, dos fissuré en retournant une Hyper dans la collection ; vérifier sur téléphone que l'anneau n'est pas coupé.
- **Combat (15/12/2026)** : jouable (écrans faits). Reste : équilibrage en jouant, sons de combat, limite de combats par jour (à décider), écran des titres, 50 cartes pour débloquer (à ajuster si besoin, `SkyMap.CardsToUnlock`).
- **Pour reprendre (15/12/2026)** : 509 cartes en 6 albums, tout est testé et dans le jeu. Prochaine collection possible :
  - **Étoiles célèbres** (~50 : Sirius, Bételgeuse, Véga, Polaris…) : difficile, une étoile n'est qu'un point sur une photo (photos du ciel autour ?).
  - Méthode qui marche : liste (Wikidata) → `check_licenses.py` → `download_photos.py <nom> grandes` puis `download_photos.py <nom>` → planche-contact dans Unity (`execute_code`, image dans `Temp/Screenshots`) → `build_cards.py` → test en mode Play (sauvegarde copiée avant, remise après). Surveillance du téléchargement : **une seule alerte à la fin ou si bloqué** (demande de l'utilisateur, pour économiser des tokens ; pas de message toutes les 2 min).
- **Photos à améliorer** : C108 NGC 4372 presque noire (la recherche Commons a été refusée, réessayer) ; C53 Galaxie du Fuseau avec un encadré en rayons X ; comète de Halley (pleine carte : on voit les bords de la photo, chercher une photo plus haute) ; Pallas, Hygie, Šteins, Borrelly floues ; M40, M73, M93, M103 très petites ; Saliout 1 (timbre), Herschel (pas le télescope) ; Savitskaïa, Haigneré, Yang Liwei moyennes.
- **À relire par l'utilisateur** (écrit par Claude de mémoire, pas revérifié une par une) : phrases et stats de `flavor_messier.json`, `flavor_exploration.json`, `flavor_caldwell.json`, `flavor_constellations.json`, tables `SOLAR2`, `ASTRO`, `C_NAMES`, `C_DIST`, `C_STAR` de `build_cards.py`.
- Collection : vérifier sur un vrai téléphone (clavier qui s'ouvre pour la recherche, grille en portrait). Idées possibles : tri « obtenues récemment » (il faudrait enregistrer la date d'obtention dans la sauvegarde).
- Avant une sortie : enlever la case CHEAT MODE (ou la cacher) ; les boutons +5 / +2 SPÉ n'apparaissent qu'avec elle.
- L'écran « Crédits photos » (dans la scène Main, avec les crédits de `cards.json`) : pas urgent, le jeu ne sera pas publié.
- Astronautes avec vrais noms/photos : vérifier le droit à l'image avant une sortie publique (pas un problème tant que le jeu n'est pas publié).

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
- ✅ **Écrans faits (15/12/2026)** : carte du ciel, préparation de l'équipe, combat animé, récompenses, boosters spéciaux depuis l'accueil. Combat débloqué à 50 cartes différentes.
- Reste à définir : limite de combats par jour (énergie ?) ou non, où on voit les titres. Équilibrage fin en jouant.

### 5. Version alternative ultra-rare des cartes les plus rares — ✅ (Hyper Supernova, 15/12/2026)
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

### 6. Écran Réglages avec une console de debug — ✅ (15/12/2026, sauf la musique)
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
- À décider : la console doit-elle rester dans la version finale (cachée) ou seulement dans les versions de test ?

### 7. Changer le nom du jeu — ✅ « Supernova TCG » (choisi par l'utilisateur le 15/12/2026)
*Ajoutée le 15/12/2026 (demande de l'utilisateur : « Ciel Profond » ne lui plaît pas)*
L'utilisateur choisira plus tard. Idées proposées par Claude :
- **Courts et percutants** : *Astralis*, *Nébula*, *Orbites*, *Céleste*, *Supernova !*
- **Qui disent « cartes de l'espace »** : *Cosmocartes*, *Astrodeck*, *Starpack*, *Cosmodex*, *Atlas Stellaire*
- **Qui racontent la collection** : *Cosmos en poche*, *Poussière d'étoiles*, *Chasseurs d'étoiles*, *L'Univers en cartes*, *Collectionneurs de cosmos*
- **Clin d'œil aux boosters** : *Pluie d'étoiles*, *Boosters cosmiques*, *Big Bang Pack*
- À vérifier avant de choisir : que le nom n'est pas déjà pris par un autre jeu ou une appli (stores Google et Apple), et qu'il tient sur l'écran d'accueil du téléphone (~12 lettres).
- ⚠ Ce qui change si on renomme : le titre de l'accueil (scène `Main`), le nom du produit dans Unity (Project Settings), ce fichier. **Ne pas changer la clé de sauvegarde** `cielprofond_save_v2` (sinon les joueurs perdent leur partie) ni les noms de fichiers/dossiers.
