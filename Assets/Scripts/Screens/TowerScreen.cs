using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Tour sans fin : l'étage à battre, le record et ce qu'on y gagne. Règles dans Tower.
// Mise en page : objet Canvas/World/SafeArea/Screens/TowerScreen de la scène.
public class TowerScreen : GameScreen
{
    [SerializeField] Text recordText, floorText, infoText, rewardText;
    [SerializeField] Text[] ladder;         // les prochains étages et leur cadeau (le 1er = celui à battre)
    [SerializeField] RectTransform tower;   // image faite dans Blender (Tools/Tower)

    protected override void OnShow()
    {
        int floor = Tower.Next;
        recordText.text = Tower.Record > 0 ? Lang.F("Record : étage {0}", Tower.Record) : Lang.T("Pas encore de record");
        floorText.text = Lang.F("Étage {0}", floor);
        string set = CardDatabase.SetTitle(SkyMap.ZoneSet((floor - 1) % SkyMap.ZoneCount));
        for (int i = 0; i < ladder.Length; i++)
        {
            var r = Tower.Reward(floor + i);
            string gift = r.specialPacks.Count > 0 ? Lang.T("Booster rare") : r.packs > 0 ? Lang.F("{0} booster", r.packs) : Lang.F("{0} poussière", r.dust);
            ladder[i].text = Lang.F(Tower.IsBoss(floor + i) ? "Boss {0}" : "Étage {0}", floor + i) + "\n<size=30>" + gift + "</size>";
        }
        infoText.text = (Tower.IsBoss(floor) ? "<color=#FF8A70>" + Lang.T("Boss") + "</color>  ·  " : "") + set + PowerLabel(floor);
        rewardText.text = Lang.F("À gagner : {0}", RewardLabel(Tower.Reward(floor)));
        tower.localScale = Vector3.one * 0.9f;
        Tween.Scale(tower, 1f, 0.5f, Ease.OutBack);
    }

    // Force gagnée par les ennemis avec les étages : « · ennemis +12 % » (rien avant l'étage 41)
    public static string PowerLabel(int floor)
    {
        int p = Mathf.RoundToInt((Tower.Growth(floor) - 1f) * 100f);
        return p > 0 ? "  ·  " + Lang.F("ennemis +{0} %", p) : "";
    }

    static string RewardLabel(BattleReward r)
    {
        var parts = new List<string> { Lang.F("{0} poussière", r.dust) };
        if (r.packs > 0) parts.Add(Lang.F("{0} booster", r.packs));
        foreach (var s in r.specialPacks) parts.Add(Booster.SpecialName(s));
        return string.Join(" + ", parts);
    }

    // ---------- Actions des boutons (réglées dans l'Inspector) ----------

    public void Climb()
    {
        TeamScreen.Prepare(Tower.Zone, Tower.Next);
        GameManager.I.Show<TeamScreen>();
    }

    public void Back() => GameManager.I.Show<SkyMapScreen>();
}
