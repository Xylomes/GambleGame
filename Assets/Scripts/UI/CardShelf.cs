using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Une étagère de la collection : toutes les cartes d'une rareté, qu'on fait glisser de côté.
// Mise en page : CollectionScreen/Étagères/.../Étagère_* de la scène (plus c'est rare, plus cardWidth est grand).
// Seules les cases visibles existent (l'étagère Poussière a plus de 300 cartes) ; elles viennent de la réserve de CollectionScreen.
public class CardShelf : MonoBehaviour
{
    const float Gap = 26f;          // à l'échelle des cases (CollectionCell.W)
    const float SidePixels = 122f;  // l'étagère dépasse de 80 de chaque côté de l'écran

    [SerializeField] Rarity rarity;
    [SerializeField] float cardWidth = 300f;
    [SerializeField] Text countText;
    [SerializeField] ScrollRect scroll;

    public Rarity Rarity => rarity;
    public RectTransform rt => (RectTransform)transform;
    public readonly List<CardDef> cards = new List<CardDef>();

    readonly Dictionary<int, CollectionCell> shown = new Dictionary<int, CollectionCell>();
    readonly List<int> gone = new List<int>();
    CollectionScreen screen;
    bool inView, pop;

    float Scale => cardWidth / CollectionCell.W;
    float Side => SidePixels / Scale;
    const float Step = CollectionCell.W + Gap;

    void Awake() => scroll.onValueChanged.AddListener(_ => UpdateCells());

    // Range toutes les cases : à appeler avant de changer "cards"
    public void Clear()
    {
        foreach (var c in shown.Values) screen.ReleaseCell(c);
        shown.Clear();
        inView = false;
    }

    // "cards" vient d'être rempli
    public void Refresh(CollectionScreen s, bool toStart, bool animate)
    {
        screen = s; pop = animate;
        gameObject.SetActive(cards.Count > 0);
        int owned = 0;
        foreach (var c in cards) if (Save.Owned(c.id) > 0) owned++;
        countText.text = owned + " / " + cards.Count;
        var content = scroll.content;
        content.localScale = Vector3.one * Scale;
        content.sizeDelta = new Vector2(2f * Side + cards.Count * Step - Gap, content.sizeDelta.y);
        scroll.StopMovement();
        float min = Mathf.Min(0f, scroll.viewport.rect.width - content.sizeDelta.x * Scale);
        content.anchoredPosition = new Vector2(toStart ? 0f : Mathf.Clamp(content.anchoredPosition.x, min, 0f), 0f);
    }

    // L'étagère est-elle dans la partie visible de la page ?
    public void SetInView(bool visible)
    {
        if (visible == inView) return;
        inView = visible;
        UpdateCells();
        pop = false;
    }

    void UpdateCells()
    {
        if (screen == null) return;
        int first = 0, last = -1;
        if (inView)
        {
            float left = -scroll.content.anchoredPosition.x / Scale - Side;
            first = Mathf.Max(0, Mathf.FloorToInt((left + Gap) / Step));
            last = Mathf.Min(cards.Count - 1, Mathf.FloorToInt((left + scroll.viewport.rect.width / Scale) / Step));
        }
        gone.Clear();
        foreach (var k in shown.Keys) if (k < first || k > last) gone.Add(k);
        foreach (int k in gone) { screen.ReleaseCell(shown[k]); shown.Remove(k); }
        bool added = false;
        for (int i = first; i <= last; i++)
        {
            if (shown.ContainsKey(i)) continue;
            var card = cards[i];
            var cell = shown[i] = screen.TakeCell(scroll.content, card, false);
            var r = cell.rt;
            r.anchorMin = r.anchorMax = new Vector2(0f, 0.5f);
            r.anchoredPosition = new Vector2(Side + i * Step + CollectionCell.W * 0.5f, -CollectionCell.StripH * 0.5f);   // sans bandeau : la carte est au milieu
            if (pop) { r.localScale = Vector3.zero; Tween.Scale(r, 1f, 0.45f, Ease.OutCubic, (i - first) * 0.04f); }
            added = true;
        }
        if (added) screen.KeepPhotos();
    }

    // Proc.Photo ne garde que 40 photos : on redemande celles des cartes visibles
    public void KeepPhotos() { foreach (int i in shown.Keys) if (Save.Owned(cards[i].id) > 0) Proc.KeepPhoto(cards[i]); }
}
