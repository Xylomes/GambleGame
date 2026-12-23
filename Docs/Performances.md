# Performances (règles à garder)

- **Animer la transparence d'une image UI à chaque image : `graphic.canvasRenderer.SetAlpha(a)`**, pas `graphic.color` (changer `.color` reconstruit la forme à chaque image). Utilisé par `Starfield` (scintillement), `Juice` (particules : taille posée une fois puis `localScale`), `CardView.SetGlow`.
- Ne pas réécrire un `Text` à chaque image : le faire seulement quand la valeur change (ex. `HomeScreen.Refresh`).
- `Card3DStudio` au repos : caméras éteintes, cartes filmées et leurs Canvas désactivés, textures de rendu libérées (`Release`) ; recréées dans `Show`.
- Textures de la carte 3D : faces `CardFront/CardBack` en `B10G11R11` (HDR sans transparence, le matériau est opaque), sans anti-crénelage, profondeur `D24S8` (le stencil sert aux masques UI) ; `Card3DView` reste en `RGBA16F` (transparence nécessaire) avec anti-crénelage ×2.
- Bloom (`PostFX.asset`) en `Downscale = Quarter`.
- Carte 3D : `Card3DStudio.SetPose` n'allume que la caméra de la face visible (recto ou verso ; les deux près de la tranche).
- Collection : les cases (avec leur carte) sont **réutilisées** d'une page à l'autre et d'une étagère à l'autre (`CollectionScreen.cellPool`, max 27) ; sur les étagères, seules les cartes visibles ont une case (`CardShelf.UpdateCells`) ; `CollectionCell.Setup` reconfigure la carte existante au lieu d'en créer une. `Proc.RequestArt` oublie l'ancienne demande d'une image réutilisée.
- Booster 3D filmé en 560×780 (taille de son image dans l'interface), textures du sachet avec mipmaps ; logo limité à 1024 px.
- Mesurer : dans l'éditeur, `EditorLoop` (~15 ms) est le temps de Unity lui-même, pas du jeu. Le compteur « GC Allocated In Frame » inclut l'éditeur : utiliser le Profiler (colonne GC Alloc du PlayerLoop) pour le jeu seul.
- Photos des cartes en **ASTC 6×6** sur mobile (`Assets/Editor/CardPhotoImporter.cs`) : l'ETC2 par défaut laisse brutes les photos dont la largeur ou la hauteur n'est pas un multiple de 4.
- Android : garder **Optimized Frame Pacing désactivé** (Player Settings) : il bloque le jeu à 30 FPS dès que quelques images dépassent 16 ms.
