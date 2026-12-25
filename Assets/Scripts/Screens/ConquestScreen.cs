using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Conquête, style « Face à face » : toi à gauche, l'adversaire à droite, 3 lieux l'un sous l'autre.
// Touche une carte de ta main puis un lieu. Toucher une carte posée montre son pouvoir, et permet de la faire exploser, de la déplacer ou de l'annuler.
// Ouvert seulement en cheat mode avec la commande /combat, ou dans l'APK ami (SkyMap.ConquestOpen). Niveaux de la carte du ciel et étages de la tour, comme l'ancien combat.
// Mise en page : objet Canvas/World/SafeArea/Screens/ConquestScreen de la scène.
public class ConquestScreen : GameScreen
{
    [SerializeField] Text turnText, energyText, message;
    [SerializeField] Image[] turnBars;
    [SerializeField] GameObject infoBadge;              // icône du type de la carte choisie, à gauche du message
    [SerializeField] Image infoIcon;
    [SerializeField] ConquestLane[] lanes = new ConquestLane[Conquest.Places];
    [SerializeField] RectTransform handArea;
    [SerializeField] ConquestTile[] handTiles;          // assez pour toutes les cartes du paquet
    [SerializeField] JuicyButton endBtn, explodeBtn, undoBtn;
    [SerializeField] CanvasGroup resultPanel, helpPanel;
    [SerializeField] Text resultTitle, resultText, rewardText;
    [SerializeField] RectTransform resultFrame;         // s'agrandit avec les récompenses
    [SerializeField] JuicyButton replayBtn;
    [SerializeField] float cardTime = 0.4f, bigTime = 0.75f, fastTime = 0.12f;   // après une carte de l'adversaire, une Supernova ou une Explosion, et si on touche l'écran
    [SerializeField] float maxCardWidth = 205f;
    [SerializeField] Color explodeColor = new Color(1f, 0.5f, 0.2f), barOff = new Color(0.2f, 0.21f, 0.25f);

    static int zone, level = 1;
    public static void Prepare(int z, int l) { zone = z; level = l; }
    public static bool InTower => zone == Tower.Zone;
    public static string LevelName => InTower ? Lang.F("Étage {0}", level) : level == SkyMap.LevelsPerZone ? Lang.T("Boss") : Lang.F("Niveau {0}", level);
    public static ConquestRule Rule => ConquestFoes.RuleOf(zone, level);   // règle spéciale du boss
    public static CardDef Boss => SkyMap.Boss(zone);
    public static string PlaceName => InTower ? Lang.T("Tour sans fin") : CardDatabase.SetTitle(SkyMap.ZoneSet(zone));
    public static List<TeamCard> deck;   // paquet choisi dans DeckScreen

    Conquest game;
    List<ConquestAction> foePlan;   // choisi au début du tour, avant que le joueur ne fasse quoi que ce soit
    ConquestCard selected;
    bool busy, fast;
    public bool Busy => busy;

    static string StatZone => InTower ? "tour" : SkyMap.ZoneSet(zone);

    protected override void OnShow()
    {
        StopAllCoroutines();
        Stats.Log("combat_debut", ("zone", StatZone), ("niveau", level));
        var rng = new System.Random();
        var mine = deck ?? Conquest.RandomDeck(BattleBots.OwnedCards(), rng);
        game = new Conquest(mine, ConquestFoes.Deck(zone, level), rng.Next(),
            Save.Data.tutorial == Tutorial.ConquestStep ? Conquest.AllPlaces[0] : null, ConquestFoes.Boost(ConquestFoes.Force(zone, level)), Rule);
        foePlan = game.Plan(1);
        selected = null;
        busy = false;
        resultPanel.gameObject.SetActive(false);
        helpPanel.gameObject.SetActive(false);
        for (int i = 0; i < lanes.Length; i++)
        {
            int place = i;
            lanes[i].Setup(game, i, TouchPlaced);
            lanes[i].button.onClick = () => TouchLane(place);
        }
        for (int i = 0; i < handTiles.Length; i++)
        {
            int n = i;
            handTiles[i].button.onClick = () => TouchCard(n);
        }
        Refresh();
    }

    // ---------- Affichage ----------

    void Say(string s, Sprite icon = null)
    {
        message.text = s;
        infoBadge.SetActive(icon != null);
        infoIcon.sprite = icon;
        message.rectTransform.offsetMin = new Vector2(icon != null ? 150f : 40f, message.rectTransform.offsetMin.y);
        message.rectTransform.offsetMax = new Vector2(undoBtn.gameObject.activeSelf ? -480f : -280f, message.rectTransform.offsetMax.y);
    }

    // Dit toujours au joueur ce qu'il peut faire maintenant
    void Guide()
    {
        if (selected != null)
        {
            var c = selected;
            int k = c.card.card.kind;
            string more = c.side == 1 ? null : c.place < 0 ? (game.CostOf(c) > game.energy[0] ? "Pas assez d'énergie pour cette carte." : null)
                : game.CanOrbit(c) ? "Touche un autre lieu pour la déplacer." : null;
            Say("<b><color=#" + ColorUtility.ToHtmlStringRGB(Gui.Gold) + ">" + Lang.T(Conquest.PowerNames[k]) + "</color></b>  ·  " + CardDatabase.KindName(k)
                + "\n" + Lang.T(more ?? Conquest.PowerTexts[k]), handTiles[0].IconOf(k));
            return;
        }
        bool canPlay = false;
        foreach (var c in game.hand[0]) for (int p = 0; p < Conquest.Places; p++) canPlay |= game.CanPlay(c, p);
        Say(!canPlay ? Lang.T("Plus rien à poser : termine ton tour.") : game.rule == ConquestRule.None ? Lang.T("Touche une carte, puis un lieu.")
            : "<b><color=#" + ColorUtility.ToHtmlStringRGB(Gui.Gold) + ">" + Lang.T(Conquest.RuleNames[(int)game.rule]) + "</color></b>  ·  " + Lang.T(Conquest.RuleTexts[(int)game.rule]));
    }

    void Refresh(Vector3? from = null)
    {
        turnText.text = game.turn == Conquest.Turns ? Lang.T("Dernier tour !") : Lang.F("Tour {0} / {1}", game.turn, Conquest.Turns);
        for (int i = 0; i < turnBars.Length; i++) turnBars[i].color = i < game.turn ? Gui.Gold : barOff;
        energyText.text = game.energy[0].ToString();
        foreach (var l in lanes) l.Refresh(game, busy ? null : selected, from);

        // La main, en éventail
        var hand = game.hand[0];
        float w = Mathf.Min(maxCardWidth, handArea.rect.width / Mathf.Max(1, hand.Count));
        for (int i = 0; i < handTiles.Length; i++)
        {
            var c = i < hand.Count ? hand[i] : null;
            var t = handTiles[i];
            float x = i - (hand.Count - 1) / 2f;
            bool up = c != null && c == selected;
            t.rt.sizeDelta = new Vector2(w - 10f, handArea.rect.height);
            t.rt.anchoredPosition = new Vector2(x * w, up ? 34f : -x * x * 3f);
            t.rt.localEulerAngles = new Vector3(0f, 0f, up ? 0f : -x * 1.6f);
            t.Show(c, c != null ? c.Power : 0, c != null ? game.CostOf(c) : 0, c != null && !busy && game.CostOf(c) <= game.energy[0], up);
        }
        endBtn.SetColor(busy ? Gui.Grey : Gui.Gold);
        undoBtn.gameObject.SetActive(!busy && selected != null && game.CanTakeBack(selected));
        explodeBtn.gameObject.SetActive(!game.usedExplosion[0]);
        explodeBtn.SetColor(!busy && selected != null && selected.side == 0 && game.CanExplode(selected) ? explodeColor : Gui.Grey);
        if (!busy) Guide();
    }

    // ---------- Gestes du joueur ----------

    // Pendant le tour de l'adversaire, toucher n'importe quoi accélère
    bool Waiting() { fast |= busy; return busy || game.over; }

    void TouchCard(int i)
    {
        if (Waiting() || i >= game.hand[0].Count) return;
        Select(game.hand[0][i]);
    }

    // Une carte posée : on voit son pouvoir. Si une carte de la main est choisie, c'est le lieu qu'on touche.
    void TouchPlaced(ConquestCard c)
    {
        if (Waiting() || c == null) return;
        if (game.Hidden(c)) { Say(Lang.T("Cette carte reste cachée jusqu'au dernier tour.")); return; }
        if (selected != null && selected != c && selected.side == 0 && c.side == 0 && game.CanGo(selected, c.place)) { TouchLane(c.place); return; }
        Select(c);
    }

    void Select(ConquestCard c)
    {
        selected = selected == c ? null : c;
        Refresh();
    }

    void TouchLane(int place)
    {
        if (Waiting()) return;
        var c = selected;
        if (c == null || c.side == 1 || c.place >= 0 && !game.CanOrbit(c)) { selected = null; Refresh(); if (c == null) Say(Lang.T("Touche d'abord une carte de ta main.")); return; }
        var from = PositionOf(c);
        if (!game.Go(c, place))
        {
            if (c.place == place) return;
            lanes[place].button.Wiggle();
            Say(Lang.T(c.place < 0 && game.CostOf(c) > game.energy[0] ? "Pas assez d'énergie pour cette carte."
                : game.Cards(0, place).Exists(x => x.exploded) ? "Une de tes cartes a explosé ici : tu ne peux plus rien y poser." : "Ce lieu est plein : 3 cartes au maximum."));
            return;
        }
        selected = null;
        Refresh(from);
    }

    Vector3? PositionOf(ConquestCard c)
    {
        foreach (var t in GetComponentsInChildren<ConquestTile>()) if (t.Card == c) return t.rt.position;
        return null;
    }

    // ---------- Actions des boutons (réglées dans l'Inspector) ----------

    public void Explode()
    {
        if (Waiting()) return;
        if (selected == null || selected.side == 1 || !game.Explode(selected))
        {
            explodeBtn.Wiggle();
            Say(Lang.T("Une fois par partie : touche une de tes cartes posées, puis Explosion pour doubler ses points."));
            return;
        }
        var c = selected;
        selected = null;
        Refresh();
        lanes[c.place].Boom(c);
    }

    public void Undo()
    {
        if (Waiting() || selected == null || !game.TakeBack(selected)) return;
        selected = null;
        Sfx.CombatWhoosh(1.4f);
        Refresh();
    }

    public void EndTurn()
    {
        if (Waiting()) return;
        StartCoroutine(Reveal());
    }

    IEnumerator Pause(float t)
    {
        for (float w = 0f; w < (fast ? Mathf.Min(t, fastTime) : t); w += Time.deltaTime) yield return null;
    }

    IEnumerator Reveal()
    {
        busy = true; fast = false;
        selected = null;
        Refresh();
        if (game.rule == ConquestRule.Oracle) foePlan = game.Plan(1);   // ce boss choisit après avoir vu tes cartes
        Say(Lang.T(foePlan.Count > 0 ? "L'adversaire montre ses cartes…" : "L'adversaire ne pose rien."));
        yield return Pause(cardTime);
        foreach (var a in foePlan)
        {
            var from = a.type == ConquestMove.Orbit ? PositionOf(a.card) : null;
            if (!game.Do(a)) continue;
            Refresh(from);
            bool hidden = game.Hidden(a.card);
            if (a.type == ConquestMove.Explode)
            {
                Say(Lang.F("L'adversaire fait exploser {0} !", hidden ? "?" : a.card.card.card.name));
                lanes[a.place].Boom(a.card);
            }
            yield return Pause(a.type == ConquestMove.Explode || !hidden && a.card.card.card.rarity == Rarity.Supernova ? bigTime : cardTime);
        }
        bool eventNow = game.turn == Conquest.EventTurn;
        string news = eventNow && game.rule == ConquestRule.Nova ? "Le lieu du milieu explose !"
            : eventNow && game.rule == ConquestRule.Collision ? "Les cartes du haut et du bas échangent leur place !"
            : eventNow && game.rule == ConquestRule.Hole ? "Le trou noir avale la carte la plus forte de chaque camp !"
            : game.rule == ConquestRule.Night && game.turn < Conquest.Places ? "Un nouveau lieu apparaît !"
            : game.rule == ConquestRule.Fog && game.turn == Conquest.Turns - 1 ? "Le brouillard se lève : voici les cartes du boss !"
            : game.rule == ConquestRule.Storm && game.turn == Conquest.Turns - 1 ? "La tempête solaire frappe : les bonus des lieux s'éteignent !"
            : game.rule == ConquestRule.Spin && game.turn < Conquest.Turns ? "La Terre tourne : les lieux descendent d'un cran !" : null;
        game.EndTurn();
        if (news != null) yield return Announce(news);
        if (game.over)
        {
            Refresh();
            for (int i = 0; i < lanes.Length; i++) { yield return Pause(0.35f); lanes[i].Verdict(i); }
            yield return Pause(0.6f);
            ShowResult();
            yield break;
        }
        foePlan = game.Plan(1);
        busy = false;
        Sfx.CombatFlip();
        Refresh();
    }

    // Moment fort de la règle du boss
    IEnumerator Announce(string news)
    {
        Say(Lang.T(news));
        if (game.rule == ConquestRule.Nova) lanes[1].Blast();
        bool swap = game.rule == ConquestRule.Collision;
        if (swap) Sfx.CombatWhoosh(0.8f);
        for (int i = 0; i < lanes.Length; i++) lanes[i].Refresh(game, null, swap ? lanes[2 - i].transform.position : (Vector3?)null);   // Collision : chaque carte part de l'autre lieu
        yield return Pause(bigTime * 2f);
    }

    void ShowResult()
    {
        int r = game.Result(), mine = game.PlacesWon(0), foe = game.PlacesWon(1);
        Stats.Log("combat_fin", ("zone", StatZone), ("niveau", level), ("resultat", r > 0 ? "gagne" : r < 0 ? "perdu" : "egalite"));
        resultTitle.text = Lang.T(r > 0 ? "VICTOIRE !" : r < 0 ? "DÉFAITE" : "ÉGALITÉ");
        resultTitle.color = r > 0 ? Gui.Gold : r < 0 ? new Color(1f, 0.48f, 0.38f) : Gui.Ivory;
        resultText.text = Lang.F("Lieux gagnés : toi {0}, adversaire {1}", mine, foe) + (mine == foe && r != 0 ? "\n" + Lang.T("Égalité : c'est le total des points qui décide.") : "");
        for (int p = 0; p < Conquest.Places; p++)
        {
            int a = game.Total(0, p), b = game.Total(1, p);
            resultText.text += "\n" + Lang.T(game.places[p].name) + " :  <b><color=#" + (a > b ? "7BD9A2" : a < b ? "FF7B62" : "F1ECDF") + ">" + a + " - " + b + "</color></b>";
        }
        rewardText.text = r < 0 ? Lang.T("Change des cartes, ou ouvre des boosters pour en trouver de plus fortes.") : "";
        if (r > 0)
        {
            rewardText.text = SkyMap.Describe(InTower ? Tower.Win(level) : SkyMap.Win(zone, level), zone, level);
            Sfx.Victory();
        }
        else
        {
            if (r < 0) SkyMap.Lose();
            Sfx.Defeat();
        }
        // Gagné : la suite (« Suivant » ou « Changer mes cartes ») est le niveau d'après ; après un boss, la zone d'après
        bool boss = !InTower && level == SkyMap.LevelsPerZone, next = r > 0 && (!boss || zone + 1 < SkyMap.ZoneCount);
        if (next && boss) { SkyMapScreen.zone = ++zone; level = 1; }
        else if (next) level++;
        replayBtn.label.text = Lang.T(next ? "Suivant" : "Rejouer");
        resultFrame.sizeDelta = new Vector2(resultFrame.sizeDelta.x, 780f + rewardText.preferredHeight);
        resultPanel.gameObject.SetActive(true);
        resultPanel.alpha = 0f;
        Tween.Fade(resultPanel, 1f, 0.3f);
    }

    // Début du tuto : partie neuve si le joueur a déjà touché quelque chose
    public void TutorialStart() { if (busy || selected != null || game.turn > 1 || game.hand[0].Count != Conquest.StartHand) OnShow(); }

    // Bouton « ? » : les règles et les pouvoirs, sans quitter la partie
    public void Help() { helpPanel.gameObject.SetActive(true); helpPanel.alpha = 0f; Tween.Fade(helpPanel, 1f, 0.2f); }
    public void CloseHelp() => helpPanel.gameObject.SetActive(false);

    public void Replay() => OnShow();
    public void Back()
    {
        if (!game.over) Stats.Log("combat_abandon", ("zone", StatZone), ("niveau", level), ("tour", game.turn));
        GameManager.I.Show<DeckScreen>();
    }
}
