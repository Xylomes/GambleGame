using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Préparation d'un combat : l'équipe adverse, ton équipe (5 cartes, la 1re devant), les synergies,
// et tes cartes (pages de 8, ou 12 sur un écran long) : toucher une carte l'ajoute, toucher une carte de l'équipe la retire.
// Mise en page : objet Canvas/World/SafeArea/Screens/TeamScreen de la scène.
public class TeamScreen : GameScreen
{
    int Rows => pickArea.rect.height >= pickCell.y * 2.6f ? 3 : 2;   // 3 rangées si l'écran est assez long
    int PerPage => 4 * Rows;

    [SerializeField] Text title, subtitle, synergyText, pageText, emptyText;
    [SerializeField] RectTransform[] enemySlots = new RectTransform[Battle.TeamSize];
    [SerializeField] RectTransform[] teamSlots = new RectTransform[Battle.TeamSize];   // cases de ton équipe (cadres posés dans la scène)
    [SerializeField] JuicyButton[] teamSlotButtons = new JuicyButton[Battle.TeamSize];
    [SerializeField] RectTransform pickArea;                                            // tes cartes (TeamPickCell créées ici)
    [SerializeField] Vector2 pickCell = new Vector2(240f, 330f);
    [SerializeField] CardView cardPrefab;
    [SerializeField] TeamPickCell pickPrefab;
    [SerializeField] JuicyButton fightBtn;

    static int zone, level;
    public static void Prepare(int z, int l) { zone = z; level = l; }

    List<TeamCard> enemy, owned;
    readonly List<TeamCard> team = new List<TeamCard>();
    // Cartes déjà créées, réutilisées à chaque changement : les recréer bloquait le jeu à chaque toucher
    readonly CardView[] enemyCards = new CardView[Battle.TeamSize], teamCards = new CardView[Battle.TeamSize];
    readonly List<TeamPickCell> cells = new List<TeamPickCell>();
    int page;

    protected override void OnShow()
    {
        bool tower = zone == Tower.Zone;
        if (tower) level = Tower.Next;   // après une victoire, on passe à l'étage suivant
        bool boss = level == SkyMap.LevelsPerZone;
        title.text = tower ? Lang.F("Étage {0}", level) : boss ? Lang.T("Boss") : Lang.F("Niveau {0}", level);
        subtitle.text = tower ? Lang.T("Tour sans fin") + TowerScreen.PowerLabel(level) : CardDatabase.SetTitle(SkyMap.ZoneSet(zone));
        enemy = tower ? Tower.TeamFor(level) : BattleBots.TeamFor(zone, level);
        owned = BattleBots.OwnedCards();
        owned.Sort((a, b) => Strength(b).CompareTo(Strength(a)));   // les plus fortes d'abord

        // Dernière équipe utilisée (seulement les cartes qu'on a toujours)
        team.Clear();
        foreach (var key in Save.Data.team)
        {
            int i = owned.FindIndex(t => t.card.key == key);
            if (i >= 0 && team.Count < Battle.TeamSize) team.Add(owned[i]);
        }
        if (team.Count == 0) team.AddRange(BattleBots.BestTeam(owned));
        page = 0;
        for (int i = 0; i < teamSlotButtons.Length; i++)
        {
            int slot = i;
            teamSlotButtons[i].onClick = () => RemoveAt(slot);
        }
        Refresh(true);
    }

    static float Strength(TeamCard t)
    {
        var s = BattleStats.For(t.card, t.prismatic, t.hyper);
        return s.hp * s.atk;
    }

    void Refresh(bool pop)
    {
        for (int i = 0; i < Battle.TeamSize; i++)
        {
            ShowCard(enemyCards, enemySlots, enemy, i, pop ? i * 0.05f : -1f);
            ShowCard(teamCards, teamSlots, team, i, pop ? 0.2f + i * 0.05f : -1f);
        }
        synergyText.text = Synergies(team);
        fightBtn.interactable = team.Count > 0;
        fightBtn.SetColor(team.Count > 0 ? Gui.Gold : Gui.Grey);
        BuildPage();
    }

    void ShowCard(CardView[] views, RectTransform[] slots, List<TeamCard> cards, int i, float popDelay)
    {
        if (views[i] != null) views[i].gameObject.SetActive(i < cards.Count);
        if (i >= cards.Count) return;
        var cv = CardView.Reuse(ref views[i], cardPrefab, slots[i], cards[i]);
        float s = slots[i].rect.width / CardView.W;
        Tween.Scale(cv.rt, s, 0f);   // arrête l'ancienne apparition
        cv.rt.localScale = Vector3.one * s;
        foreach (var g in cv.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;   // le toucher va à la case
        if (popDelay >= 0f) { cv.rt.localScale = Vector3.zero; Tween.Scale(cv.rt, s, 0.3f, Ease.OutBack, popDelay); }
    }

    // Bonus de synergie de l'équipe (même calcul que Battle) : « 2 × GARDIEN +5 % · 3 × SYSTÈME SOLAIRE +8 % »
    static string Synergies(List<TeamCard> t)
    {
        if (t.Count == 0) return Lang.T("Choisis jusqu'à 5 cartes : la 1re est devant et prend les coups.");
        var roles = new Dictionary<Role, int>();
        var sets = new Dictionary<string, int>();
        foreach (var c in t)
        {
            var r = BattleStats.RoleOf(c.card);
            roles[r] = roles.TryGetValue(r, out var n) ? n + 1 : 1;
            sets[c.card.set] = sets.TryGetValue(c.card.set, out var m) ? m + 1 : 1;
        }
        var parts = new List<string>();
        foreach (var kv in roles) if (Battle.TypeBonus(kv.Value) > 0f) parts.Add(kv.Value + " × " + BattleStats.RoleName(kv.Key).ToUpper() + " +" + Mathf.RoundToInt(Battle.TypeBonus(kv.Value) * 100f) + " %");
        foreach (var kv in sets) if (Battle.SetBonus(kv.Value) > 0f) parts.Add(kv.Value + " × " + CardDatabase.SetUpper(kv.Key) + " +" + Mathf.RoundToInt(Battle.SetBonus(kv.Value) * 100f) + " %");
        return parts.Count > 0 ? Lang.F("Synergies : {0}", string.Join("   ·   ", parts)) : Lang.T("Pas de synergie (mets des cartes du même type ou du même album)");
    }

    // ---------- Tes cartes (pages) ----------

    int PageCount => Mathf.Max(1, (owned.Count + PerPage - 1) / PerPage);

    void BuildPage()
    {
        page = Mathf.Clamp(page, 0, PageCount - 1);
        emptyText.gameObject.SetActive(owned.Count == 0);
        // Les cartes des équipes restent à l'écran : on les remet en tête du cache de photos (40 max),
        // sinon les pages suivantes les font libérer et elles deviennent noires (bug du 15/12/2026)
        foreach (var t in enemy) Proc.KeepPhoto(t.card);
        foreach (var t in team) Proc.KeepPhoto(t.card);
        int start = page * PerPage;
        // La zone s'adapte à la hauteur de l'écran : les cartes rapetissent si les rangées ne tiennent pas
        float rowH = Mathf.Min(pickCell.y, pickArea.rect.height / Rows);
        float cellScale = rowH / pickCell.y;
        for (int k = 0; k < Mathf.Max(PerPage, cells.Count); k++)
        {
            bool used = k < PerPage && start + k < owned.Count;
            if (k < cells.Count) cells[k].gameObject.SetActive(used);
            if (!used) continue;
            if (k == cells.Count) cells.Add(Palette.Apply(Instantiate(pickPrefab, pickArea, false)));
            var t = owned[start + k];
            int col = k % 4, row = k / 4;
            var cell = cells[k];
            cell.rt.anchoredPosition = new Vector2((col - 1.5f) * pickCell.x, ((Rows - 1) / 2f - row) * rowH);
            cell.rt.localScale = Vector3.one * cellScale;
            bool inTeam = team.Exists(x => x.card == t.card);
            cell.Setup(cardPrefab, t, inTeam, () => Toggle(t));
        }
        pageText.text = (page + 1) + " / " + PageCount;
    }

    void Toggle(TeamCard t)
    {
        int i = team.FindIndex(x => x.card == t.card);
        if (i >= 0) { RemoveAt(i); return; }
        if (team.Count >= Battle.TeamSize) { Sfx.Error(); Juice.Shake(0.05f); Tween.Punch(synergyText.rectTransform, 0.1f, 0.3f); return; }
        team.Add(t);
        Sfx.Click();
        SaveTeam();
        Refresh(false);
    }

    void RemoveAt(int slot)
    {
        if (slot >= team.Count) return;
        team.RemoveAt(slot);
        Sfx.Whoosh(1.5f);
        SaveTeam();
        Refresh(false);
    }

    void SaveTeam()
    {
        Save.Data.team.Clear();
        foreach (var t in team) Save.Data.team.Add(t.card.key);
        Save.Write();
    }

    // ---------- Actions des boutons (réglées dans l'Inspector) ----------

    public void BestTeam()
    {
        team.Clear();
        team.AddRange(BattleBots.BestTeam(owned));
        Juice.Burst(teamSlots[2].position, Gui.Gold, 20, 700f, 0.5f, 30f, 0f);
        Sfx.Ding();
        SaveTeam();
        Refresh(true);
    }

    // Range l'équipe automatiquement : ceux qui encaissent devant, ceux qui soignent derrière
    public void Arrange()
    {
        if (team.Count == 0) return;
        var a = BattleBots.Arrange(team);
        team.Clear(); team.AddRange(a);
        Sfx.Whoosh(1.2f);
        SaveTeam();
        Refresh(true);
    }

    public void PrevPage() { if (page <= 0) { Sfx.Error(); return; } page--; Sfx.Whoosh(1.4f); BuildPage(); }
    public void NextPage() { if (page >= PageCount - 1) { Sfx.Error(); return; } page++; Sfx.Whoosh(1.4f); BuildPage(); }

    public void Fight()
    {
        if (team.Count == 0) { fightBtn.Wiggle(); return; }
        BattleScreen.Prepare(zone, level, new List<TeamCard>(team), enemy);
        Tween.Delay(this, 0.15f, () => GameManager.I.Show<BattleScreen>());
    }

    public void Back()
    {
        if (zone == Tower.Zone) GameManager.I.Show<TowerScreen>();
        else GameManager.I.Show<SkyMapScreen>();
    }
}
