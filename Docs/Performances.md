# Performances (règles à garder)

- **Animer la transparence d'une image UI à chaque image : `graphic.canvasRenderer.SetAlpha(a)`**, pas `graphic.color` (changer `.color` reconstruit la forme à chaque image). Utilisé par `Starfield` (scintillement), `Juice` (particules : taille posée une fois puis `localScale`), `CardView.SetGlow`.
- Ne pas réécrire un `Text` à chaque image : le faire seulement quand la valeur change (ex. `HomeScreen.Refresh`).
- `Card3DStudio` au repos : caméras éteintes, cartes filmées et leurs Canvas désactivés, textures de rendu libérées (`Release`) ; recréées dans `Show`.
- Textures de la carte 3D : faces `CardFront/CardBack` en `B10G11R11` (HDR sans transparence, le matériau est opaque), sans anti-crénelage, profondeur `D24S8` (le stencil sert aux masques UI) ; `Card3DView` reste en `RGBA16F` (transparence nécessaire) avec anti-crénelage ×2.
- Bloom (`PostFX.asset`) en `Downscale = Quarter`.
- Mesurer : dans l'éditeur, `EditorLoop` (~15 ms) est le temps de Unity lui-même, pas du jeu. Le compteur « GC Allocated In Frame » inclut l'éditeur : utiliser le Profiler (colonne GC Alloc du PlayerLoop) pour le jeu seul.
