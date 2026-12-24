using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Un lieu de Conquête à l'écran : tes cartes à gauche, celles de l'adversaire à droite, et entre les deux
// une planète entourée d'un anneau qui montre qui gagne (doré = toi, rouge = l'adversaire).
public class ConquestLane : MonoBehaviour
{
    public JuicyButton button;
    [SerializeField] Image highlight;                 // ton côté, quand la carte choisie peut y aller
    [SerializeField] RectTransform disc;
    [SerializeField] Image ring, ringMine, halo;
    [SerializeField] RawImage photo;
    [SerializeField] AspectRatioFitter photoFitter;
    [SerializeField] Text title, hint, myScore, enemyScore, myGain, enemyGain;
    [SerializeField] Image[] logos = new Image[2];   // sous la planète : types de cartes qui gagnent des points ici (même icône que sur les cartes)
    [SerializeField] Sprite rarityIcon;               // logo d'un lieu qui aime une rareté
    [SerializeField] RectTransform mySide, enemySide;
    [SerializeField] ConquestTile[] mine = new ConquestTile[Conquest.MaxPerPlace], enemies = new ConquestTile[Conquest.MaxPerPlace];
    [SerializeField] Color goodColor = new Color(0.48f, 0.85f, 0.64f), foeColor = new Color(1f, 0.35f, 0.25f), idleColor = new Color(0.2f, 0.21f, 0.25f);
    [SerializeField] Vector2 maxCard = new Vector2(205f, 285f);
    [SerializeField] float flyTime = 0.18f;

    int place, shownMine, shownEnemy;
    float share;

    public void Setup(Conquest g, int p, System.Action<ConquestCard> touchCard)
    {
        place = p;
        shownMine = shownEnemy = 0;
        share = 0.5f;
        myScore.text = enemyScore.text = "0";
        var info = g.places[p];
        title.text = Lang.T(info.name);
        hint.text = Lang.T(info.hint) + "  <b><color=#" + ColorUtility.ToHtmlStringRGB(goodColor) + ">+" + info.bonus + "</color></b>";
        bool byKind = info.kinds.Length > 0;
        for (int i = 0; i < logos.Length; i++)
        {
            bool shown = !byKind || i < info.kinds.Length;
            logos[i].transform.parent.gameObject.SetActive(shown);
            if (!shown) continue;
            logos[i].sprite = byKind ? mine[0].IconOf(info.kinds[i]) : rarityIcon;
            logos[i].color = byKind ? Gui.Ivory : RarityInfo.GetColor((Rarity)i);   // Poussière, Lunaire
        }
        var c = CardDatabase.ByKey(info.photo);
        Proc.RequestArt(c, photo);
        photoFitter.aspectRatio = c.ratio;
        foreach (var t in mine) { var tile = t; t.Show(null, 0); t.button.onClick = () => touchCard(tile.Card); }
        foreach (var t in enemies) { var tile = t; t.Show(null, 0); t.button.onClick = () => touchCard(tile.Card); }
    }

    // from = endroit d'où part la carte qui vient d'être posée (null : elle arrive du bord)
    public void Refresh(Conquest g, ConquestCard selected, Vector3? from)
    {
        Fill(g, mine, g.Cards(0, place), mySide, selected, from);
        Fill(g, enemies, g.Cards(1, place), enemySide, selected, from);

        bool can = selected != null && selected.side == 0 && g.CanGo(selected, place);
        highlight.enabled = myGain.enabled = enemyGain.enabled = can;
        if (can)
        {
            g.Preview(selected, place, out int up, out int down);
            myGain.text = "+" + up;
            enemyGain.text = down == 0 ? "" : down.ToString();
        }

        int a = g.Total(0, place), b = g.Total(1, place);
        Count(myScore, ref shownMine, a);
        Count(enemyScore, ref shownEnemy, b);
        ringMine.enabled = a + b > 0;
        ring.color = a + b > 0 ? foeColor : idleColor;
        halo.color = a == b ? Color.clear : WithAlpha(a > b ? Gui.Gold : foeColor, 0.4f);
        float was = share, to = a + b > 0 ? a / (float)(a + b) : 0.5f;
        Tween.Run(ringMine, Tween.ChOther, 0.35f, Ease.OutCubic, k =>
        {
            share = Mathf.Lerp(was, to, k);
            ringMine.fillAmount = share;
            ringMine.transform.localEulerAngles = new Vector3(0f, 0f, share * 180f);   // l'arc reste centré de ton côté
        });
    }

    static Color WithAlpha(Color c, float a) { c.a = a; return c; }

    // Le score monte jusqu'à sa nouvelle valeur quand la carte arrive
    void Count(Text t, ref int shown, int to)
    {
        if (shown == to) return;
        int from = shown;
        shown = to;
        Tween.Run(t, Tween.ChOther, 0.25f, Ease.OutQuad, k => t.text = Mathf.RoundToInt(Mathf.Lerp(from, to, k)).ToString(), null, flyTime);
        Tween.Punch(t.transform.parent, 0.22f, 0.45f);
    }

    void Fill(Conquest g, ConquestTile[] tiles, List<ConquestCard> cards, RectTransform side, ConquestCard selected, Vector3? from)
    {
        var before = new HashSet<ConquestCard>();
        foreach (var t in tiles) if (t.Card != null) before.Add(t.Card);

        // Cartes côte à côte au milieu de ce côté ; elles se chevauchent s'il n'y a pas la place
        var r = side.rect;
        float h = Mathf.Min(maxCard.y, r.height - 20f), w = Mathf.Min(maxCard.x, h * maxCard.x / maxCard.y);
        if (cards.Count > 2) w = Mathf.Min(w, r.width / 2.1f);   // plus étroites à 3 : les noms restent lisibles
        float step = cards.Count > 1 ? Mathf.Min(w + 8f, (r.width - w) / (cards.Count - 1)) : 0f;
        for (int i = 0; i < tiles.Length; i++)
        {
            var t = tiles[i];
            var c = i < cards.Count ? cards[i] : null;
            t.rt.sizeDelta = new Vector2(w, h);
            t.Show(c, c != null ? g.Points(c) : 0, -1, true, c != null && c == selected);
            if (c == null) continue;
            var pos = new Vector2((i - (cards.Count - 1) / 2f) * step, 0f);
            if (before.Contains(c)) { Tween.Move(t.rt, pos, 0.12f); continue; }
            // La carte vole jusqu'à sa place et claque
            transform.SetAsLastSibling();   // au-dessus des autres lieux pendant le vol
            if (from != null) t.rt.position = from.Value; else t.rt.anchoredPosition = new Vector2(r.width, 0f);
            t.rt.localScale = Vector3.one * 1.3f;
            Tween.Move(t.rt, pos, flyTime, Ease.InQuad);
            Tween.Scale(t.rt, 1f, flyTime, Ease.InQuad);
            Tween.Delay(t, flyTime, () => Land(t, c));
        }
    }

    void Land(ConquestTile t, ConquestCard c)
    {
        if (t.Card != c) return;
        bool big = c.card.card.rarity == Rarity.Supernova;
        var pos = t.rt.position;
        Sfx.Thud();
        Tween.Punch(t.rt, big ? 0.2f : 0.08f, 0.3f);
        Juice.Ring(pos, c.card.Color, big ? 1100f : 420f, big ? 0.5f : 0.3f);
        Juice.Burst(pos, c.card.Color, big ? 45 : 8, big ? 1500f : 600f, big ? 0.7f : 0.4f, big ? 44f : 26f);
        if (!big) return;
        Sfx.Power();
        Juice.HitStop(0.05f);
        Juice.Shake(0.45f);
        Juice.BloomPulse(3f);
        Juice.Flash(WithAlpha(c.card.Color, 0.35f), 0.35f);
    }

    // La carte explose : ses points doublent
    public void Boom(ConquestCard c)
    {
        var t = System.Array.Find(c.side == 0 ? mine : enemies, x => x.Card == c);
        if (t == null) return;
        var pos = t.rt.position;
        var hot = new Color(1f, 0.62f, 0.2f);
        Sfx.KO(); Sfx.Power();
        Tween.Punch(t.rt, 0.45f, 0.5f);
        Juice.HitStop(0.07f);
        Juice.Shake(0.7f);
        Juice.BloomPulse(5f);
        Juice.Flash(new Color(1f, 0.9f, 0.7f, 0.4f), 0.35f);
        Juice.Ring(pos, Color.white, 900f, 0.4f);
        Juice.Ring(pos, hot, 1900f, 0.6f, 0.06f);
        Juice.Burst(pos, hot, 70, 2100f, 0.8f, 52f);
        Juice.Vibrate();
    }

    // Fin de partie : le lieu montre qui l'a gagné
    public void Verdict(int step)
    {
        Tween.Punch(disc, 0.18f, 0.4f);
        if (shownMine != shownEnemy) Juice.Ring(disc.position, shownMine > shownEnemy ? Gui.Gold : foeColor, 900f, 0.45f);
        Sfx.Step(step);
    }
}
