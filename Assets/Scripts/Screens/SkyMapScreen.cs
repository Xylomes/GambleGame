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

    // Zone affichée : gardée d'une visite à l'autre (on revient sur la zone où on joue)
    static int zone = -1;

    protected override void OnShow()
    {
        if (zone < 0) zone = CurrentZone();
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

    // ---------- Actions des boutons (réglées dans l'Inspector) ----------

    public void PrevZone() { if (zone <= 0) { prevBtn.Wiggle(); return; } zone--; Sfx.Whoosh(1.3f); Refresh(true); }
    public void NextZone() { if (zone >= SkyMap.ZoneCount - 1) { nextBtn.Wiggle(); return; } zone++; Sfx.Whoosh(1.3f); Refresh(true); }
    public void Back() => GameManager.I.Show<HomeScreen>();
}
