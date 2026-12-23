using UnityEngine;
using UnityEngine.UI;

// Écran d'accueil : titre, booster qui flotte, bouton OUVRIR, accès à la collection.
// Mise en page : objet Canvas/World/SafeArea/Screens/HomeScreen de la scène.
// Les boutons appellent les méthodes publiques ci-dessous (réglées dans l'Inspector, "On Pressed").
public class HomeScreen : GameScreen
{
    [SerializeField] Graphic title;   // le logo (image Assets/Art/Logo/Logo.png, fabriquée par Tools/Logo/make_logo.py)
    [SerializeField] Text timerText, dustText, packCountText;
    [SerializeField] PackView pack;
    [SerializeField] RectTransform badge;
    [SerializeField] JuicyButton openBtn, collBtn, packBtn;
    [SerializeField] float packScale = 0.9f;
    [SerializeField] JuicyButton specialBtn;
    [SerializeField] JuicyButton combatBtn;
    [SerializeField] JuicyButton albumBtn;      // album favori des boosters (On Pressed → NextBoosterSet)
    [SerializeField] JuicyButton missionsBtn;   // ouvre MissionsPanel
    [SerializeField] MissionsPanel missionsPanel;
    [SerializeField] GameObject[] cheatButtons;   // +5 et +SPÉCIAUX : visibles seulement en cheat mode (Réglages)    // verrouillé tant qu'on n'a pas SkyMap.CardsToUnlock cartes différentes   // boosters spéciaux gagnés en combat (caché s'il n'y en a pas)

    int lastPacks = -1;
    int lastSeconds, lastDust, lastOwned, lastSpecial, lastWaiting;   // textes réécrits seulement quand la valeur change (pas de texte neuf à chaque image)
    bool busy;
    float messageUntil;   // un message remplace le minuteur jusqu'à ce moment

    protected override void OnShow()
    {
        busy = false;
        lastPacks = -1;
        lastSeconds = lastDust = lastOwned = lastSpecial = lastWaiting = int.MinValue;
        missionsPanel.Close();
        Daily.Check();
        RefreshAlbum();
        pack.rt.localScale = Vector3.one * packScale;
        packBtn.baseScale = packScale;
        foreach (var b in cheatButtons) b.SetActive(SettingsScreen.CheatMode);
        Refresh();
    }

    void Update()
    {
        Save.UpdatePackTimer();
        Daily.Check();   // minuit peut passer pendant que l'accueil est affiché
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
        if (seconds != lastSeconds && Time.time >= messageUntil)
        {
            lastSeconds = seconds;
            timerText.text = seconds < 0
                ? "Réserve de boosters pleine"
                : "Prochain booster dans " + FormatTime(Save.TimeToNextPack);
        }
        if (d.dust != lastDust) { lastDust = d.dust; dustText.text = d.dust.ToString(); }
        if (d.specialPacks.Count != lastSpecial)
        {
            lastSpecial = d.specialPacks.Count;
            specialBtn.gameObject.SetActive(lastSpecial > 0);
            if (lastSpecial > 0) specialBtn.label.text = "BOOSTERS SPÉCIAUX  x" + lastSpecial;
        }
        int waiting = Daily.Waiting;
        if (waiting != lastWaiting)
        {
            lastWaiting = waiting;
            missionsBtn.label.text = waiting > 0 ? "MISSIONS  (" + waiting + ")" : "MISSIONS";
            missionsBtn.SetColor(waiting > 0 ? Gui.Gold : Gui.Purple);
        }
        int owned = Save.UniqueOwned;
        if (owned != lastOwned)
        {
            lastOwned = owned;
            collBtn.label.text = "COLLECTION  " + owned + "/" + CardDatabase.Count + (AlbumRewards.FirstPending >= 0 ? "  ★" : "");   // ★ = un cadeau d'album attend
            bool open = owned >= SkyMap.CardsToUnlock;
            combatBtn.label.text = open ? "COMBAT" : "COMBAT   " + owned + "/" + SkyMap.CardsToUnlock + " cartes";
            combatBtn.SetColor(open ? new Color(0.85f, 0.25f, 0.35f) : Gui.Grey);
        }
    }

    static string FormatTime(System.TimeSpan t) => ((int)t.TotalMinutes).ToString("00") + ":" + t.Seconds.ToString("00");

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

    // Ouvre le 1er booster spécial de la réserve (gagné en combat)
    public void OpenSpecial()
    {
        if (busy || Save.Data.specialPacks.Count == 0) return;
        busy = true;
        OpeningScreen.pendingSpecial = 0;
        Juice.Flash(new Color(1f, 0.85f, 0.4f, 0.6f), 0.4f);
        Juice.Burst(specialBtn.RT.position, Gui.Gold, 40, 1100f, 0.8f, 36f, -600f);
        Sfx.Whoosh(0.8f);
        Tween.Delay(this, 0.3f, () => GameManager.I.Show<OpeningScreen>());
    }

    public void ShowSkyMap()
    {
        if (!SkyMap.Unlocked)
        {
            // Pas encore assez de cartes : le bouton frétille et le minuteur dit pourquoi
            combatBtn.Wiggle();
            ShowMessage("Il faut " + SkyMap.CardsToUnlock + " cartes différentes pour combattre (tu en as " + Save.UniqueOwned + ")");
            return;
        }
        GameManager.I.Show<SkyMapScreen>();
    }

    // Passe à l'album favori suivant (tous, puis chaque album)
    public void NextBoosterSet()
    {
        var sets = CardDatabase.Sets;
        int i = sets.IndexOf(Save.Data.boosterSet) + 1;   // « tous » = -1
        Save.Data.boosterSet = i < sets.Count ? sets[i] : "";
        Save.Write();
        RefreshAlbum();
        ShowMessage(i < sets.Count ? "Environ 1 carte sur 2 viendra de cet album" : "Les cartes viennent de tous les albums");
    }

    void RefreshAlbum()
    {
        bool chosen = CardDatabase.Sets.Contains(Save.Data.boosterSet);
        albumBtn.label.text = "ALBUM : " + (chosen ? Save.Data.boosterSet : "TOUS");
        albumBtn.SetColor(chosen ? Gui.Purple : Gui.Grey);
    }

    // Message à la place du minuteur, pendant 3 s
    void ShowMessage(string text)
    {
        timerText.text = text;
        messageUntil = Time.time + 3f;
        lastSeconds = int.MinValue;
        Tween.Punch(timerText.rectTransform, 0.2f, 0.4f);
    }

    public void ShowCollection() => GameManager.I.Show<CollectionScreen>();

    public void ShowSettings() => GameManager.I.Show<SettingsScreen>();

    // Boutons de triche (cheat mode, dans les Réglages)
    public void AddDebugSpecialPacks()
    {
        var sets = CardDatabase.Sets;
        Save.Data.specialPacks.Add(Booster.SpecialAlbum(sets[Random.Range(0, sets.Count)]));
        Save.Data.specialPacks.Add(Booster.SpecialRare);
        Save.Write();
    }

    public void AddDebugPacks()
    {
        Save.Data.packs += 5;
        Save.Write();
    }
}
