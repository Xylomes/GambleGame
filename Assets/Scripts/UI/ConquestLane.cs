using UnityEngine;
using UnityEngine.UI;

// Un lieu de Conquête à l'écran : ses cartes en haut (adversaire) et en bas (toi), et le score au milieu.
public class ConquestLane : MonoBehaviour
{
    public JuicyButton button;
    [SerializeField] Image highlight;   // ta moitié du lieu, quand la carte choisie peut y aller
    [SerializeField] RawImage photo;
    [SerializeField] AspectRatioFitter photoFitter;
    [SerializeField] Text title, hint, myScore, enemyScore;
    [SerializeField] ConquestTile[] mine = new ConquestTile[Conquest.MaxPerPlace], enemies = new ConquestTile[Conquest.MaxPerPlace];   // du milieu vers le bord
    [SerializeField] Color winColor = new Color(0.48f, 0.85f, 0.64f), loseColor = new Color(1f, 0.48f, 0.38f);

    int place, shownMine, shownEnemy;

    public void Setup(Conquest g, int p)
    {
        place = p;
        shownMine = shownEnemy = 0;
        var info = g.places[p];
        title.text = Lang.T(info.name);
        hint.text = Lang.T(info.hint) + "  +" + info.bonus;
        var c = CardDatabase.ByKey(info.photo);
        Proc.RequestArt(c, photo);
        photoFitter.aspectRatio = c.ratio;
    }

    // selected = carte choisie dans la main (null = aucune) ; hidden = nombre de cartes adverses de ce tour pas encore retournées
    public void Refresh(Conquest g, ConquestCard selected, System.Predicate<ConquestCard> hidden)
    {
        var my = g.Cards(0, place);
        var foe = g.Cards(1, place).FindAll(c => !hidden(c));
        int a = Fill(g, mine, my), b = Fill(g, enemies, foe);
        bool canPlay = selected != null && g.CanPlay(0, selected, place);
        highlight.enabled = canPlay;
        myScore.text = canPlay ? a + " <size=34>+" + g.PowerAt(selected, place) + "</size>" : a.ToString();
        enemyScore.text = b.ToString();
        myScore.color = a > b ? winColor : a < b ? loseColor : Gui.Ivory;
        enemyScore.color = Gui.Ivory;
        if (a != shownMine) Tween.Punch(myScore.transform, 0.25f, 0.3f);
        if (b != shownEnemy) Tween.Punch(enemyScore.transform, 0.25f, 0.3f);
        shownMine = a; shownEnemy = b;
    }

    int Fill(Conquest g, ConquestTile[] tiles, System.Collections.Generic.List<ConquestCard> cards)
    {
        int total = 0;
        for (int i = 0; i < tiles.Length; i++)
        {
            var c = i < cards.Count ? cards[i] : null;
            bool isNew = c != null && tiles[i].Card != c;
            int power = c != null ? g.PowerAt(c, place) : 0;
            total += power;
            tiles[i].Show(c, power, false, true);
            if (!isNew) continue;
            tiles[i].rt.localScale = Vector3.one * 1.35f;   // la carte se pose
            Tween.Scale(tiles[i].rt, 1f, 0.22f, Ease.OutCubic);
        }
        return total;
    }
}
