using UnityEngine;
using UnityEngine.UI;

// Écran d'accueil : titre, booster qui flotte, bouton OUVRIR, accès à la collection.
// Mise en page : objet Canvas/World/SafeArea/Screens/HomeScreen de la scène.
// Les boutons appellent les méthodes publiques ci-dessous (réglées dans l'Inspector, "On Pressed").
public class HomeScreen : GameScreen
{
    [SerializeField] Text title;
    [SerializeField] Text timerText, dustText, packCountText;
    [SerializeField] PackView pack;
    [SerializeField] RectTransform badge;
    [SerializeField] JuicyButton openBtn, collBtn, packBtn, soundBtn;
    [SerializeField] Color mutedColor = new Color(0.6f, 0.25f, 0.3f);
    [SerializeField] float packScale = 0.9f;

    int lastPacks = -1;
    int lastSeconds, lastDust, lastOwned;   // textes réécrits seulement quand la valeur change (pas de texte neuf à chaque image)
    bool busy;

    protected override void OnShow()
    {
        busy = false;
        lastPacks = -1;
        lastSeconds = lastDust = lastOwned = int.MinValue;
        pack.rt.localScale = Vector3.one * packScale;
        packBtn.baseScale = packScale;
        UpdateSoundButton();
        Refresh();
    }

    void Update()
    {
        Save.UpdatePackTimer();
        Refresh();
        title.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 2f) * 0.015f);
    }

    void Refresh()
    {
        var d = Save.Data;
        if (d.packs != lastPacks)
        {
            badge.gameObject.SetActive(d.packs > 0);
            if (lastPacks >= 0 && d.packs > lastPacks)
            {
                Tween.Punch(badge, 0.5f, 0.6f);
                Sfx.Ding();
                Juice.Burst(badge.position, new Color(1f, 0.4f, 0.6f), 20, 600f, 0.6f, 30f, -400f);
            }
            lastPacks = d.packs;
            packCountText.text = "x" + d.packs;
            openBtn.interactable = d.packs > 0;
            openBtn.SetColor(d.packs > 0 ? Gui.Gold : Gui.Grey);
        }
        int seconds = d.packs >= Save.MaxPacks ? -1 : (int)Save.TimeToNextPack.TotalSeconds;
        if (seconds != lastSeconds)
        {
            lastSeconds = seconds;
            timerText.text = seconds < 0
                ? "Réserve de boosters pleine"
                : "Prochain booster dans " + FormatTime(Save.TimeToNextPack);
        }
        if (d.dust != lastDust) { lastDust = d.dust; dustText.text = d.dust.ToString(); }
        int owned = Save.UniqueOwned;
        if (owned != lastOwned) { lastOwned = owned; collBtn.label.text = "COLLECTION  " + owned + "/" + CardDatabase.Count; }
    }

    static string FormatTime(System.TimeSpan t) => ((int)t.TotalMinutes).ToString("00") + ":" + t.Seconds.ToString("00");

    void UpdateSoundButton()
    {
        soundBtn.label.text = Sfx.Muted ? "MUET" : "SON";
        soundBtn.SetColor(Sfx.Muted ? mutedColor : Gui.Grey);
    }

    // ---------- Actions des boutons ----------

    public void OpenPack()
    {
        if (busy) return;
        if (Save.Data.packs <= 0)
        {
            packBtn.Wiggle();
            Tween.Punch(timerText.rectTransform, 0.2f, 0.4f);
            return;
        }
        busy = true;
        Save.Data.packs--;
        Save.UpdatePackTimer();
        Save.Write();

        Juice.Shake(0.3f);
        Juice.BloomPulse(2f);
        Sfx.Whoosh(0.8f);
        Juice.Flash(new Color(1f, 1f, 1f, 0.6f), 0.4f);
        Juice.Burst(pack.rt.position, new Color(0.8f, 0.6f, 1f), 40, 1200f, 0.8f, 40f, -600f);
        Tween.Scale(pack.rt, 1.3f, 0.3f, Ease.InBack);
        // Changement d'écran sur un minuteur à part : si on touche le booster pendant l'animation,
        // l'animation du bouton remplace celle-ci, et l'écran ne changeait jamais (bug du 10/12/2026).
        Tween.Delay(this, 0.3f, () => GameManager.I.Show<OpeningScreen>());
    }

    public void ShowCollection() => GameManager.I.Show<CollectionScreen>();

    public void ToggleSound()
    {
        Sfx.Muted = !Sfx.Muted;
        UpdateSoundButton();
    }

    // TODO : bouton de test temporaire (+5 boosters), présent dans toutes les versions pour l'instant, à enlever plus tard
    public void AddDebugPacks()
    {
        Save.Data.packs += 5;
        Save.Write();
    }
}
