using UnityEngine;
using UnityEngine.UI;

// Carte du ciel (combat contre les bots) : une zone par album, 10 niveaux chacune, le 10e est un boss.
// Mise en page : objet Canvas/World/SafeArea/Screens/SkyMapScreen de la scène (10 LevelNode posés en chemin).
// Toucher un niveau débloqué → écran de préparation de l'équipe (TeamScreen).
public class SkyMapScreen : GameScreen
{
    [SerializeField] Text zoneName, zoneInfo, zoneTitle, lockedText;
    [SerializeField] JuicyButton prevBtn, nextBtn;
    [SerializeField] LevelNode[] nodes = new LevelNode[SkyMap.LevelsPerZone];
    [SerializeField] Text dustText;

    [Header("Titres (bouton TITRES en haut à gauche → fenêtre TitlesPanel)")]
    [SerializeField] JuicyButton titlesBtn;
    [SerializeField] GameObject titlesPanel;
    [SerializeField] Text titlesHint;                   // nombre de titres + combats gagnés / perdus
    [SerializeField] RectTransform titleRowTemplate;    // modèle d'une ligne (désactivé) : enfants "Syntax" (titre) et "Desc" (album)

    // Zone affichée : gardée d'une visite à l'autre (on revient sur la zone où on joue)
    static int zone = -1;

    protected override void OnShow()
    {
        if (zone < 0) zone = CurrentZone();
        titlesPanel.SetActive(false);
        Refresh(true);
    }

    // La dernière zone débloquée
    static int CurrentZone()
    {
        int z = 0;
        while (z + 1 < SkyMap.ZoneCount && SkyMap.ZoneUnlocked(z + 1)) z++;
        return z;
    }

    void Refresh(bool pop)
    {
        zone = Mathf.Clamp(zone, 0, SkyMap.ZoneCount - 1);
        bool unlocked = SkyMap.ZoneUnlocked(zone);
        int cleared = SkyMap.Cleared(zone);
        zoneName.text = SkyMap.ZoneSet(zone);
        zoneInfo.text = "Zone " + (zone + 1) + " / " + SkyMap.ZoneCount + "   ·   " + cleared + " / " + SkyMap.LevelsPerZone + " niveaux";
        string title = SkyMap.Title(zone);
        bool hasTitle = Save.Data.titles.Contains(title);
        zoneTitle.text = hasTitle ? "★ " + title + " ★" : "Bats le boss pour gagner le titre « " + title + " »";
        zoneTitle.color = hasTitle ? Gui.Gold : new Color(0.75f, 0.75f, 0.9f);
        lockedText.gameObject.SetActive(!unlocked);
        if (!unlocked) lockedText.text = "Zone verrouillée\nBats le boss de « " + SkyMap.ZoneSet(zone - 1) + " » pour l'ouvrir";
        prevBtn.SetColor(zone > 0 ? Gui.Purple : Gui.Grey);
        nextBtn.SetColor(zone < SkyMap.ZoneCount - 1 ? Gui.Purple : Gui.Grey);
        dustText.text = Save.Data.dust.ToString();
        titlesBtn.label.text = "TITRES " + OwnedTitles() + "/" + SkyMap.ZoneCount;

        var boss = SkyMap.Boss(zone);
        for (int i = 0; i < nodes.Length; i++)
        {
            int level = i + 1;
            var node = nodes[i];
            node.Setup(level, SkyMap.LevelUnlocked(zone, level), level <= cleared, level == SkyMap.LevelsPerZone ? boss : null);
            node.Button.onClick = () => Play(level);
            if (pop)
            {
                node.transform.localScale = Vector3.zero;
                Tween.Scale(node.transform, 1f, 0.35f, Ease.OutBack, i * 0.04f);
            }
        }
    }

    void Play(int level)
    {
        if (!SkyMap.LevelUnlocked(zone, level)) return;
        TeamScreen.Prepare(zone, level);
        GameManager.I.Show<TeamScreen>();
    }

    static int OwnedTitles()
    {
        int n = 0;
        for (int z = 0; z < SkyMap.ZoneCount; z++) if (Save.Data.titles.Contains(SkyMap.Title(z))) n++;
        return n;
    }

    // Une ligne par zone : titre doré si gagné, sinon grisé avec le boss à battre
    void BuildTitles()
    {
        titleRowTemplate.gameObject.SetActive(false);
        var list = titleRowTemplate.parent;
        for (int i = list.childCount - 1; i >= 0; i--)
            if (list.GetChild(i) != titleRowTemplate) Destroy(list.GetChild(i).gameObject);
        for (int z = 0; z < SkyMap.ZoneCount; z++)
        {
            string title = SkyMap.Title(z);
            bool owned = Save.Data.titles.Contains(title);
            var row = Instantiate(titleRowTemplate, list, false);
            row.gameObject.SetActive(true);
            var name = row.Find("Syntax").GetComponent<Text>();
            var desc = row.Find("Desc").GetComponent<Text>();
            name.text = owned ? "★ " + title : title;
            name.color = owned ? Gui.Gold : new Color(0.55f, 0.55f, 0.7f);
            var boss = SkyMap.Boss(z);
            desc.text = owned ? "Boss de « " + SkyMap.ZoneSet(z) + " » battu"
                : !SkyMap.ZoneUnlocked(z) ? "Zone « " + SkyMap.ZoneSet(z) + " » verrouillée"
                : "Bats " + (boss != null ? boss.name : "le boss") + " (niveau 10 de « " + SkyMap.ZoneSet(z) + " »)";
            row.GetComponent<Graphic>().color = owned ? new Color(0.35f, 0.27f, 0.08f, 0.9f) : new Color(0.12f, 0.12f, 0.22f, 0.9f);
        }
        var d = Save.Data;
        titlesHint.text = OwnedTitles() + " / " + SkyMap.ZoneCount + " titres   ·   combats gagnés : " + d.battlesWon + "   ·   perdus : " + d.battlesLost;
    }

    // ---------- Actions des boutons (réglées dans l'Inspector) ----------

    public void ShowTitles()
    {
        BuildTitles();
        titlesPanel.SetActive(true);
        titlesPanel.transform.SetAsLastSibling();
        var w = titlesPanel.transform.GetChild(0);
        w.localScale = Vector3.one * 0.85f;
        Tween.Scale(w, 1f, 0.3f, Ease.OutBack);
        Sfx.Whoosh(1.2f);
    }
    public void HideTitles() => titlesPanel.SetActive(false);

    public void PrevZone() { if (zone <= 0) { prevBtn.Wiggle(); return; } zone--; Sfx.Whoosh(1.3f); Refresh(true); }
    public void NextZone() { if (zone >= SkyMap.ZoneCount - 1) { nextBtn.Wiggle(); return; } zone++; Sfx.Whoosh(1.3f); Refresh(true); }
    public void Back() => GameManager.I.Show<HomeScreen>();
}
