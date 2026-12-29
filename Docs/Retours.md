# Retours des testeurs

Un titre par testeur et par version : date, qui, version de l'APK ou de la build Windows (demander la version si elle n'est pas donnée). Le plus récent en haut.

Statuts : 📋 à faire · ✅ fait · ❌ refusé

## 29/12/2026 — Utilisateur — APK (version pas précisée, sans doute la 1.33)
- ✅ **Collection : le fond de la fiche d'une carte « c'est pas super beau »** (capture : Saturne, halo violet uni sur du noir). → Une photo par album derrière la carte, idée de l'utilisateur, et une lueur de rareté plus légère (1.34). À confirmer sur téléphone.
- ✅ **Faire un visuel de pack pour les boosters spéciaux.** → Style « Couleur », choisi par l'utilisateur parmi 3 : violet pour le booster rare, bleu pour l'événement. Ceux d'un album gardent le sachet de leur album (1.34). À confirmer sur téléphone.

## 28/12/2026 — Utilisateur — APK 1.31
- ✅ **Créer une Supernova : « un bout du son est saturé », juste avant l'éclair.** → C'était l'arc électrique (`Zap`), enlevé. La scène a maintenant une seule piste de son, sans saturation, avec un vrai silence avant l'explosion (1.32). À confirmer à l'écoute.
- ✅ **Créer une Supernova : pas assez spectaculaire**, l'animation des autres cartes est « plus stylée avec l'apparition progressive ». → « Étoile qui explose », choisie par l'utilisateur parmi 3 scènes : la poussière construit une étoile, elle s'effondre, explose, et ses débris forment la carte peu à peu (6 s) (1.32). À confirmer sur téléphone.
- 👍 Les autres raretés : à garder comme elles sont.

## 27/12/2026 — Utilisateur — collection (capture, version pas précisée)
- ✅ **Filtre Supernova : il montre les Hyper Supernova au lieu des Supernova.** → Version Supernova dans ce filtre et dans sa vue détaillée ; les Hyper dans leur filtre et dans « Tout ». Une carte possédée seulement en Hyper y est un « ? » (choix de l'utilisateur) (1.30).

## 25/12/2026 — Utilisateur — APK 1.28
- ✅ **Collection : une Hyper qu'on avait déjà en Supernova affiche « x2 »** (capture : Halley). → Deux comptes séparés : les Supernova partout, les Hyper seulement dans le filtre « Hyper » (1.29).

## 25/12/2026 — Utilisateur — APK 1.27
- ✅ **Combat : on ne distingue pas une Hyper Supernova d'une Lunaire** (même trait bleu ciel). → Contour blanc à flammes bleu électrique et étiquette « HYPER » (1.28).
- ✅ **Le son de révélation d'une carte (pas Poussière) rappelle une série Netflix** (titre non retrouvé). → 4 nouveaux sons, de Lunaire à Supernova, sans mélodie (1.28). À confirmer à l'écoute.

## 25/12/2026 — Utilisateur — APK 1.25
- ✅ **Supernova : « des petits carrés avec des portions de la carte »** (capture : Halley, dos). → Corrigé dans la 1.26 : le hasard du nuage (`frac(sin(n) * 43758)`) était arrondi autrement par le téléphone. Reproduit sur PC avec un écart ajouté à la main, puis remplacé par un calcul en nombres entiers. À confirmer sur son téléphone.
- ✅ **« Quand on retourne la carte l'arrière ne bouge pas »** : le nuage restait fixe derrière la carte. → 1.26 : il penche et se retourne avec elle.

## 24/12/2026 — Utilisateur — APK 1.17
- ✅ **Combats** : mettre le logo du type de carte juste en dessous de chaque lieu (ex. le logo « engin » sous Mars), les logos n'étaient pas clairs. → Fait le 24/12/2026 : gros logos sous la planète, et logo plus grand sur les cartes. « Disque de poussière » (pas de type) : une étoile grise et une bleue, couleurs des raretés Poussière et Lunaire.

## 24/12/2026 — Inneclipse (ami) — version Windows 1.16
- ✅ **Police des textes** (« le truc principal qui me gêne ») : fait trop « IA ». → Chakra Petch dans tout le jeu depuis le 24/12/2026, choisie par l'utilisateur parmi 6 (`Tools/UI/polices/index.html`).
- 📋 **Couleurs des textes** : font trop « IA » aussi, « choisis ta couleur toi-même ». Aujourd'hui : or `EFBB55`, ivoire `F4F0E6`. 5 palettes proposées le 24/12/2026 sur de vraies captures (`Tools/UI/palettes/index.html`), toutes mises dans Réglages > Couleurs (APK 1.18) pour les comparer sur téléphone. Reste : choisir celle par défaut.
- ✅ **Bouton arrondi des boosters** : c'était la bosse dorée derrière « Boosters », dans la barre du bas. → « Cockpit » dans le jeu depuis le 24/12/2026 (la barre monte au milieu, trait d'or), choisi par l'utilisateur parmi 5 (`Tools/UI/barre/index.html`). Coins coupés aussi sur tous les boutons du jeu.
- ✅ **Découpe du booster : pas naturelle, « ça ressemble pas à une coupure »** (précisé par lui à 07:24)
  - → **Coup de lame dans le jeu** le 24/12/2026, choisi par l'utilisateur : un geste coupe le sachet en 2 là où passe le doigt, dans n'importe quel sens ; un geste raté ne laisse aucune trace. À essayer dans le prochain APK. La déchirure au doigt reste seulement dans la scène d'essai.
  - Le trait ne part pas du point où on commence à glisser le doigt.
  - Le trait est beaucoup trop droit.
  - Le booster s'ouvre toujours de la même façon.
  - Quand on s'arrête au milieu du geste, il reste un « vieux trait blanc dégueulasse », qui ne revient pas à zéro.
  - Prototype jouable le 24/12/2026 : `Tools/Pack3D/ouvertures/index.html` (déchirure au doigt, coup de lame, et « déchirure libre » qui mélange les deux : dans tous les sens, bord irrégulier si le geste est lent, presque net s'il est vif). L'utilisateur aime les deux premières, la bande arrachée est écartée. Ensuite, **scène d'essai Unity** `Assets/Scenes/TestOuverture.unity` avec les 2 préférées (coup de lame, déchirure au doigt) sur le vrai booster 3D ; retour de l'utilisateur corrigé dedans : couper juste un coin n'ouvre plus le sachet, et la déchirure marche aussi quand le doigt part d'en dehors du booster (elle commence là où il entre). Rien dans le jeu : **mis de côté** par l'utilisateur le 24/12/2026, à reprendre plus tard.
- 👍 **Il adore** le fond qui change quand on choisit son booster : à garder.
