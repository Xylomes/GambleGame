using UnityEngine;
using UnityEngine.UI;

// Fenêtre MISSIONS de l'accueil : cadeau du jour (ligne 0) et les 3 missions (lignes 1 à 3).
// Mise en page : objet HomeScreen/MissionsPanel de la scène. Chaque bouton appelle Take(n° de ligne).
public class MissionsPanel : MonoBehaviour
{
    [SerializeField] Text[] titles, descs;
    [SerializeField] JuicyButton[] buttons;

    public void Open()
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        Refresh();
        var w = transform.GetChild(0);
        w.localScale = Vector3.one * 0.85f;
        Tween.Scale(w, 1f, 0.3f, Ease.OutBack);
        Sfx.Whoosh(1.2f);
    }

    public void Close() => gameObject.SetActive(false);

    void Refresh()
    {
        Daily.Check();
        var d = Save.Data;
        SetRow(0, Lang.F("Cadeau du jour {0} / {1}", d.streak, Daily.StreakDays), Daily.GiftText + "   ·   " + Lang.T("reviens demain pour la suite"), d.giftTaken, true, "");
        for (int i = 0; i < Daily.MissionCount; i++)
            SetRow(i + 1, Daily.Name(i), Lang.F("+{0} poussière et {1} booster", Daily.MissionDust, Daily.MissionPacks),
                d.missionTaken[i], Daily.CanTake(i), d.missionProgress[i] + " / " + Daily.Goal(i));
    }

    void SetRow(int row, string title, string desc, bool taken, bool ready, string progress)
    {
        titles[row].text = title;
        descs[row].text = desc;
        var b = buttons[row];
        b.interactable = !taken && ready;
        b.label.text = taken ? Lang.T("PRIS") : ready ? Lang.T("PRENDRE") : progress;
        b.SetColor(b.interactable ? Gui.Gold : Gui.Grey);
    }

    // Bouton d'une ligne (réglé dans l'Inspector)
    public void Take(int row)
    {
        if (row == 0 ? Daily.TakeGift() : Daily.TakeMission(row - 1))
        {
            Sfx.Dust();
            Juice.Burst(buttons[row].RT.position, Gui.Gold, 30, 900f, 0.8f, 32f, -600f);
        }
        Refresh();
    }
}
