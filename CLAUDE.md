# Supernova TCG (ex-« Ciel Profond », dossier GambleGame) — notes pour Claude

> **Message pour Claude, à lire à chaque lancement.** Ce fichier est le mémo du projet ; le détail est rangé par thème dans le dossier `Docs/`.
> **Tiens-les à jour** : après chaque travail important, ajoute une ligne dans `Docs/Journal.md`, mets à jour `Docs/AFaire.md`, et change le statut des idées concernées dans `Docs/Idees.md`. Si l'organisation du jeu change, mets à jour `Docs/Architecture.md`.
> L'utilisateur parle français : réponds en français, simplement.

## Les fichiers du mémo
| Fichier | Contenu | Chargé automatiquement |
|---|---|---|
| `Docs/Architecture.md` | Hierarchy de la scène Main, comment marche chaque partie du jeu | oui |
| `Docs/Performances.md` | règles pour que le jeu reste fluide | oui |
| `Docs/AFaire.md` | ce qui reste à faire, points ouverts | oui |
| `Docs/Journal.md` | tout ce qui a été fait, jour par jour (détails, tests, pièges rencontrés) | non : le lire avant de toucher à une partie déjà travaillée |
| `Docs/Idees.md` | boîte à idées (statuts, décisions prises avec l'utilisateur, plan des cartes réelles) | non : le lire quand on parle d'une idée ou d'ajouter des cartes |

## Le projet
- Jeu mobile (portrait 1080×1920) de **collection de cartes sur le thème de l'espace** : on ouvre des boosters de 5 cartes, on collectionne, on fabrique les cartes manquantes avec de la « poussière d'étoile ».
- **Unity 6.7 (6000.7.0f1)**, URP, Input System, UI uGUI (composant `Text` classique). Scène du jeu : `Assets/Scenes/Main.unity`.
- 5 raretés : Poussière, Lunaire, Stellaire, Nébuleuse, Supernova (60 / 25 / 10 / 4 / 1 %) + version « prismatique ». Système de pitié sur les boosters.
- **614 vraies cartes en 7 sets (albums)** : « Système solaire » (78 : Soleil, 8 planètes, 5 planètes naines, 35 lunes, 16 astéroïdes, 13 comètes), « Constellations » (88), « Ciel profond » (les 110 objets de Messier), « Caldwell » (les 109 objets de Caldwell), « NGC » (105 objets NGC célèbres choisis à la main), « Exploration » (78 engins spatiaux), « Astronautes » (46). Toutes avec une vraie photo (NASA, ESA, Wikimedia Commons). Les anciennes cartes inventées ont été supprimées le 10/12/2026.
- Cartes : fichier `Assets/Resources/Cards/cards.json`, **fabriqué par `Tools/CardData/build_cards.py`** (pour ajouter ou changer une carte : modifier ce script et le relancer avec `python -I Tools/CardData/build_cards.py`). Photos : `Assets/Resources/Cards/Photos/` (téléchargées avec `Tools/CardData/download.py`, crédits dans `Tools/CardData/credits.json`).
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
- `Proc.Photo` ne garde que 40 photos : un écran qui garde des cartes visibles pendant qu'il en charge beaucoup d'autres doit rappeler `Proc.Photo` pour elles (ex. `TeamScreen.BuildPage`).
- Modifier un bouton venu du prefab `Button` dans la scène : passer par `SerializedObject` (sinon Unity remet l'ancienne valeur).
- Ne plus changer `productName` sans recopier la sauvegarde (dans l'éditeur, les PlayerPrefs sont rangées sous ce nom). Ne jamais changer la clé de sauvegarde `cielprofond_save_v2` ni l'identifiant Android.
- Photos Wikimedia : télécharger dans `Tools/CardData/_download/` puis déplacer (Unity se ferme s'il importe une photo à moitié écrite) ; demander 1280 px (taille standard, sinon blocage 429) ; méthode complète dans `Docs/AFaire.md`.
- Tester en mode Play : copier la sauvegarde de l'utilisateur avant (`Temp/SaveBackup/`) et la remettre après.

@Docs/Architecture.md
@Docs/Performances.md
@Docs/AFaire.md
