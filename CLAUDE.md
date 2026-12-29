# Supernova TCG (ex-« Ciel Profond », dossier GambleGame) — notes pour Claude

> **Message pour Claude, à lire à chaque lancement.** Ce fichier est le mémo du projet ; le détail est rangé par thème dans le dossier `Docs/`.
> **Tiens-les à jour** : après chaque travail important, ajoute une ligne dans `Docs/Journal.md`, mets à jour `Docs/AFaire.md`, et change le statut des idées concernées dans `Docs/Idees.md`. Si l'organisation du jeu change, mets à jour `Docs/Architecture.md`.
> L'utilisateur parle français : réponds en français, simplement.

## Au début de chaque session : Graphify d'abord
Demande de l'utilisateur (23/12/2026) : pour comprendre le code, **interroger Graphify en premier** (dépôt `Xylomes/GambleGame`), et ne pas lire tous les Docs au lancement.
- Poser une question ciblée sur la tâche (`query_graph`, `graphify_callers`, `graphify_file_neighbors`), pas tout le graphe. Rien à interroger si la demande ne touche pas au code.
- Graphify lit la version **sur GitHub** : comparer son `commitSha` avec `git rev-parse HEAD` et `git status` ; pour les fichiers changés depuis, lire ceux du PC.
- Il rate des liens (`Save`, `Tween`) et ne voit pas la scène Unity : vérifier avec une recherche dans le code avant de changer un fichier très utilisé. Ignorer ses résultats venant de `Backups/`.
- Il ne contient pas les Docs : lire celui qui concerne la tâche (tableau ci-dessous) **avant** de modifier quelque chose.
- S'il ne répond pas (connexion à refaire avec `/mcp`), le dire et lire `Docs/Architecture.md` à la place.

## Les fichiers du mémo
| Fichier | Contenu | Quand le lire |
|---|---|---|
| `Docs/Architecture.md` | Hierarchy de la scène Main, comment marche chaque partie du jeu | avant de toucher à la scène, à un prefab ou à une partie du jeu |
| `Docs/Performances.md` | règles pour que le jeu reste fluide | avant de toucher à l'affichage, aux animations, aux photos ou à un `Update` |
| `Docs/AFaire.md` | ce qui reste à faire, points ouverts | quand on demande quoi faire ensuite, et à la fin d'un travail |
| `Docs/Journal.md` | tout ce qui a été fait, jour par jour (détails, tests, pièges rencontrés) | avant de toucher à une partie déjà travaillée |
| `Docs/Idees.md` | boîte à idées (statuts, décisions prises avec l'utilisateur, plan des cartes réelles) | quand on parle d'une idée ou d'ajouter des cartes |
| `Docs/Sortie.md` | droits des photos, sons et polices, et tout ce qu'il faut pour publier le jeu | avant de publier, d'ajouter une photo ou un son, ou de toucher aux crédits |
| `Docs/Statistiques.md` | les événements envoyés à Unity Analytics, l'accord du joueur | avant d'ajouter ou de changer une statistique |
| `Docs/Retours.md` | retours des testeurs (utilisateur, amis), avec la version de l'APK testée et leur statut | quand on reçoit un retour ou qu'on en corrige un |

## Le projet
- Jeu mobile (portrait 1080×1920) de **collection de cartes sur le thème de l'espace** : on ouvre des boosters de 5 cartes, on collectionne, on fabrique les cartes manquantes avec de la « poussière d'étoile ».
- **Unity 6.7 (6000.7.0f1)**, URP, Input System, UI uGUI (composant `Text` classique). Scène du jeu : `Assets/Scenes/Main.unity`.
- 5 raretés : Poussière, Lunaire, Stellaire, Nébuleuse, Supernova (60 / 25 / 10 / 4 / 1 %) + version « prismatique ». Système de pitié sur les boosters.
- **768 vraies cartes en 10 sets (albums)** : « Système solaire » (78 : Soleil, 8 planètes, 5 planètes naines, 35 lunes, 16 astéroïdes, 13 comètes), « Constellations » (88), « Étoiles célèbres » (50), « Ciel profond » (les 110 objets de Messier), « Caldwell » (les 109 objets de Caldwell), « NGC » (105 objets NGC célèbres choisis à la main), « Exploration » (78 engins spatiaux), « Merveilles du ciel » (50 phénomènes : éclipses, aurores, halos…), « La Terre vue de l'espace » (50 photos de la NASA : volcans, déserts, îles, villes la nuit…), « Univers extrême » (50 : trous noirs, étoiles explosées, galaxies en choc, Univers lointain). Toutes avec une vraie photo (NASA, ESA, Wikimedia Commons). Les anciennes cartes inventées ont été supprimées le 10/12/2026, et l'album « Astronautes » (46 cartes) le 25/12/2026, partout, à la demande de l'utilisateur (droit à l'image) : tout est gardé dans `Tools/Astronautes/`.
- Cartes : fichier `Assets/Resources/Cards/cards.json`, **fabriqué par `Tools/CardData/build_cards.py`** (pour ajouter ou changer une carte : modifier ce script et le relancer avec `python -P Tools/CardData/build_cards.py`). Photos : `Assets/Resources/Cards/Photos/` (téléchargées avec `Tools/CardData/download.py`, crédits dans `Tools/CardData/credits.json`).
- Chaque carte a un **identifiant stable** (`key`, ex. `planet:mars`) : ne jamais le changer, c'est lui qui est enregistré dans la sauvegarde.
- Dépôt git (branche `main`). Sauvegarde : `Backups/` (copie d'avant la refonte du 10/12/2026, incluse dans le commit `88cf9d6`). Claude lit l'historique directement avec git (pas besoin de Fork).

## Règle importante : le jeu est construit dans la scène, pas par code
L'utilisateur veut **utiliser la Hierarchy et la scène**. Toute nouvelle interface se fait dans la scène `Main` ou dans un prefab, avec des références `[SerializeField]` réglées dans l'Inspector. Ne pas revenir à une interface construite par code (`Gui.*`).
Seules les choses variables ou aléatoires sont créées au lancement : étoiles du fond, particules, illustrations des cartes, cartes dans le booster et pages de l'album (créées à partir des prefabs).

### Astuces pour tester avec Unity MCP
- En mode Play, exécuter `Application.runInBackground = true;`, sinon le jeu avance à peine quand l'éditeur n'est pas au premier plan.
- Si Unity recompile pendant le mode Play, les variables statiques sont remises à zéro (`GameManager.I` devient null) : arrêter et relancer le mode Play.
- Les captures d'écran vont dans `Temp/Screenshots` (pour ne pas encombrer Assets).

## Règles apprises (détails dans `Docs/Journal.md`)
- Ne jamais mettre une action importante dans le `done` d'un tween sur un objet qui est aussi un bouton : utiliser `Tween.Delay`.
- Une classe MonoBehaviour = un fichier du même nom (sinon Unity n'accroche pas le composant).
- `Proc.Photo` ne garde que 40 photos : un écran qui garde des cartes visibles pendant qu'il en charge beaucoup d'autres doit rappeler `Proc.KeepPhoto` pour elles (ex. `CollectionScreen.KeepPhotos`).
- Modifier un bouton venu du prefab `Button` dans la scène : passer par `SerializedObject` (sinon Unity remet l'ancienne valeur).
- Ne plus changer `productName` sans recopier la sauvegarde (dans l'éditeur, les PlayerPrefs sont rangées sous ce nom). Ne jamais changer la clé de sauvegarde `cielprofond_save_v2` ni l'identifiant Android (la version publique a le sien, `com.xylomes.supernovatcg`, mis par `PublicBuild`).
- Photos Wikimedia : télécharger dans `Tools/CardData/_download/` puis déplacer (Unity se ferme s'il importe une photo à moitié écrite) ; demander 1280 px (taille standard, sinon blocage 429) ; méthode complète dans `Docs/AFaire.md`.
- Tester en mode Play : copier la sauvegarde de l'utilisateur avant (`Temp/SaveBackup/`) et la remettre après. Après l'avoir remise, appeler `Save.Load()` puis la relire pour vérifier : sinon la partie de test, restée en mémoire, se réenregistre par-dessus.
- **Nouvel APK** : avant le build, passer Player Settings > Version à `1.<numéro>` (laisser `bundleVersionCode` à 1) et écrire les nouveautés en haut de la liste « Releases » de `SafeArea/News` (+ traductions dans `Tools/Lang/interface.txt`) ; sinon la fenêtre « Quoi de neuf ? » est fausse.
- **APK** : chaque version donnée à l'utilisateur va dans `APK/` sous le nom `SupernovaTCG_v1.<numéro>_<AAAA-MM-JJ>_<sujet>.apk` (la version doit se lire dans le nom, demande de l'utilisateur du 23/12/2026 ; les APK 1 à 15 gardent leur ancien nom) (+ une ligne en haut du tableau de `APK/README.md`), envoyée sur GitHub avec Git LFS. La version à publier (`…_publique.apk`, menu « Supernova TCG > Fabriquer l'APK publique ») va dans `APK/Publique/` : sans triche ; une APK normale garde la triche. Plus d'astronautes dans aucune version (demande de l'utilisateur du 25/12/2026). **Chaque APK fabriquée est envoyée à l'utilisateur sur WhatsApp**, dans sa conversation avec lui-même, sans redemander (demande de l'utilisateur du 29/12/2026) ; pour toute autre personne, demander avant. Les versions pour les amis (`…_ami.apk`) vont dans `APK/Amis/` avec leur propre tableau (demande de l'utilisateur du 24/12/2026). `Builds/` reste ignoré par git.
- **Pings Discord** : seulement 4 cas (demande de l'utilisateur du 24/12/2026) : fini, bloqué, APK ou build envoyée, rappels. Après l'envoi d'une APK ou d'une build, lancer `python Tools/Discord/ping.py "📦 APK 1.<numéro> envoyée"` ; ne pas envoyer d'autre ping à la main. Le ping « bloqué » dit pourquoi : il reprend la dernière ligne du message (la question) ou la description de la commande, donc les écrire en français clair et sans secret. Les autres partent seuls (`.claude/settings.local.json`, pas dans git). L'adresse du webhook est secrète : dans `~/.claude/discord_webhook.txt`, ne jamais l'écrire dans le projet.
- `build_cards.py` se lance avec `python -P` (et non `-I`) : il a besoin de Pillow pour les proportions des photos.
