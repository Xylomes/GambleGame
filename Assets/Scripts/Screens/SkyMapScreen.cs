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
    [SerializeField] Text dustText, towerText;
    [SerializeField] RectTransform progressFill;        // ancre droite = part des niveaux battus
    [SerializeField] RawImage back;                     // photo du boss de la zone, en fond
    [SerializeField] AspectRatioFitter backFitter;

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
        zoneName.text = CardDatabase.SetTitle(SkyMap.ZoneSet(zone));
        progressFill.anchorMax = new Vector2(cleared / (float)SkyMap.LevelsPerZone, 1f);
        towerText.text = Lang.T("Tour sans fin") + "\n<size=32>" + (Tower.Record > 0 ? Lang.F("Étage {0}", Tower.Next) : Lang.T("Commencer l'étage 1")) + "</size>";
        zoneInfo.text = Lang.F("Zone {0} / {1}   ·   {2} / {3} niveaux", zone + 1, SkyMap.ZoneCount, cleared, SkyMap.LevelsPerZone);
        string title = SkyMap.Title(zone);
        bool hasTitle = Save.Data.titles.Contains(title);
        zoneTitle.text = hasTitle ? "★ " + Lang.T(title) + " ★" : Lang.F("Bats le boss pour gagner le titre « {0} »", Lang.T(title));
        zoneTitle.color = hasTitle ? Gui.Gold : Gui.Mute;
        lockedText.gameObject.SetActive(!unlocked);
        if (!unlocked) lockedText.text = Lang.F("Zone verrouillée\nBats le boss de « {0} »\npour l'ouvrir", CardDatabase.SetTitle(SkyMap.ZoneSet(zone - 1)));
        prevBtn.SetColor(zone > 0 ? Gui.Surface : Gui.Grey);
        nextBtn.SetColor(zone < SkyMap.ZoneCount - 1 ? Gui.Surface : Gui.Grey);
        dustText.text = Save.Data.dust.ToString();
        titlesBtn.label.text = Lang.T("Titres") + "\n<size=32>" + OwnedTitles() + " / " + SkyMap.ZoneCount + "</size>";

        var boss = SkyMap.Boss(zone);
        var photo = boss != null ? Proc.Photo(boss) : null;
        back.gameObject.SetActive(photo != null);
        if (photo != null) { back.texture = photo; backFitter.aspectRatio = photo.width / (float)photo.height; }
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
            name.text = (owned ? "★ " : "") + Lang.T(title);
            name.color = owned ? Gui.Gold : Gui.Mute;
            var boss = SkyMap.Boss(z);
            desc.text = owned ? Lang.F("Boss de « {0} » battu", CardDatabase.SetTitle(SkyMap.ZoneSet(z)))
                : !SkyMap.ZoneUnlocked(z) ? Lang.F("Zone « {0} » verrouillée", CardDatabase.SetTitle(SkyMap.ZoneSet(z)))
                : Lang.F("Bats {0} (niveau 10 de « {1} »)", boss.name, CardDatabase.SetTitle(SkyMap.ZoneSet(z)));
            row.GetComponent<Graphic>().color = owned ? new Color(0.35f, 0.27f, 0.08f, 0.9f) : Gui.Surface;
        }
        var d = Save.Data;
        titlesHint.text = Lang.F("{0} / {1} titres   ·   combats gagnés : {2}   ·   perdus : {3}", OwnedTitles(), SkyMap.ZoneCount, d.battlesWon, d.battlesLost);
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
    public void OpenTower() => GameManager.I.Show<TowerScreen>();
    public void Back() => GameManager.I.Show<HomeScreen>();
}
