using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Combat animé : Battle.Run joue tout le combat d'un coup, puis cet écran rejoue ses événements un par un
// (attaque = la carte fonce sur sa cible, dégâts en chiffres rouges, soins en vert, K.O., pouvoirs des Supernova).
// À la fin : VICTOIRE (récompenses de SkyMap.Win) ou DÉFAITE.
// Mise en page : objet Canvas/World/SafeArea/Screens/BattleScreen de la scène.
public class BattleScreen : GameScreen
{
    [SerializeField] RectTransform arena;                                                   // parent des 10 cases (pour passer devant en attaquant)
    [SerializeField] RectTransform[] playerSlots = new RectTransform[Battle.TeamSize];
    [SerializeField] RectTransform[] enemySlots = new RectTransform[Battle.TeamSize];
    [SerializeField] FighterView fighterPrefab;
    [SerializeField] CardView cardPrefab;
    [SerializeField] Text title, roundText, bannerText;
    [SerializeField] CanvasGroup banner;                                                    // pouvoirs, synergies (au centre)
    [SerializeField] Text popupTemplate;                                                    // chiffres de dégâts (copiés)
    [SerializeField] JuicyButton speedBtn, skipBtn;
    [SerializeField] CanvasGroup resultPanel;
    [SerializeField] Text resultTitle, resultText;
    [SerializeField] Color damageColor = new Color(1f, 0.35f, 0.3f), healColor = new Color(0.4f, 1f, 0.5f), goldColor = new Color(1f, 0.8f, 0.3f);
    [SerializeField] float stepTime = 0.45f;                                                // durée d'une attaque à vitesse ×1

    static int zone, level;
    static List<TeamCard> playerTeam, enemyTeam;
    public static void Prepare(int z, int l, List<TeamCard> player, List<TeamCard> enemy) { zone = z; level = l; playerTeam = player; enemyTeam = enemy; }

    static int speedIndex;                                                                  // gardée d'un combat à l'autre
    static readonly float[] Speeds = { 1f, 2f, 4f };
    float Speed => Speeds[speedIndex];

    BattleResult result;
    readonly FighterView[] views = new FighterView[Battle.TeamSize * 2];
    readonly List<GameObject> spawned = new List<GameObject>();
    bool finished;

    protected override void OnShow()
    {
        StopAllCoroutines();
        foreach (var g in spawned) if (g != null) Destroy(g);
        spawned.Clear();
        finished = false;
        title.text = (level == SkyMap.LevelsPerZone ? "BOSS" : "NIVEAU " + level) + "\n" + SkyMap.ZoneSet(zone);
        roundText.text = "";
        banner.alpha = 0f;
        resultPanel.gameObject.SetActive(false);
        popupTemplate.gameObject.SetActive(false);
        skipBtn.gameObject.SetActive(true);
        speedBtn.gameObject.SetActive(true);
        speedBtn.label.text = "×" + Speed;

        result = Battle.Run(playerTeam, enemyTeam, Random.Range(int.MinValue, int.MaxValue));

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
                fv.Setup(cardPrefab, team[s], result.fighters[FighterIndex(index)], side == 1);
                fv.rt.anchoredPosition = Vector2.zero;
                fv.rt.localScale = Vector3.zero;
                Tween.Scale(fv.rt, 1f, 0.35f, Ease.OutBack, 0.1f + s * 0.06f + side * 0.15f);
                views[index] = fv;
                spawned.Add(fv.gameObject);
            }
        }
        StartCoroutine(Play());
    }

    // result.fighters est rangé dans l'ordre d'ajout (joueur puis bot) : on cherche par index de combattant
    int FighterIndex(int index)
    {
        for (int i = 0; i < result.fighters.Length; i++) if (result.fighters[i].index == index) return i;
        return 0;
    }

    FighterView View(int index) => index >= 0 && index < views.Length ? views[index] : null;

    IEnumerator Wait(float seconds) { float t = 0f; while (t < seconds) { t += Time.deltaTime * Speed; yield return null; } }

    IEnumerator Play()
    {
        yield return Wait(1f);
        foreach (var e in result.events)
        {
            if (finished) yield break;
            switch (e.type)
            {
                case BattleEventType.Round:
                    roundText.text = "MANCHE " + e.amount;
                    Tween.Punch(roundText.rectTransform, 0.25f, 0.3f);
                    yield return Wait(0.25f);
                    break;
                case BattleEventType.Buff:
                    yield return Banner(e.text + "  +" + e.amount + " %", goldColor, e.source < Battle.TeamSize ? playerSlots : enemySlots);
                    break;
                case BattleEventType.Power:
                {
                    var f = View(e.source);
                    if (f != null) { Juice.Burst(f.rt.position, goldColor, 30, 900f, 0.6f, 34f, 0f); Tween.Punch(f.rt, 0.2f, 0.4f); }
                    Juice.Flash(new Color(1f, 0.9f, 0.6f, 0.35f), 0.3f);
                    Sfx.Reveal(Rarity.Supernova, false);
                    string name = f != null ? f.Card.card.name.ToUpper() : "";
                    yield return Banner(name + "\n" + e.text, goldColor, null);
                    break;
                }
                case BattleEventType.Attack:
                    yield return Lunge(View(e.source), View(e.target));
                    break;
                case BattleEventType.Hit:
                {
                    var t = View(e.target);
                    if (t == null) break;
                    t.SetHp(t.Hp - e.amount);
                    Popup(t, "-" + e.amount, damageColor, 1f);
                    Tween.Punch(t.rt, 0.12f, 0.25f);
                    Juice.Shake(t.Enemy ? 0.08f : 0.12f);
                    Sfx.Thud();
                    yield return Wait(stepTime * 0.4f);
                    break;
                }
                case BattleEventType.Dodge:
                {
                    var t = View(e.target);
                    if (t != null) { Popup(t, "ESQUIVE", Color.white, 0.8f); Sfx.Whoosh(1.6f); }
                    yield return Wait(stepTime * 0.4f);
                    break;
                }
                case BattleEventType.Heal:
                {
                    var t = View(e.target);
                    if (t == null) break;
                    t.SetHp(t.Hp + e.amount);
                    Popup(t, "+" + e.amount, healColor, 1f);
                    Juice.Burst(t.rt.position, healColor, 10, 300f, 0.5f, 24f, 300f);
                    Sfx.Dust();
                    yield return Wait(stepTime * 0.5f);
                    break;
                }
                case BattleEventType.KO:
                {
                    var t = View(e.target);
                    if (t == null) break;
                    t.SetHp(0);
                    t.SetKO(true);
                    Juice.Burst(t.rt.position, t.Enemy ? damageColor : new Color(0.6f, 0.6f, 0.8f), 25, 800f, 0.6f, 30f, -600f);
                    Juice.Shake(0.25f);
                    Sfx.TearBig();
                    yield return Wait(stepTime);
                    break;
                }
                case BattleEventType.Revive:
                {
                    var t = View(e.target);
                    if (t == null) break;
                    t.SetKO(false);
                    t.SetHp(e.amount);
                    Popup(t, "RETOUR !", goldColor, 1.1f);
                    Juice.Burst(t.rt.position, goldColor, 30, 700f, 0.7f, 30f, 200f);
                    Sfx.Ding();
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

    // L'attaquant fonce vers sa cible puis revient à sa place
    IEnumerator Lunge(FighterView a, FighterView t)
    {
        if (a == null || t == null) yield break;
        a.transform.parent.SetAsLastSibling();   // passe devant les autres cartes
        Vector2 to = a.rt.parent.InverseTransformPoint(t.rt.position);
        float d = stepTime * 0.35f / Speed;
        Sfx.Whoosh(a.Enemy ? 0.9f : 1.1f);
        Tween.Move(a.rt, to * 0.55f, d, Ease.InBack);
        yield return Wait(stepTime * 0.35f);
        Tween.Move(a.rt, Vector2.zero, d * 1.5f, Ease.OutCubic);
    }

    // Chiffre ou mot qui monte et disparaît au-dessus d'une carte
    void Popup(FighterView f, string text, Color color, float scale)
    {
        var p = Instantiate(popupTemplate, popupTemplate.transform.parent, false);
        p.gameObject.SetActive(true);
        p.text = text;
        p.color = color;
        var r = p.rectTransform;
        r.position = f.rt.position;
        r.anchoredPosition += new Vector2(Random.Range(-25f, 25f), 40f);
        r.localScale = Vector3.one * scale * 1.6f;
        float life = 0.9f / Mathf.Sqrt(Speed);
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
            v.SetHp(f.hp);
            v.SetKO(!f.Alive);
        }
        banner.alpha = 0f;
        skipBtn.gameObject.SetActive(false);
        speedBtn.gameObject.SetActive(false);

        bool win = result.winner == 0;
        if (win)
        {
            var r = SkyMap.Win(zone, level);
            resultTitle.text = "VICTOIRE !";
            resultTitle.color = goldColor;
            var lines = new List<string>();
            lines.Add("+" + r.dust + " poussière d'étoile" + (r.firstClear ? "   (1er passage ×3)" : ""));
            if (r.packs > 0) lines.Add("+" + r.packs + " booster");
            foreach (var s in r.specialPacks) lines.Add("+ " + Booster.SpecialName(s));
            if (r.title != null) lines.Add("\nNouveau titre :\n<color=#FFD24D>« " + r.title + " »</color>");
            if (r.firstClear && level == SkyMap.LevelsPerZone && zone + 1 < SkyMap.ZoneCount) lines.Add("\nNouvelle zone : " + SkyMap.ZoneSet(zone + 1) + " !");
            resultText.text = string.Join("\n", lines);
            Juice.Flash(new Color(1f, 0.9f, 0.5f, 0.5f), 0.5f);
            Juice.Burst(resultTitle.rectTransform.position, goldColor, 60, 1300f, 1f, 40f, -500f);
            Juice.BloomPulse(1.5f);
            Sfx.Reveal(Rarity.Nebuleuse, false);
        }
        else
        {
            SkyMap.Lose();
            resultTitle.text = "DÉFAITE";
            resultTitle.color = new Color(1f, 0.4f, 0.35f);
            resultText.text = "Essaie une autre équipe, ou un autre ordre :\nle Gardien devant, la Pouponnière derrière.\nOuvre des boosters pour trouver des cartes plus fortes.";
            Sfx.Error();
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

    public void Skip() => ShowResult();
    public void Continue() => GameManager.I.Show<SkyMapScreen>();
    public void Retry() => GameManager.I.Show<TeamScreen>();
}
