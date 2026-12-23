using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Combat animé : Battle.Run joue tout le combat d'un coup, puis cet écran rejoue ses événements un par un
// (attaque = le pouvoir du type de la carte traverse l'écran, voir AttackFX ; K.O. = la carte éclate ; dégâts en chiffres rouges, soins en vert, pouvoirs des Supernova).
// À la fin : VICTOIRE (récompenses de SkyMap.Win) ou DÉFAITE.
// Mise en page : objet Canvas/World/SafeArea/Screens/BattleScreen de la scène.
public class BattleScreen : GameScreen
{
    [SerializeField] RectTransform[] playerSlots = new RectTransform[Battle.TeamSize];
    [SerializeField] RectTransform[] enemySlots = new RectTransform[Battle.TeamSize];
    [SerializeField] FighterView fighterPrefab;
    [SerializeField] DuelPanel playerDuel, enemyDuel;                                       // les deux cartes en action, en grand
    [SerializeField] AttackFX attackFX;
    [SerializeField] Text title, roundText, bannerText;
    [SerializeField] CanvasGroup banner;                                                    // pouvoirs, synergies (au centre)
    [SerializeField] Text popupTemplate;                                                    // chiffres de dégâts (copiés)
    [SerializeField] JuicyButton speedBtn, skipBtn, retryBtn;
    [SerializeField] JuicyButton[] actionBtns;                                              // pouvoirs du joueur : MÉTÉORE, SOIN, BOUCLIER (On Pressed → UseAction 1 à 3)
    [SerializeField] CanvasGroup resultPanel;
    [SerializeField] Text resultTitle, resultText;
    [SerializeField] Color damageColor = new Color(1f, 0.35f, 0.3f), healColor = new Color(0.4f, 1f, 0.5f), goldColor = new Color(1f, 0.8f, 0.3f);
    [SerializeField] float stepTime = 0.45f;                                                // durée d'une étape à vitesse ×1
    [SerializeField] float attackTime = 0.34f;                                              // le pouvoir met ce temps à toucher sa cible

    static int zone, level;
    static List<TeamCard> playerTeam, enemyTeam;
    public static void Prepare(int z, int l, List<TeamCard> player, List<TeamCard> enemy) { zone = z; level = l; playerTeam = player; enemyTeam = enemy; }

    static bool InTower => zone == Tower.Zone;

    static int speedIndex;                                                                  // gardée d'un combat à l'autre
    static readonly float[] Speeds = { 1f, 2f, 4f };
    float Speed => Speeds[speedIndex];

    BattleResult result;
    int seed, cursor;        // cursor = événement en train d'être joué
    float BotPower => InTower ? Tower.Power(level) : SkyMap.Power(zone, level);
    readonly FighterView[] views = new FighterView[Battle.TeamSize * 2];
    readonly List<GameObject> spawned = new List<GameObject>();
    bool finished;

    protected override void OnShow()
    {
        StopAllCoroutines();
        foreach (var g in spawned) if (g != null) Destroy(g);
        spawned.Clear();
        finished = false;
        title.text = InTower ? Lang.F("ÉTAGE {0}\nTOUR SANS FIN", level) : (level == SkyMap.LevelsPerZone ? Lang.T("BOSS") : Lang.F("NIVEAU {0}", level)) + "\n" + CardDatabase.SetUpper(SkyMap.ZoneSet(zone));
        roundText.text = "";
        banner.alpha = 0f;
        resultPanel.gameObject.SetActive(false);
        popupTemplate.gameObject.SetActive(false);
        skipBtn.gameObject.SetActive(true);
        speedBtn.gameObject.SetActive(true);
        speedBtn.label.text = "×" + Speed;

        seed = Random.Range(int.MinValue, int.MaxValue);
        cursor = 0;
        result = Battle.Run(playerTeam, enemyTeam, seed, BotPower);
        foreach (var b in actionBtns) { b.gameObject.SetActive(true); b.interactable = true; }

        for (int i = 0; i < views.Length; i++) views[i] = null;
        for (int side = 0; side < 2; side++)
        {
            var team = side == 0 ? playerTeam : enemyTeam;
            var slots = side == 0 ? playerSlots : enemySlots;
            for (int s = 0; s < Battle.TeamSize; s++)
            {
                slots[s].gameObject.SetActive(s < team.Count);
                if (s >= team.Count) continue;
                int index = side * Battle.TeamSize + s;
                var fv = Instantiate(fighterPrefab, slots[s], false);
                fv.Setup(team[s], result.fighters[FighterIndex(index)], side == 1);
                fv.rt.anchoredPosition = Vector2.zero;
                fv.rt.localScale = Vector3.zero;
                Tween.Scale(fv.rt, 1f, 0.35f, Ease.OutBack, 0.1f + s * 0.06f + side * 0.15f);
                views[index] = fv;
                spawned.Add(fv.gameObject);
            }
        }
        attackFX.Stop();
        playerDuel.Clear();
        enemyDuel.Clear();
        Focus(views[0]);
        Focus(views[Battle.TeamSize]);
        StartCoroutine(Play());
    }

    // result.fighters est rangé dans l'ordre d'ajout (joueur puis bot) : on cherche par index de combattant
    int FighterIndex(int index)
    {
        for (int i = 0; i < result.fighters.Length; i++) if (result.fighters[i].index == index) return i;
        return 0;
    }

    FighterView View(int index) => index >= 0 && index < views.Length ? views[index] : null;

    DuelPanel Duel(FighterView f) => f.Enemy ? enemyDuel : playerDuel;
    void Focus(FighterView f) { if (f != null) Duel(f).Show(f, Speed); }
    void SetHp(FighterView f, int hp) { f.SetHp(hp); if (Duel(f).Shown == f) Duel(f).Refresh(); }

    IEnumerator Wait(float seconds) { float t = 0f; while (t < seconds) { t += Time.deltaTime * Speed; yield return null; } }

    IEnumerator Play()
    {
        yield return Wait(1f);
        // result peut être recalculé en cours de route (UseAction) : le début de la liste reste le même
        for (cursor = 0; cursor < result.events.Count; cursor++)
        {
            var e = result.events[cursor];
            if (finished) yield break;
            switch (e.type)
            {
                case BattleEventType.Round:
                    roundText.text = Lang.F("MANCHE {0}", e.amount);
                    Tween.Punch(roundText.rectTransform, 0.25f, 0.3f);
                    Sfx.Round();
                    yield return Wait(0.25f);
                    break;
                case BattleEventType.Buff:
                    yield return Banner(e.text + "  +" + e.amount + " %", goldColor, e.source < Battle.TeamSize ? playerSlots : enemySlots);
                    break;
                case BattleEventType.Power:
                {
                    var f = View(e.source);
                    Focus(f);
                    if (f != null) { Juice.Burst(f.rt.position, goldColor, 30, 900f, 0.6f, 34f, 0f); Tween.Punch(f.rt, 0.2f, 0.4f); }
                    Juice.Flash(new Color(1f, 0.9f, 0.6f, 0.35f), 0.3f);
                    Sfx.Power();
                    yield return Banner((f != null ? f.Card.card.name.ToUpper() + "\n" : "") + e.text, goldColor, null);
                    break;
                }
                case BattleEventType.Attack:
                    Focus(View(e.source));
                    Focus(View(e.target));
                    yield return Strike(View(e.source), View(e.target));
                    break;
                case BattleEventType.Hit:
                {
                    var t = View(e.target);
                    if (t == null) break;
                    SetHp(t, t.Hp - e.amount);
                    Popup(t, "-" + e.amount, damageColor, 1f);
                    Tween.Punch(t.rt, 0.12f, 0.25f);
                    if (Duel(t).Shown == t)
                    {
                        Duel(t).Hit(new Vector2(20f, t.Enemy ? 45f : -45f), 0.35f / Speed);
                        Juice.Burst(Duel(t).Center, goldColor, 14, 900f, 0.5f, 30f, -300f);
                    }
                    Juice.Shake(t.Enemy ? 0.08f : 0.12f);
                    Sfx.Hit(t.Enemy);
                    yield return Wait(stepTime * 0.4f);
                    break;
                }
                case BattleEventType.Dodge:
                {
                    var t = View(e.target);
                    if (t != null)
                    {
                        Popup(t, Lang.T("ESQUIVE"), Color.white, 0.8f);
                        if (Duel(t).Shown == t) Duel(t).Push(new Vector2(150f, 0f), 0.4f / Speed);
                        Sfx.Dodge();
                    }
                    yield return Wait(stepTime * 0.4f);
                    break;
                }
                case BattleEventType.Heal:
                {
                    var t = View(e.target);
                    if (t == null) break;
                    SetHp(t, t.Hp + e.amount);
                    Popup(t, "+" + e.amount, healColor, 1f);
                    Juice.Burst(t.rt.position, healColor, 10, 300f, 0.5f, 24f, 300f);
                    Sfx.Heal();
                    yield return Wait(stepTime * 0.5f);
                    break;
                }
                case BattleEventType.KO:
                {
                    var t = View(e.target);
                    if (t == null) break;
                    Focus(t);
                    SetHp(t, 0);
                    t.SetKO(true);
                    Duel(t).Shatter(Speed);
                    Popup(t, "K.O.", damageColor, 1.5f);
                    Juice.Burst(Duel(t).Center, t.Card.Color, 25, 1100f, 0.6f, 30f, -600f);
                    Juice.Shake(0.25f);
                    Sfx.KO();
                    yield return Wait(stepTime);
                    break;
                }
                case BattleEventType.Revive:
                {
                    var t = View(e.target);
                    if (t == null) break;
                    t.SetKO(false);
                    SetHp(t, e.amount);
                    Focus(t);
                    Popup(t, Lang.T("RETOUR !"), goldColor, 1.1f);
                    Juice.Burst(t.rt.position, goldColor, 30, 700f, 0.7f, 30f, 200f);
                    Sfx.Revive();
                    yield return Wait(stepTime);
                    break;
                }
                case BattleEventType.End:
                    yield return Wait(0.6f);
                    ShowResult();
                    yield break;
            }
        }
        ShowResult();
    }

    // Le pouvoir de l'attaquant traverse l'écran jusqu'à sa cible
    IEnumerator Strike(FighterView a, FighterView t)
    {
        if (a == null || t == null) yield break;
        var role = BattleStats.RoleOf(a.Card.card);
        Sfx.Swing(a.Enemy);
        Tween.Punch(a.rt, 0.12f, 0.25f);
        Duel(a).Attack(attackFX.Of(role), attackTime / Speed);
        attackFX.Play(role, Duel(a).Center, Duel(t).Center, attackTime / Speed, Speed);
        yield return Wait(attackTime);
    }

    // Chiffre ou mot qui monte et disparaît au-dessus d'une carte
    void Popup(FighterView f, string text, Color color, float scale)
    {
        var p = Instantiate(popupTemplate, popupTemplate.transform.parent, false);
        p.gameObject.SetActive(true);
        p.text = text;
        p.color = color;
        var r = p.rectTransform;
        bool big = Duel(f).Shown == f;   // carte montrée en grand : le chiffre sort de la grande carte
        if (big) scale *= 1.7f;
        r.position = big ? Duel(f).Center : f.rt.position;
        float side = text.Length > 5 ? 0f : 110f;   // un mot long sortirait de l'écran
        r.anchoredPosition += big ? new Vector2(Random.Range(-side, side), Random.Range(-70f, 70f)) : new Vector2(Random.Range(-25f, 25f), 40f);
        r.localScale = Vector3.one * scale * 1.6f;
        float life = 0.7f / Mathf.Sqrt(Speed);
        Tween.Scale(r, scale, 0.2f, Ease.OutBack);
        Tween.Move(r, r.anchoredPosition + new Vector2(0f, 110f), life, Ease.OutCubic);
        Tween.Fade(p, 0f, life * 0.5f, null, life * 0.5f, () => Destroy(p.gameObject));
    }

    // Grand texte au centre (pouvoir, synergie) ; slots = l'équipe concernée (étincelles), ou null
    IEnumerator Banner(string text, Color color, RectTransform[] slots)
    {
        bannerText.text = text;
        bannerText.color = color;
        banner.alpha = 0f;
        banner.transform.localScale = Vector3.one * 1.3f;
        Tween.Fade(banner, 1f, 0.15f);
        Tween.Scale(banner.transform, 1f, 0.3f, Ease.OutBack);
        if (slots != null)
        {
            foreach (var s in slots) if (s.gameObject.activeSelf) Juice.Burst(s.position, color, 8, 400f, 0.5f, 26f, 200f);
            Sfx.Ding();
        }
        yield return Wait(0.9f);
        Tween.Fade(banner, 0f, 0.2f);
        yield return Wait(0.15f);
    }

    void ShowResult()
    {
        if (finished) return;
        finished = true;
        StopAllCoroutines();
        // État final exact (utile si on a passé le combat)
        for (int i = 0; i < result.fighters.Length; i++)
        {
            var f = result.fighters[i];
            var v = View(f.index);
            if (v == null) continue;
            v.rt.anchoredPosition = Vector2.zero;
            SetHp(v, f.hp);
            v.SetKO(!f.Alive);
        }
        attackFX.Stop();
        playerDuel.Settle();
        enemyDuel.Settle();
        banner.alpha = 0f;
        skipBtn.gameObject.SetActive(false);
        speedBtn.gameObject.SetActive(false);
        foreach (var b in actionBtns) b.gameObject.SetActive(false);

        bool win = result.winner == 0;
        retryBtn.label.text = Lang.T(win && InTower ? "SUIVANT" : "REJOUER");
        if (win)
        {
            var r = InTower ? Tower.Win(level) : SkyMap.Win(zone, level);
            resultTitle.text = Lang.T("VICTOIRE !");
            resultTitle.color = goldColor;
            var lines = new List<string>();
            lines.Add(Lang.F("+{0} poussière d'étoile", r.dust) + (r.firstClear ? "   " + Lang.T("(1er passage ×3)") : ""));
            if (r.packs > 0) lines.Add(Lang.F("+{0} booster", r.packs));
            foreach (var s in r.specialPacks) lines.Add("+ " + Booster.SpecialName(s));
            if (InTower) lines.Add("\n" + Lang.F("Nouveau record : étage {0} !", level));
            if (r.title != null) lines.Add("\n" + Lang.F("Nouveau titre :\n<color=#FFD24D>« {0} »</color>", Lang.T(r.title)));
            if (r.firstClear && level == SkyMap.LevelsPerZone && zone + 1 < SkyMap.ZoneCount) lines.Add("\n" + Lang.F("Nouvelle zone : {0} !", CardDatabase.SetUpper(SkyMap.ZoneSet(zone + 1))));
            resultText.text = string.Join("\n", lines);
            Juice.Flash(new Color(1f, 0.9f, 0.5f, 0.5f), 0.5f);
            Juice.Burst(resultTitle.rectTransform.position, goldColor, 60, 1300f, 1f, 40f, -500f);
            Juice.BloomPulse(1.5f);
            Sfx.Victory();
        }
        else
        {
            SkyMap.Lose();
            resultTitle.text = Lang.T("DÉFAITE");
            resultTitle.color = new Color(1f, 0.4f, 0.35f);
            resultText.text = Lang.T("Essaie une autre équipe, ou un autre ordre :\nle Gardien devant, la Pouponnière derrière.\nOuvre des boosters pour trouver des cartes plus fortes.");
            Sfx.Defeat();
            Juice.Shake(0.3f);
        }
        resultPanel.gameObject.SetActive(true);
        resultPanel.alpha = 0f;
        resultPanel.transform.localScale = Vector3.one * 0.8f;
        Tween.Fade(resultPanel, 1f, 0.3f);
        Tween.Scale(resultPanel.transform, 1f, 0.4f, Ease.OutBack);
    }

    // ---------- Actions des boutons (réglées dans l'Inspector) ----------

    public void NextSpeed()
    {
        speedIndex = (speedIndex + 1) % Speeds.Length;
        speedBtn.label.text = "×" + Speed;
    }

    // Pouvoir du joueur (un par combat) : même graine, donc même combat jusqu'ici, et le pouvoir agit à la manche suivante
    public void UseAction(int action)
    {
        int next = result.events.FindIndex(cursor + 1, e => e.type == BattleEventType.Round);
        if (finished || next < 0) { actionBtns[action - 1].Wiggle(); return; }   // plus de manche : le pouvoir ne servirait à rien
        result = Battle.Run(playerTeam, enemyTeam, seed, BotPower, (BattleAction)action, result.events[next].amount);
        for (int i = 0; i < actionBtns.Length; i++)
        {
            actionBtns[i].interactable = false;
            if (i != action - 1) actionBtns[i].gameObject.SetActive(false);   // celui qu'on a choisi reste affiché
        }
        Sfx.Ding();
    }

    public void Skip() => ShowResult();
    public void Continue()
    {
        if (InTower) GameManager.I.Show<TowerScreen>();
        else GameManager.I.Show<SkyMapScreen>();
    }
    public void Retry() => GameManager.I.Show<TeamScreen>();
}
