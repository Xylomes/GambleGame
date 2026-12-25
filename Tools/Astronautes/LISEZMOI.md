# Astronautes, retirés du jeu le 25/12/2026

Demande de l'utilisateur (droit à l'image, voir `Docs/Sortie.md`). Rien de ce dossier n'est dans les APK.
Les joueurs qui avaient ces cartes les gardent, cachées, dans leur sauvegarde (`Save.Load`).

Contenu : `Assets/` (46 photos, sachet, dos de carte, avec leurs `.meta`), `Lang/` (textes des cartes dans 5 langues).

Pour les remettre :
1. Recopier `Assets/` à la racine du projet (mêmes dossiers) et ajouter les lignes de `Lang/` dans `Tools/Lang/cartes_<code>.txt`.
2. `WITH_ASTRONAUTS = True` dans `Tools/CardData/build_cards.py`, puis le lancer, puis `Tools/Lang/build_lang.py`.
3. Reprendre dans git ce que le commit de la version 1.25 a retiré : `CardDatabase.KindOf` (type 7), `SkyMap.Titles`, `SkyEvents`, le lieu Mars de `Conquest`, la ligne 7 de l'aide du combat, et l'album dans les listes de la scène (`HomeScreen`, `Pack3DStudio`, `PackCarousel`) et du prefab `Card`.
