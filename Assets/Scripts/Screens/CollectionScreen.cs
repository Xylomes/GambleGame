using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Collection : progression, filtres par rareté, par type et "mes cartes", recherche par nom, tri.
// Sur « Tout » : une étagère par rareté (CardShelf), les plus rares en haut et en plus grand.
// Une rareté choisie (ou HYPER) : pages de 9 cartes, qu'on tourne au swipe ou avec les flèches.
// Toucher une carte ouvre la vitrine (CardDetailPopup), où on passe d'une carte à l'autre.
// Mise en page : objet Canvas/World/SafeArea/Screens/CollectionScreen de la scène.
// Les cases sont créées à partir du prefab CollectionCell.
public class CollectionScreen : GameScreen, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    const float CellW = CollectionCell.W, CellH = CollectionCell.H, GapX = 24f, GapY = 20f;
    const int Cols = 3, Rows = 3, PerPage = Cols * Rows;
    const float SwipeThreshold = 140f;

    [Header("Textes")]
    [SerializeField] Text progressText;
    [SerializeField] Text dustText, pageText, emptyText;
    [Header("Barre de progression")]
    [SerializeField] RectTransform barBg;
    [SerializeField] RectTransform barFill;
    [Header("Grille")]
    [SerializeField] RectTransform area;           // zone masquée où glissent les pages
    [SerializeField] CollectionCell cellPrefab;
    [SerializeField] CardView cardPrefab;
    [SerializeField] GameObject[] pageObjects;     // flèches et numéro de page (cachés avec les étagères)
    [Header("Étagères (filtre « Tout »)")]
    [SerializeField] ScrollRect shelvesScroll;
    [SerializeField] CardShelf[] shelves;          // de la plus rare à la moins rare
    [Header("Boutons")]
    [SerializeField] JuicyButton ownedBtn;
    [Tooltip("Bouton qui change d'album : grand album (toutes les cartes), puis un album par set")]
    [SerializeField] JuicyButton setBtn;
    [Tooltip("Bouton CADEAU (On Pressed → TakeReward) : visible seulement si un palier d'album attend (AlbumRewards)")]
    [SerializeField] JuicyButton rewardBtn;
    [Tooltip("Champ de recherche par nom : son On Value Changed appelle SetSearch")]
    [SerializeField] InputField searchField;
    [Tooltip("Bouton qui change de type (On Pressed → NextKind) : tous, planètes et lunes, galaxies...")]
    [SerializeField] JuicyButton kindBtn;
    [Tooltip("Bouton qui change le tri (On Pressed → NextSort) : numéro, rareté, nom, récentes")]
    [SerializeField] JuicyButton sortBtn;
    [Tooltip("Filtres : TOUT, puis une puce par rareté")]
    [SerializeField] JuicyButton[] chips;          // Tout, les 5 raretés, puis HYPER (caché tant qu'on n'a aucune Hyper Supernova)
    [SerializeField] float chipSpacing = 170f, chipSpacingWithHyper = 147f, chipWidth = 160f, chipWidthWithHyper = 140f;
    [SerializeField] CardDetailPopup detailPopup;

    RectTransform page;
    readonly Stack<CollectionCell> cellPool = new Stack<CollectionCell>();   // cases réutilisées d'une page à l'autre (créer 9 cartes à chaque page faisait saccader)
    RectTransform gridScale;   // grille de la page affichée, mise à l'échelle de la zone
    Vector2 fitSize;           // taille de la zone utilisée pour cette échelle
    readonly List<CardDef> list = new List<CardDef>(); // cartes affichées (après filtres)

    string search = "";      // recherche par nom (vide = pas de recherche)
    static readonly System.Globalization.CompareInfo Compare = System.Globalization.CultureInfo.InvariantCulture.CompareInfo;
    int setIndex = -1;        // -1 = grand album (toutes les cartes), sinon index dans CardDatabase.Sets
    int filter = -1;          // -1 = toutes les raretés, 0..4 = une rareté, HyperFilter = les Hyper Supernova
    const int HyperFilter = 5;
    int kind;                 // 0 = tous les types, sinon index dans CardDatabase.Kinds
    int sort;                 // 0 = numéro, 1 = rareté (les plus rares d'abord), 2 = nom, 3 = obtenues récemment
    static readonly string[] SortNames = { "Tri : n°", "Tri : rareté", "Tri : nom", "Tri : récent" };
    bool ownedOnly;           // n'afficher que les cartes possédées
    int pageIndex;
    float dragX;
    bool dragging, shelvesToTop;
    bool OnShelves => filter < 0;

    int PageCount => Mathf.Max(1, (list.Count + PerPage - 1) / PerPage);
    float BarWidth => barBg.rect.width;

    protected override void OnShow()
    {
        setIndex = -1;
        search = "";
        if (searchField != null) searchField.SetTextWithoutNotify("");
        filter = -1;
        kind = 0;
        sort = 0;
        ownedOnly = false;
        pageIndex = 0;
        dragging = false;
        detailPopup.gameObject.SetActive(false);
        ClearPage();
        barFill.sizeDelta = Vector2.zero;
        RefreshAll(true);
    }

    // ---------- Actions des boutons (réglées dans l'Inspector) ----------

    public void SetFilter(int f) { if (filter == f) return; filter = f; pageIndex = 0; RefreshAll(true); }
    public void NextSet()
    {
        setIndex = setIndex + 1 >= CardDatabase.Sets.Count ? -1 : setIndex + 1;
        if (KindCount(kind) == 0) kind = 0;   // ce type n'existe pas dans le nouvel album
        pageIndex = 0; RefreshAll(true);
    }
    // Passe au type suivant utile dans l'album choisi (qui a des cartes, mais pas toutes)
    public void NextKind()
    {
        int k = kind, all = Album.Count;
        do k = (k + 1) % CardDatabase.Kinds.Length; while (k != 0 && (KindCount(k) == 0 || KindCount(k) == all));
        if (k == kind) { Sfx.Error(); kindBtn.Wiggle(); return; }   // album d'un seul type (ex. Astronautes)
        kind = k; pageIndex = 0; RefreshAll(true);
    }
    public void NextSort() { sort = (sort + 1) % SortNames.Length; pageIndex = 0; RefreshAll(true); }
    public void SetSearch(string s) { s = s.Trim(); if (s == search) return; search = s; pageIndex = 0; shelvesToTop = true; RefreshAll(false); }
    // Cadeau d'album : dans le grand album, va d'abord à l'album qui a un cadeau ; sinon donne le cadeau
    public void TakeReward()
    {
        if (setIndex < 0)
        {
            int pending = AlbumRewards.FirstPending;
            if (pending < 0) return;
            setIndex = pending - 1;
            NextSet();
            return;
        }
        string text = AlbumRewards.Claim(CardDatabase.Sets[setIndex]);
        if (text == null) return;
        RefreshAll(false);
        GameManager.I.nav.Refresh();
        progressText.text = text;   // reste jusqu'au prochain changement de l'écran
        progressText.color = Gui.Gold;
        Tween.Punch(progressText.rectTransform, 0.2f, 0.4f);
        Juice.Burst(progressText.rectTransform.position, Gui.Gold, 40, 1000f, 0.9f, 34f, -600f);
        Sfx.Ding();
    }
    public void ToggleOwnedOnly() { ownedOnly = !ownedOnly; pageIndex = 0; RefreshAll(true); }
    public void Back() => GameManager.I.Show<HomeScreen>();
    public void PreviousPage() => GoTo(pageIndex - 1, -1);
    public void NextPage() => GoTo(pageIndex + 1, 1);
    public void Back10Pages() => GoTo(pageIndex - 10, -1);
    public void Forward10Pages() => GoTo(pageIndex + 10, 1);

    List<CardDef> Album => setIndex < 0 ? CardDatabase.All : CardDatabase.InSet(CardDatabase.Sets[setIndex]);

    // Filtre HYPER : les Supernova de l'album, possédées seulement si on a leur version Hyper
    bool HyperAlbum => filter == HyperFilter;
    // Filtre Supernova : la Hyper ne compte pas (elle est dans son filtre), « ? » si on n'a qu'elle
    bool NormalOnly => filter == (int)Rarity.Supernova;
    bool Has(CardDef c) => HyperAlbum ? Save.OwnsHyper(c.id) : NormalOnly ? Save.OwnsNormal(c.id) : Save.Owned(c.id) > 0;

    int KindCount(int k)
    {
        if (k == 0) return Album.Count;
        int n = 0;
        foreach (var c in Album) if (c.kind == k) n++;
        return n;
    }

    // Les plus rares d'abord, puis par numéro
    static int ByRarity(CardDef a, CardDef b) => a.rarity != b.rarity ? b.rarity.CompareTo(a.rarity) : a.id.CompareTo(b.id);
    // Obtenues le plus récemment d'abord ; puis les cartes possédées sans date (anciennes sauvegardes), puis les autres, par numéro
    static int ByRecent(CardDef a, CardDef b)
    {
        var got = Save.Data.gotAt;
        if (got[a.id] != got[b.id]) return got[b.id].CompareTo(got[a.id]);
        bool oa = Save.Owned(a.id) > 0, ob = Save.Owned(b.id) > 0;
        if (oa != ob) return oa ? -1 : 1;
        return a.id.CompareTo(b.id);
    }
    // Ordre alphabétique sans tenir compte des accents ni des majuscules
    static int ByName(CardDef a, CardDef b)
    {
        int r = Compare.Compare(a.name, b.name, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace);
        return r != 0 ? r : a.id.CompareTo(b.id);
    }

    // Recalcule la liste filtrée, l'en-tête, les filtres, et reconstruit la page courante
    void RefreshAll(bool animate)
    {
        var d = Save.Data;
        list.Clear();
        var album = Album;
        foreach (var c in album)
        {
            if (HyperAlbum ? c.rarity != Rarity.Supernova : filter >= 0 && (int)c.rarity != filter) continue;
            if (kind > 0 && c.kind != kind) continue;
            if (ownedOnly && !Has(c)) continue;
            // sans tenir compte des majuscules ni des accents : "eris" trouve "Éris"
            if (search.Length > 0 && Compare.IndexOf(c.searchText, search, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) < 0) continue;
            list.Add(c);
        }
        if (sort == 1) list.Sort(ByRarity);
        else if (sort == 2) list.Sort(ByName);
        else if (sort == 3) list.Sort(ByRecent);
        pageIndex = Mathf.Clamp(pageIndex, 0, PageCount - 1);

        int owned = 0, total = album.Count;
        var ownedOfRarity = new int[RarityInfo.Count];
        var countOfRarity = new int[RarityInfo.Count];
        int hyperOwned = 0;
        foreach (var c in album)
        {
            countOfRarity[(int)c.rarity]++;
            if (Save.Owned(c.id) > 0) owned++;
            if (Save.OwnsNormal(c.id)) ownedOfRarity[(int)c.rarity]++;   // les Hyper ont leur propre compteur
            if (c.rarity == Rarity.Supernova && Save.OwnsHyper(c.id)) hyperOwned++;
        }
        setBtn.label.text = setIndex < 0 ? Lang.T("Toutes les cartes") : CardDatabase.SetTitle(CardDatabase.Sets[setIndex]);
        progressText.text = Lang.F("{0} / {1} cartes", owned, total) + "   ·   " + (100f * owned / total).ToString("0.0") + "%";
        progressText.color = Gui.Mute;
        if (setIndex >= 0)
        {
            int reached = AlbumRewards.Reached(owned, total);
            progressText.text += reached < AlbumRewards.Tiers.Length ? "   ·   " + Lang.F("cadeau à {0}%", AlbumRewards.Tiers[reached]) : "   ·   " + Lang.T("★ ALBUM MAÎTRISÉ ★");
        }
        rewardBtn.gameObject.SetActive(setIndex < 0 ? AlbumRewards.FirstPending >= 0 : AlbumRewards.Pending(CardDatabase.Sets[setIndex]));
        dustText.text = d.dust.ToString();
        float from = animate ? 0f : barFill.sizeDelta.x, to = BarWidth * owned / total;
        Tween.Run(barFill, Tween.ChOther, 0.9f, Ease.OutCubic, k => barFill.sizeDelta = new Vector2(Mathf.Lerp(from, to, k), 0f), null, animate ? 0.2f : 0f);

        // Le bouton HYPER n'apparaît qu'après la 1re Hyper Supernova : les autres se resserrent pour lui faire de la place
        bool showHyper = Save.UniqueHyper > 0;
        float spacing = showHyper ? chipSpacingWithHyper : chipSpacing, width = showHyper ? chipWidthWithHyper : chipWidth;
        int shown = showHyper ? chips.Length : chips.Length - 1;
        for (int i = 0; i < chips.Length; i++)
        {
            int r = i - 1;
            bool visible = i < shown;
            chips[i].gameObject.SetActive(visible);
            if (!visible) continue;
            var crt = chips[i].RT;
            crt.anchoredPosition = new Vector2((i - (shown - 1) * 0.5f) * spacing, crt.anchoredPosition.y);
            crt.sizeDelta = new Vector2(width, crt.sizeDelta.y);
            bool sel = r == filter;
            // Nom de la rareté dans sa couleur, et nombre de cartes ; filtre choisi : fond de la couleur
            Color rc = r < 0 ? Gui.Ivory : r == HyperFilter ? RarityInfo.HyperColor : RarityInfo.GetColor((Rarity)r);
            chips[i].SetColor(sel ? rc : Gui.Grey);
            if (!sel) chips[i].label.color = rc;
            chips[i].label.text = (r < 0 ? Lang.T("Tout") : r == HyperFilter ? "Hyper" : RarityInfo.Name((Rarity)r)) + "\n<size=22>"
                + (r < 0 ? owned + "/" + total : r == HyperFilter ? hyperOwned + "/" + countOfRarity[(int)Rarity.Supernova] : ownedOfRarity[r] + "/" + countOfRarity[r]) + "</size>";
            chips[i].baseScale = sel ? 1.05f : 1f;
            Tween.Scale(chips[i].transform, chips[i].baseScale, 0.3f, Ease.OutBack);
        }

        kindBtn.label.text = CardDatabase.SetTitle(CardDatabase.Kinds[kind]);
        kindBtn.SetColor(kind > 0 ? Gui.Gold : Gui.Grey);
        sortBtn.label.text = Lang.T(SortNames[sort]);
        sortBtn.SetColor(sort > 0 ? Gui.Gold : Gui.Grey);

        ownedBtn.label.text = Lang.T("Mes cartes");
        ownedBtn.SetColor(ownedOnly ? Gui.Gold : Gui.Grey);

        emptyText.gameObject.SetActive(list.Count == 0);
        foreach (var o in pageObjects) o.SetActive(!OnShelves);
        shelvesScroll.gameObject.SetActive(OnShelves);
        foreach (var s in shelves) s.Clear();
        if (OnShelves) { ClearPage(); BuildShelves(animate); }
        else BuildPage(0, animate);
    }

    void ClearPage() { if (page != null) { ReleasePage(page); page = null; } }

    // ---------- Étagères ----------

    void BuildShelves(bool animate)
    {
        Canvas.ForceUpdateCanvases();   // tailles justes, même au premier affichage
        bool top = animate || shelvesToTop;
        shelvesToTop = false;
        float y = 0f;
        foreach (var s in shelves)
        {
            s.cards.Clear();
            foreach (var c in list) if (c.rarity == s.Rarity) s.cards.Add(c);
            s.Refresh(this, top, animate);
            if (s.cards.Count == 0) continue;
            s.rt.anchoredPosition = new Vector2(0f, -y);
            y += s.rt.sizeDelta.y;
        }
        var content = shelvesScroll.content;
        content.sizeDelta = new Vector2(0f, y);
        shelvesScroll.StopMovement();
        float max = Mathf.Max(0f, y - shelvesScroll.viewport.rect.height);
        content.anchoredPosition = new Vector2(0f, top ? 0f : Mathf.Clamp(content.anchoredPosition.y, 0f, max));
        UpdateShelves();
    }

    // Seules les étagères visibles ont des cases (On Value Changed du défilement vertical)
    public void UpdateShelves()
    {
        float top = shelvesScroll.content.anchoredPosition.y, bottom = top + shelvesScroll.viewport.rect.height;
        foreach (var s in shelves)
        {
            if (s.cards.Count == 0) continue;
            float y = -s.rt.anchoredPosition.y;
            s.SetInView(y < bottom && y + s.rt.sizeDelta.y > top);
        }
    }

    public void KeepPhotos() { foreach (var s in shelves) s.KeepPhotos(); }

    // Ouvre la vitrine sur une carte, avec les autres cartes affichées autour (dans l'ordre de l'écran).
    // À la fermeture, tout est redessiné : la vitrine a pu faire oublier les photos des cases (40 au maximum).
    void OpenCard(CardDef card)
    {
        var all = list;
        if (OnShelves) { all = new List<CardDef>(); foreach (var s in shelves) all.AddRange(s.cards); }
        detailPopup.Open(new List<CardDef>(all), all.IndexOf(card), () => RefreshAll(false), HyperAlbum, NormalOnly);
    }

    // ---------- Cases (réserve commune aux étagères et aux pages) ----------

    public CollectionCell TakeCell(Transform parent, CardDef card, bool strip)
    {
        var cell = cellPool.Count > 0 ? cellPool.Pop() : Palette.Apply(Instantiate(cellPrefab, parent, false));
        cell.transform.SetParent(parent, false);
        cell.gameObject.SetActive(true);
        cell.name = "Cell_" + card.Number;
        cell.rt.anchorMin = cell.rt.anchorMax = Vector2.one * 0.5f;
        Tween.Scale(cell.rt, 1f, 0f);   // arrête les anciens tweens de la case réutilisée et remet l'échelle à 1
        Tween.Move(cell.rt, cell.rt.anchoredPosition, 0f);
        cell.Setup(card, cardPrefab, () => OpenCard(card), HyperAlbum, strip, NormalOnly);
        return cell;
    }

    public void ReleaseCell(CollectionCell cell)
    {
        if (cellPool.Count >= PerPage * 3) { Destroy(cell.gameObject); return; }   // assez en réserve
        cell.gameObject.SetActive(false);
        cell.transform.SetParent(transform, false);
        cellPool.Push(cell);
    }

    // ---------- Pages ----------

    // Change de page ; dir = 1 (suivante, arrive par la droite) ou -1 (précédente)
    bool GoTo(int target, int dir)
    {
        target = Mathf.Clamp(target, 0, PageCount - 1);
        if (target == pageIndex) { Sfx.Error(); Juice.Shake(0.05f); return false; }
        pageIndex = target;
        Sfx.Whoosh(1.4f);
        BuildPage(dir, false);
        return true;
    }

    void BuildPage(int dir, bool pop)
    {
        var old = page;
        page = Gui.Rect("Page", area).Stretch();

        var grid = Gui.Rect("GridScale", page).Stretch();
        gridScale = grid;
        FitGrid();

        int start = pageIndex * PerPage;
        for (int k = 0; k < PerPage && start + k < list.Count; k++)
        {
            int col = k % Cols, row = k / Cols;
            var card = list[start + k];
            var holder = TakeCell(grid, card, true).rt;
            holder.anchoredPosition = new Vector2((col - 1) * (CellW + GapX), (1 - row) * (CellH + GapY));
            if (pop)
            {
                holder.localScale = Vector3.zero;
                Tween.Scale(holder, 1f, 0.5f, Ease.OutCubic, k * 0.03f);
                Vector2 place = holder.anchoredPosition;   // les cartes arrivent du fond, depuis le centre
                holder.anchoredPosition = Vector2.zero;
                Tween.Move(holder, place, 0.5f, Ease.OutCubic, k * 0.03f);
            }
        }

        pageText.text = Lang.F("Page {0} / {1}", pageIndex + 1, PageCount);
        Tween.Punch(pageText.rectTransform, 0.12f, 0.3f);

        if (old != null)
        {
            if (dir == 0) ReleasePage(old);
            else
            {
                float w = area.rect.width + 80f;
                Tween.Move(old, new Vector2(-dir * w, 0f), 0.3f, Ease.OutCubic, 0f, () => ReleasePage(old));
                page.anchoredPosition = new Vector2(dir * w + (old.anchoredPosition.x), 0f);
                Tween.Move(page, Vector2.zero, 0.3f, Ease.OutCubic);
            }
        }
    }

    // Range les cases de la page dans la réserve (désactivées), puis détruit la page vide
    void ReleasePage(RectTransform p)
    {
        foreach (var cell in p.GetComponentsInChildren<CollectionCell>(true)) ReleaseCell(cell);
        Destroy(p.gameObject);
    }

    // Adapte la taille de la grille à la zone. Refait si la zone change de taille
    // (ex. la SafeArea se règle juste après l'ouverture de l'écran : sinon la grille dépassait en haut et en bas).
    void FitGrid()
    {
        const float gridW = Cols * CellW + (Cols - 1) * GapX, gridH = Rows * CellH + (Rows - 1) * GapY;
        fitSize = area.rect.size;
        float fit = (fitSize.x > 0f && fitSize.y > 0f) ? Mathf.Min(1.25f, fitSize.x / gridW, fitSize.y / gridH) : 1f;
        gridScale.localScale = Vector3.one * fit;
    }

    void LateUpdate()
    {
        if (gridScale != null && area.rect.size != fitSize) FitGrid();
    }

    // ---------- Swipe pour tourner les pages ----------

    public void OnBeginDrag(PointerEventData e) { dragging = true; dragX = 0f; }

    public void OnDrag(PointerEventData e)
    {
        if (!dragging || page == null) return;
        dragX += e.delta.x / GameManager.I.canvas.scaleFactor;
        bool canGo = dragX < 0f ? pageIndex < PageCount - 1 : pageIndex > 0;
        page.anchoredPosition = new Vector2(canGo ? dragX : dragX * 0.3f, 0f); // effet élastique au bout
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (!dragging) return;
        dragging = false;
        bool moved = false;
        if (Mathf.Abs(dragX) > SwipeThreshold)
        {
            int dir = dragX < 0f ? 1 : -1;
            int target = pageIndex + dir;
            if (target >= 0 && target < PageCount) moved = GoTo(target, dir);
        }
        if (!moved && page != null) Tween.Move(page, Vector2.zero, 0.35f, Ease.OutBack);
        dragX = 0f;
    }
}
