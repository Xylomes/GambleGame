using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Album de collection paginé (9 cartes par page) :
// progression, filtres par rareté, filtre "mes cartes", pages qu'on tourne au swipe ou avec les flèches.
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
    [Header("Boutons")]
    [SerializeField] JuicyButton ownedBtn;
    [Tooltip("Bouton qui change d'album : grand album (toutes les cartes), puis un album par set")]
    [SerializeField] JuicyButton setBtn;
    [Tooltip("Champ de recherche par nom : son On Value Changed appelle SetSearch")]
    [SerializeField] InputField searchField;
    [Tooltip("Filtres : TOUT, puis une puce par rareté")]
    [SerializeField] JuicyButton[] chips;
    [SerializeField] CardDetailPopup detailPopup;

    RectTransform page;
    readonly List<CardDef> list = new List<CardDef>(); // cartes affichées (après filtres)

    string search = "";      // recherche par nom (vide = pas de recherche)
    static readonly System.Globalization.CompareInfo Compare = System.Globalization.CultureInfo.InvariantCulture.CompareInfo;
    int setIndex = -1;        // -1 = grand album (toutes les cartes), sinon index dans CardDatabase.Sets
    int filter = -1;          // -1 = toutes les raretés
    bool ownedOnly;           // n'afficher que les cartes possédées
    int pageIndex;
    float dragX;
    bool dragging;

    int PageCount => Mathf.Max(1, (list.Count + PerPage - 1) / PerPage);
    float BarWidth => barBg.rect.width;

    protected override void OnShow()
    {
        setIndex = -1;
        search = "";
        if (searchField != null) searchField.SetTextWithoutNotify("");
        filter = -1;
        ownedOnly = false;
        pageIndex = 0;
        dragging = false;
        detailPopup.gameObject.SetActive(false);
        if (page != null) { Destroy(page.gameObject); page = null; }
        barFill.sizeDelta = Vector2.zero;
        RefreshAll(true);
    }

    // ---------- Actions des boutons (réglées dans l'Inspector) ----------

    public void SetFilter(int f) { if (filter == f) return; filter = f; pageIndex = 0; RefreshAll(true); }
    public void NextSet() { setIndex = setIndex + 1 >= CardDatabase.Sets.Count ? -1 : setIndex + 1; pageIndex = 0; RefreshAll(true); }
    public void SetSearch(string s) { s = s.Trim(); if (s == search) return; search = s; pageIndex = 0; RefreshAll(false); }
    public void ToggleOwnedOnly() { ownedOnly = !ownedOnly; pageIndex = 0; RefreshAll(true); }
    public void Back() => GameManager.I.Show<HomeScreen>();
    public void PreviousPage() => GoTo(pageIndex - 1, -1);
    public void NextPage() => GoTo(pageIndex + 1, 1);
    public void Back10Pages() => GoTo(pageIndex - 10, -1);
    public void Forward10Pages() => GoTo(pageIndex + 10, 1);

    // Recalcule la liste filtrée, l'en-tête, les filtres, et reconstruit la page courante
    void RefreshAll(bool animate)
    {
        var d = Save.Data;
        list.Clear();
        var album = setIndex < 0 ? CardDatabase.All : CardDatabase.InSet(CardDatabase.Sets[setIndex]);
        foreach (var c in album)
        {
            if (filter >= 0 && (int)c.rarity != filter) continue;
            if (ownedOnly && Save.Owned(c.id) == 0) continue;
            // sans tenir compte des majuscules ni des accents : "eris" trouve "Éris"
            if (search.Length > 0 && Compare.IndexOf(c.name, search, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) < 0) continue;
            list.Add(c);
        }
        pageIndex = Mathf.Clamp(pageIndex, 0, PageCount - 1);

        int owned = 0, total = album.Count;
        var ownedOfRarity = new int[RarityInfo.Count];
        var countOfRarity = new int[RarityInfo.Count];
        foreach (var c in album)
        {
            countOfRarity[(int)c.rarity]++;
            if (Save.Owned(c.id) > 0) { owned++; ownedOfRarity[(int)c.rarity]++; }
        }
        setBtn.label.text = setIndex < 0 ? "TOUTES LES CARTES" : CardDatabase.Sets[setIndex];
        progressText.text = owned + " / " + total + " cartes   ·   " + (100f * owned / total).ToString("0.0") + "%";
        dustText.text = d.dust.ToString();
        float from = animate ? 0f : barFill.sizeDelta.x, to = BarWidth * owned / total;
        Tween.Run(barFill, Tween.ChOther, 0.9f, Ease.OutCubic, k => barFill.sizeDelta = new Vector2(Mathf.Lerp(from, to, k), 0f), null, animate ? 0.2f : 0f);

        for (int i = 0; i < chips.Length; i++)
        {
            int r = i - 1;
            if (r >= 0) chips[i].label.text = ownedOfRarity[r] + "/" + countOfRarity[r];
            bool sel = r == filter;
            chips[i].baseScale = sel ? 1.08f : 0.94f;
            chips[i].GetComponent<CanvasGroup>().alpha = sel ? 1f : 0.55f;
            Tween.Scale(chips[i].transform, chips[i].baseScale, 0.3f, Ease.OutBack);
        }

        ownedBtn.label.text = ownedOnly ? "TOUTES" : "MES CARTES";
        ownedBtn.SetColor(ownedOnly ? Gui.Gold : Gui.Grey);

        emptyText.gameObject.SetActive(list.Count == 0);
        BuildPage(0, animate);
    }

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

        // Adapte la taille de la grille à l'écran
        float gridW = Cols * CellW + (Cols - 1) * GapX, gridH = Rows * CellH + (Rows - 1) * GapY;
        var size = area.rect.size;
        float fit = (size.x > 0f && size.y > 0f) ? Mathf.Min(1.15f, size.x / gridW, size.y / gridH) : 1f;
        var grid = Gui.Rect("GridScale", page).Stretch();
        grid.localScale = Vector3.one * fit;

        int start = pageIndex * PerPage;
        for (int k = 0; k < PerPage && start + k < list.Count; k++)
        {
            int col = k % Cols, row = k / Cols;
            var card = list[start + k];
            var cell = Instantiate(cellPrefab, grid, false);
            cell.name = "Cell_" + card.Number;
            var holder = cell.rt;
            holder.anchoredPosition = new Vector2((col - 1) * (CellW + GapX), (1 - row) * (CellH + GapY));
            cell.Setup(card, cardPrefab, () => detailPopup.Open(card, () => RefreshAll(false)));
            if (pop)
            {
                holder.localScale = Vector3.zero;
                Tween.Scale(holder, 1f, 0.35f, Ease.OutBack, k * 0.03f);
            }
        }

        pageText.text = "Page " + (pageIndex + 1) + " / " + PageCount;
        Tween.Punch(pageText.rectTransform, 0.12f, 0.3f);

        if (old != null)
        {
            if (dir == 0) Destroy(old.gameObject);
            else
            {
                float w = area.rect.width + 80f;
                Tween.Move(old, new Vector2(-dir * w, 0f), 0.3f, Ease.OutCubic, 0f, () => Destroy(old.gameObject));
                page.anchoredPosition = new Vector2(dir * w + (old.anchoredPosition.x), 0f);
                Tween.Move(page, Vector2.zero, 0.3f, Ease.OutCubic);
            }
        }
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
