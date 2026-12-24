using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Choix du paquet de 10 cartes avant une partie de Conquête (niveau choisi sur la carte du ciel ou dans la tour) : ton paquet en haut, tes cartes en bas (par pages).
// Toucher une carte l'ajoute ou l'enlève. Filtres : prix en énergie, et lieu où la carte gagne un bonus.
// Mise en page : objet Canvas/World/SafeArea/Screens/DeckScreen de la scène.
public class DeckScreen : GameScreen
{
    const int Cols = 5;

    [SerializeField] Text title, countText, tipText, pageText, emptyText;
    [SerializeField] ConquestTile[] deckTiles = new ConquestTile[Conquest.DeckSize];
    [SerializeField] JuicyButton[] costBtns;            // prix 1 à 5
    [SerializeField] JuicyButton placeBtn, fightBtn;
    [SerializeField] RectTransform pickArea;            // tes cartes (ConquestTile créées ici)
    [SerializeField] ConquestTile tilePrefab;
    [SerializeField] Vector2 pickCell = new Vector2(200f, 262f);
    [Header("Fenêtre qui annonce la règle spéciale d'un boss")]
    [SerializeField] CanvasGroup bossPanel;
    [SerializeField] RawImage bossPhoto;
    [SerializeField] AspectRatioFitter bossFitter;
    [SerializeField] Text bossName, ruleName, ruleText;
    [SerializeField] Color costOn = new Color(0.18f, 0.48f, 0.88f);

    List<ConquestCard> owned;
    readonly List<ConquestCard> deck = new List<ConquestCard>();
    readonly List<ConquestTile> cells = new List<ConquestTile>();
    int page, cost, place;   // cost 0 et place 0 = pas de filtre

    protected override void OnShow()
    {
        owned = BattleBots.OwnedCards().ConvertAll(t => new ConquestCard { card = t }).OrderByDescending(c => c.Power).ToList();
        deck.Clear();
        if (Save.Data.tutorial != Tutorial.ConquestStep)   // tuto : paquet conseillé (il faut une carte jouable au 1er tour)
            foreach (var key in Save.Data.deck)
            {
                var c = owned.Find(o => o.card.card.key == key);
                if (c != null && deck.Count < Conquest.DeckSize) deck.Add(c);
            }
        if (deck.Count == 0) Suggest();
        page = cost = place = 0;
        title.text = ConquestScreen.LevelName;
        ShowRule();
        for (int i = 0; i < deckTiles.Length; i++)
        {
            int n = i;
            deckTiles[i].button.onClick = () => { if (n < deck.Count) Toggle(deck[n]); };
        }
        for (int i = 0; i < costBtns.Length; i++)
        {
            int c = i + 1;
            costBtns[i].onClick = () => { cost = cost == c ? 0 : c; page = 0; Refresh(); };
        }
        Refresh();
    }

    void ShowRule()
    {
        int rule = (int)ConquestScreen.Rule;
        bossPanel.gameObject.SetActive(rule > 0);
        if (rule == 0) return;
        var boss = ConquestScreen.Boss;
        Proc.RequestArt(boss, bossPhoto);
        bossFitter.aspectRatio = boss.ratio;
        bossPhoto.rectTransform.pivot = new Vector2(0.5f, boss.kind == 7 ? 1f : 0.5f);   // astronautes : garder le visage
        bossName.text = boss.name;
        ruleName.text = Lang.T(Conquest.RuleNames[rule]);
        ruleText.text = Lang.T(Conquest.RuleTexts[rule]);
        bossPanel.alpha = 0f;
        Tween.Fade(bossPanel, 1f, 0.25f);
        var frame = bossPanel.transform.GetChild(0);
        frame.localScale = Vector3.one * 0.85f;
        Tween.Scale(frame, 1f, 0.35f, Ease.OutBack);
        Sfx.Power();
    }

    void Suggest()
    {
        deck.Clear();
        foreach (var t in Conquest.RandomDeck(owned.ConvertAll(c => c.card), new System.Random(), true)) deck.Add(owned.Find(c => c.card.card == t.card));
    }

    void Refresh()
    {
        // Les moins chères d'abord : on voit tout de suite si le paquet peut jouer dès le début
        var sorted = deck.OrderBy(c => c.Cost).ToList();
        deck.Clear();
        deck.AddRange(sorted);

        int missing = Conquest.DeckSize - deck.Count;
        countText.text = ConquestScreen.PlaceName + "   ·   " + Lang.F("{0} / {1} cartes", deck.Count, Conquest.DeckSize);
        fightBtn.label.text = missing == 0 ? Lang.T("Combattre") : missing == 1 ? Lang.T("Encore 1 carte") : Lang.F("Encore {0} cartes", missing);
        fightBtn.SetColor(missing == 0 ? Gui.Gold : Gui.Grey);
        tipText.text = Lang.T(missing > 0 ? "Touche une carte pour l'ajouter ou l'enlever."
            : deck.Count(c => c.Cost <= 2) < 3 ? "Ton paquet coûte cher : mets au moins 3 cartes à 1 ou 2 d'énergie."
            : deck.Count(c => c.Cost >= 4) < 2 ? "Ton paquet manque de force : mets au moins 2 cartes à 4 ou 5 d'énergie."
            : "Ton paquet est équilibré.");
        for (int i = 0; i < costBtns.Length; i++) costBtns[i].SetColor(cost == 0 || cost == i + 1 ? costOn : Gui.Grey);
        placeBtn.label.text = place == 0 ? Lang.T("Toutes les cartes") : Lang.F("Bonus : {0}", Lang.T(Conquest.AllPlaces[place - 1].name));

        // Pages : 3 à 4 rangées selon la hauteur de l'écran
        var list = owned.FindAll(c => (cost == 0 || c.Cost == cost) && (place == 0 || Conquest.AllPlaces[place - 1].Likes(c.card.card)));
        int rows = Mathf.Clamp(Mathf.RoundToInt(pickArea.rect.height / pickCell.y), 2, 4), perPage = rows * Cols;
        int pages = Mathf.Max(1, (list.Count + perPage - 1) / perPage);
        page = (page + pages) % pages;
        pageText.text = (page + 1) + " / " + pages;
        emptyText.gameObject.SetActive(list.Count == 0);
        var shown = list.Skip(page * perPage).Take(perPage).ToList();

        // Garde les photos déjà à l'écran (cache de 40, voir Proc.KeepPhoto) avant d'en demander d'autres
        foreach (var c in deck) Proc.KeepPhoto(c.card.card);
        foreach (var c in shown) Proc.KeepPhoto(c.card.card);
        for (int i = 0; i < deckTiles.Length; i++) Show(deckTiles[i], i < deck.Count ? deck[i] : null, true);

        float rowH = Mathf.Min(pickCell.y, pickArea.rect.height / rows);
        for (int k = 0; k < Mathf.Max(shown.Count, cells.Count); k++)
        {
            if (k == cells.Count)
            {
                int n = cells.Count;
                cells.Add(Palette.Apply(Instantiate(tilePrefab, pickArea, false)));
                cells[n].button.onClick = () => Toggle(cells[n].Card);
            }
            cells[k].rt.sizeDelta = new Vector2(pickCell.x - 12f, rowH - 12f);
            cells[k].rt.anchoredPosition = new Vector2((k % Cols - (Cols - 1) / 2f) * pickCell.x, ((rows - 1) / 2f - k / Cols) * rowH);
            var c = k < shown.Count ? shown[k] : null;
            Show(cells[k], c, !deck.Contains(c));   // assombrie si elle est déjà dans le paquet
        }
    }

    static void Show(ConquestTile t, ConquestCard c, bool bright) => t.Show(c, c != null ? c.Power : 0, c != null ? c.Cost : 0, bright);

    void Toggle(ConquestCard c)
    {
        if (deck.Remove(c)) Sfx.Whoosh(1.5f);
        else if (deck.Count < Conquest.DeckSize) { deck.Add(c); Sfx.Click(); }
        else { Sfx.Error(); tipText.text = Lang.T("Ton paquet est plein : enlève d'abord une carte."); Tween.Punch(tipText.rectTransform, 0.1f, 0.3f); return; }
        SaveDeck();
        Refresh();
        if (deck.Contains(c) && deck.Count < Conquest.DeckSize) tipText.text = c.card.card.name + "  ·  " + Lang.T(Conquest.PowerNames[(int)c.Kind]) + " : " + Lang.T(Conquest.PowerTexts[(int)c.Kind]);
    }

    void SaveDeck()
    {
        Save.Data.deck = deck.ConvertAll(c => c.card.card.key);
        Save.Write();
    }

    // ---------- Actions des boutons (réglées dans l'Inspector) ----------

    public void SuggestDeck() { Suggest(); Sfx.Ding(); SaveDeck(); Refresh(); }
    public void NextPlace() { place = (place + 1) % (Conquest.AllPlaces.Length + 1); page = 0; Refresh(); }
    public void PrevPage() { page--; Sfx.Whoosh(1.4f); Refresh(); }
    public void NextPage() { page++; Sfx.Whoosh(1.4f); Refresh(); }

    public void CloseRule() => bossPanel.gameObject.SetActive(false);

    public void Fight()
    {
        if (deck.Count < Conquest.DeckSize) { fightBtn.Wiggle(); return; }
        if (Save.Data.deck.Count == 0) SaveDeck();
        ConquestScreen.deck = deck.ConvertAll(c => c.card);
        Tween.Delay(this, 0.15f, () => GameManager.I.Show<ConquestScreen>());
    }

    public void Back()
    {
        if (ConquestScreen.InTower) GameManager.I.Show<TowerScreen>();
        else GameManager.I.Show<SkyMapScreen>();
    }
}
