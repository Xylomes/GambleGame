using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Album de collection paginé (9 cartes par page) :
// progression, filtres par rareté, filtre "mes cartes", pages qu'on tourne au swipe ou avec les flèches.
public class CollectionScreen : GameScreen, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    const float BarWidth = 800f;
    const float CellW = 264f, CellH = 370f, GapX = 24f, GapY = 20f;
    const int Cols = 3, Rows = 3, PerPage = Cols * Rows;
    const float SwipeThreshold = 140f;

    RectTransform area, page, barFill;
    Text progressText, dustText, pageText, emptyText;
    JuicyButton ownedBtn;
    readonly List<JuicyButton> chips = new List<JuicyButton>();
    readonly List<CardDef> list = new List<CardDef>(); // cartes affichées (après filtres)

    int filter = -1;          // -1 = toutes les raretés
    bool ownedOnly;           // n'afficher que les cartes possédées
    int pageIndex;
    float dragX;
    bool dragging;

    int PageCount => Mathf.Max(1, (list.Count + PerPage - 1) / PerPage);

    public override void Init()
    {
        var title = Gui.Txt("Title", rt, "COLLECTION", 76, Color.white);
        title.rectTransform.Place(0f, -140f, 1000f, 100f, 0.5f, 1f);
        title.Shadowed(5f, 0.6f);

        progressText = Gui.Txt("Progress", rt, "", 34, new Color(0.85f, 0.85f, 1f));
        progressText.rectTransform.Place(0f, -210f, 1000f, 50f, 0.5f, 1f);

        var barBg = Gui.Img("BarBg", rt, Proc.Rounded, new Color(1f, 1f, 1f, 0.12f));
        barBg.pixelsPerUnitMultiplier = 3f;
        barBg.rectTransform.Place(0f, -260f, BarWidth, 28f, 0.5f, 1f);
        var fill = Gui.Img("Fill", barBg.transform, Proc.Rounded, new Color(0.7f, 0.5f, 1f));
        fill.pixelsPerUnitMultiplier = 3f;
        fill.material = Proc.Hdr(1.4f);
        barFill = fill.rectTransform;
        barFill.anchorMin = Vector2.zero; barFill.anchorMax = new Vector2(0f, 1f); barFill.pivot = new Vector2(0f, 0.5f);
        barFill.anchoredPosition = Vector2.zero; barFill.sizeDelta = Vector2.zero;

        dustText = Gui.DustCounter(rt);
        ((RectTransform)dustText.transform.parent).anchoredPosition = new Vector2(-150f, -55f);

        BuildChips();

        // Zone des cartes (masquée : la page qui glisse ne déborde pas)
        area = Gui.Rect("Grid", rt).Stretch(20f, 370f, 20f, 400f);
        var hit = area.gameObject.AddComponent<Image>();
        hit.color = new Color(0f, 0f, 0f, 0f);
        area.gameObject.AddComponent<RectMask2D>();
        emptyText = Gui.Txt("Empty", area, "Aucune carte ici pour l'instant…\nOuvre des boosters !", 40, new Color(1f, 1f, 1f, 0.5f));
        emptyText.rectTransform.Stretch();

        BuildNav();

        ownedBtn = Gui.Button(rt, "MES CARTES", Gui.Grey, 420f, 120f, 40);
        ownedBtn.RT.Place(-250f, 110f, 420f, 120f, 0.5f, 0f);
        ownedBtn.onClick = () => { ownedOnly = !ownedOnly; pageIndex = 0; RefreshAll(true); };

        var back = Gui.Button(rt, "RETOUR", Gui.Purple, 420f, 120f, 44);
        back.RT.Place(250f, 110f, 420f, 120f, 0.5f, 0f);
        back.onClick = () => GameManager.I.Show<HomeScreen>();

        RefreshAll(true);
    }

    void BuildChips()
    {
        var row = Gui.Rect("Chips", rt).Place(0f, -340f, 1040f, 90f, 0.5f, 1f);
        for (int i = -1; i < RarityInfo.Count; i++)
        {
            int f = i;
            Color col = i < 0 ? new Color(0.5f, 0.5f, 0.7f) : RarityInfo.Colors[i];
            var chip = Gui.Button(row, i < 0 ? "TOUT" : "", Color.Lerp(col, Color.black, 0.25f), 160f, 84f, 30);
            chip.RT.Place(-425f + (i + 1) * 170f, 0f, 160f, 84f);
            if (i >= 0)
            {
                var ic = Gui.Img("Icon", chip.RT, Proc.Sparkle, Color.white);
                ic.rectTransform.Place(-52f, 2f, 48f, 48f);
                chip.label.rectTransform.offsetMin = new Vector2(30f, 0f);
                chip.label.fontSize = 22;
            }
            chip.onClick = () => { if (filter == f) return; filter = f; pageIndex = 0; RefreshAll(true); };
            chip.gameObject.AddComponent<CanvasGroup>();
            chips.Add(chip);
        }
    }

    void BuildNav()
    {
        const float y = 290f;
        NavButton("<<", -440f, y, () => GoTo(pageIndex - 10, -1));
        NavButton("<", -305f, y, () => GoTo(pageIndex - 1, -1));
        NavButton(">", 305f, y, () => GoTo(pageIndex + 1, 1));
        NavButton(">>", 440f, y, () => GoTo(pageIndex + 10, 1));
        pageText = Gui.Txt("Page", rt, "", 36, Color.white);
        pageText.rectTransform.Place(0f, y, 420f, 80f, 0.5f, 0f);
    }

    void NavButton(string label, float x, float y, System.Action action)
    {
        var b = Gui.Button(rt, label, Gui.Purple, 120f, 100f, 46);
        b.RT.Place(x, y, 120f, 100f, 0.5f, 0f);
        b.onClick = action;
    }

    // Recalcule la liste filtrée, l'en-tête, les filtres, et reconstruit la page courante
    void RefreshAll(bool animate)
    {
        var d = Save.Data;
        list.Clear();
        foreach (var c in CardDatabase.All)
        {
            if (filter >= 0 && (int)c.rarity != filter) continue;
            if (ownedOnly && Save.Owned(c.id) == 0) continue;
            list.Add(c);
        }
        pageIndex = Mathf.Clamp(pageIndex, 0, PageCount - 1);

        int owned = Save.UniqueOwned, total = CardDatabase.Count;
        progressText.text = owned + " / " + total + " cartes   ·   " + (100f * owned / total).ToString("0.0") + "%";
        dustText.text = d.dust.ToString();
        float from = animate ? 0f : barFill.sizeDelta.x, to = BarWidth * owned / total;
        Tween.Run(barFill, Tween.ChOther, 0.9f, Ease.OutCubic, k => barFill.sizeDelta = new Vector2(Mathf.Lerp(from, to, k), 0f), null, animate ? 0.2f : 0f);

        for (int i = 0; i < chips.Count; i++)
        {
            int r = i - 1;
            if (r >= 0) chips[i].label.text = Save.UniqueOwnedOfRarity((Rarity)r) + "/" + CardDatabase.OfRarity((Rarity)r).Count;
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
            var holder = Gui.Rect("Cell", grid);
            holder.sizeDelta = new Vector2(CellW, CellH);
            holder.anchoredPosition = new Vector2((col - 1) * (CellW + GapX), (1 - row) * (CellH + GapY));
            BuildCell(holder, list[start + k]);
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

    void BuildCell(RectTransform holder, CardDef card)
    {
        var hit = holder.gameObject.AddComponent<Image>();
        hit.color = new Color(0f, 0f, 0f, 0f);
        var d = Save.Data;
        int count = d.counts[card.id], prism = d.prismCounts[card.id];
        if (count + prism > 0)
        {
            var cv = CardView.Create(holder, card, prism > 0, true);
            cv.rt.localScale = Vector3.one * (CellW / CardView.W);
            if (count + prism > 1)
            {
                var b = Gui.Img("Count", holder, Proc.Circle, new Color(0.1f, 0.08f, 0.25f, 0.95f));
                b.rectTransform.Place(CellW * 0.5f - 28f, -CellH * 0.5f + 28f, 72f, 72f);
                var bt = Gui.Txt("T", b.transform, "x" + (count + prism), 28, Color.white);
                bt.rectTransform.Stretch();
            }
        }
        else BuildSilhouette(holder, card);

        var btn = holder.gameObject.AddComponent<JuicyButton>();
        btn.onClick = () => CardDetailPopup.Open(card, () => RefreshAll(false));
    }

    static void BuildSilhouette(RectTransform holder, CardDef card)
    {
        Color rc = RarityInfo.GetColor(card.rarity);
        var border = Gui.Img("Border", holder, Proc.Rounded, new Color(rc.r, rc.g, rc.b, 0.3f));
        border.pixelsPerUnitMultiplier = 1.6f;
        border.rectTransform.Stretch(-3f, -3f, -3f, -3f);
        var bg = Gui.Img("Missing", holder, Proc.Rounded, new Color(0.07f, 0.08f, 0.18f, 0.95f));
        bg.pixelsPerUnitMultiplier = 1.6f;
        bg.rectTransform.Stretch();
        var q = Gui.Txt("Q", holder, "?", 140, new Color(1f, 1f, 1f, 0.15f));
        q.rectTransform.Stretch();
        var num = Gui.Txt("Num", holder, "#" + card.Number.ToString("00"), 30, new Color(1f, 1f, 1f, 0.35f));
        num.rectTransform.Place(0f, -CellH * 0.5f + 40f, CellW, 50f);
        int r = (int)card.rarity;
        for (int k = 0; k <= r; k++)
        {
            var st = Gui.Img("Star", holder, Proc.Sparkle, new Color(rc.r, rc.g, rc.b, 0.5f));
            st.rectTransform.Place((k - r * 0.5f) * 30f, CellH * 0.5f - 40f, 34f, 34f);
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
