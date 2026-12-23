using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Conquête (essai de refonte du combat) : touche une carte de ta main, puis un lieu ; toucher le lieu sans carte choisie reprend la dernière posée ce tour-ci.
// Ouvert seulement en cheat mode avec la commande /combat (SkyMap.ConquestOpen). Rien n'est gagné ni enregistré pour l'instant.
// Mise en page : objet Canvas/World/SafeArea/Screens/ConquestScreen de la scène.
public class ConquestScreen : GameScreen
{
    [SerializeField] Text turnText, energyText, message;
    [SerializeField] ConquestLane[] lanes = new ConquestLane[Conquest.Places];
    [SerializeField] RectTransform handArea;
    [SerializeField] ConquestTile[] handTiles;          // assez pour garder toutes ses cartes : StartHand + Turns - 1
    [SerializeField] JuicyButton endBtn;
    [SerializeField] CanvasGroup resultPanel;
    [SerializeField] Text resultTitle, resultText;
    [SerializeField] float revealTime = 0.45f;          // entre deux cartes de l'adversaire
    [SerializeField] float maxCardWidth = 215f;

    Conquest game;
    ConquestCard selected;
    readonly HashSet<ConquestCard> hidden = new HashSet<ConquestCard>();   // cartes adverses posées mais pas encore montrées
    bool busy;

    protected override void OnShow()
    {
        StopAllCoroutines();
        var rng = new System.Random();
        game = new Conquest(Conquest.RandomDeck(BattleBots.OwnedCards(), rng), Conquest.RandomDeck(CardDatabase.All.ConvertAll(c => new TeamCard(c)), rng), rng.Next());
        selected = null;
        hidden.Clear();
        busy = false;
        resultPanel.gameObject.SetActive(false);
        for (int i = 0; i < lanes.Length; i++)
        {
            int place = i;
            lanes[i].Setup(game, i);
            lanes[i].button.onClick = () => TouchLane(place);
        }
        for (int i = 0; i < handTiles.Length; i++)
        {
            int n = i;
            handTiles[i].button.onClick = () => TouchCard(n);
        }
        Say("Touche une carte, puis un lieu.");
        Refresh();
    }

    void Say(string s) => message.text = Lang.T(s);

    void Refresh()
    {
        turnText.text = Lang.F("Tour {0} / {1}", game.turn, Conquest.Turns);
        energyText.text = game.energy[0].ToString();
        for (int i = 0; i < lanes.Length; i++) lanes[i].Refresh(game, busy ? null : selected, hidden.Contains);

        var hand = game.hand[0];
        float w = Mathf.Min(maxCardWidth, handArea.rect.width / Mathf.Max(1, hand.Count));
        for (int i = 0; i < handTiles.Length; i++)
        {
            var c = i < hand.Count ? hand[i] : null;
            var t = handTiles[i];
            t.rt.sizeDelta = new Vector2(w - 12f, handArea.rect.height);
            t.rt.anchoredPosition = new Vector2((i - (hand.Count - 1) / 2f) * w, c != null && c == selected ? 28f : 0f);
            t.Show(c, c != null ? c.Power : 0, true, c != null && !busy && c.Cost <= game.energy[0]);
        }
        endBtn.interactable = !busy;
        endBtn.SetColor(busy ? Gui.Grey : Gui.Gold);
    }

    void TouchCard(int i)
    {
        if (busy || i >= game.hand[0].Count) return;
        var c = game.hand[0][i];
        if (c.Cost > game.energy[0]) { handTiles[i].button.Wiggle(); Say("Pas assez d'énergie pour cette carte."); return; }
        selected = selected == c ? null : c;
        Refresh();
    }

    void TouchLane(int place)
    {
        if (busy || game.over) return;
        if (selected == null)
        {
            if (game.TakeBack(0, place)) { Sfx.Whoosh(1.4f); Refresh(); }
            else Say("Touche d'abord une carte de ta main.");
            return;
        }
        if (!game.Play(0, selected, place)) { lanes[place].button.Wiggle(); Say("Ce lieu est plein : 3 cartes au maximum."); return; }
        selected = null;
        Sfx.Thud();
        Say("Touche le lieu pour reprendre ta carte.");
        Refresh();
    }

    // ---------- Actions des boutons (réglées dans l'Inspector) ----------

    public void EndTurn()
    {
        if (busy || game.over) return;
        StartCoroutine(Reveal());
    }

    IEnumerator Reveal()
    {
        busy = true;
        selected = null;
        var played = game.BotTurn(1);
        foreach (var c in played) hidden.Add(c);
        Say(played.Count > 0 ? "L'adversaire montre ses cartes…" : "L'adversaire ne pose rien.");
        Refresh();
        yield return new WaitForSeconds(revealTime);
        foreach (var c in played)
        {
            hidden.Remove(c);
            Sfx.Thud();
            Refresh();
            yield return new WaitForSeconds(revealTime);
        }
        game.EndTurn();
        if (game.over) { yield return new WaitForSeconds(0.5f); ShowResult(); yield break; }
        busy = false;
        Say(game.turn == Conquest.Turns ? "Dernier tour !" : "À toi !");
        Sfx.Flip();
        Refresh();
    }

    void ShowResult()
    {
        int r = game.Result(), mine = game.PlacesWon(0), foe = game.PlacesWon(1);
        resultTitle.text = Lang.T(r > 0 ? "VICTOIRE !" : r < 0 ? "DÉFAITE" : "ÉGALITÉ");
        resultTitle.color = r > 0 ? Gui.Gold : r < 0 ? new Color(1f, 0.48f, 0.38f) : Gui.Ivory;
        resultText.text = Lang.F("Lieux gagnés : toi {0}, adversaire {1}", mine, foe) + (mine == foe && r != 0 ? "\n" + Lang.T("Départagés par la force totale") : "");
        if (r > 0) Sfx.Victory(); else Sfx.Defeat();
        resultPanel.gameObject.SetActive(true);
        resultPanel.alpha = 0f;
        Tween.Fade(resultPanel, 1f, 0.3f);
    }

    // Début du tuto : partie neuve si le joueur a déjà touché quelque chose
    public void TutorialStart() { if (busy || selected != null || game.turn > 1 || game.hand[0].Count != Conquest.StartHand) OnShow(); }

    public void Replay() => OnShow();
    public void Back() => GameManager.I.Show<HomeScreen>();
}
