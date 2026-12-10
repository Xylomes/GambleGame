using UnityEngine;
using UnityEngine.UI;

// Écran d'accueil : titre, booster qui flotte, bouton OUVRIR, accès à la collection
public class HomeScreen : GameScreen
{
    PackView pack;
    JuicyButton openBtn, collBtn, packBtn;
    Text timerText, dustText, packCountText, title;
    RectTransform badge;
    int lastPacks = -1;
    bool busy;

    public override void Init()
    {
        title = Gui.Txt("Title", rt, "CIEL\nPROFOND", 130, Color.white);
        title.rectTransform.Place(0f, -260f, 1000f, 320f, 0.5f, 1f);
        title.lineSpacing = 0.8f;
        title.Shadowed(6f, 0.6f);
        var sub = Gui.Txt("Subtitle", rt, "Collectionne les merveilles du cosmos", 34, new Color(0.85f, 0.85f, 1f, 0.7f));
        sub.rectTransform.Place(0f, -455f, 1000f, 60f, 0.5f, 1f);

        dustText = Gui.DustCounter(rt);

        // Le booster flotte, avec des rayons de lumière qui tournent derrière
        var floater = Gui.Rect("Floater", rt).Place(0f, 40f, 10f, 10f);
        floater.gameObject.AddComponent<Bob>();
        var rays = Gui.Img("Rays", floater, Proc.Rays, new Color(1f, 0.85f, 0.6f, 0.25f));
        rays.rectTransform.Place(0f, 0f, 1400f, 1400f);
        rays.gameObject.AddComponent<Spinner>().speed = 10f;

        pack = PackView.Create(floater);
        pack.rt.localScale = Vector3.one * 0.9f;
        packBtn = pack.gameObject.AddComponent<JuicyButton>();
        packBtn.baseScale = 0.9f;
        packBtn.onClick = OpenPack;

        badge = Gui.Img("Badge", pack.rt, Proc.Circle, new Color(1f, 0.3f, 0.45f)).rectTransform;
        badge.Place(PackView.W * 0.5f - 20f, PackView.H * 0.5f - 40f, 130f, 130f);
        packCountText = Gui.Txt("Count", badge, "x3", 50, Color.white);
        packCountText.rectTransform.Stretch();

        openBtn = Gui.Button(rt, "OUVRIR", Gui.Gold, 620f, 170f, 64);
        openBtn.RT.Place(0f, 450f, 620f, 170f, 0.5f, 0f);
        openBtn.onClick = OpenPack;

        timerText = Gui.Txt("Timer", rt, "", 32, new Color(1f, 1f, 1f, 0.75f));
        timerText.rectTransform.Place(0f, 335f, 1000f, 50f, 0.5f, 0f);

        collBtn = Gui.Button(rt, "COLLECTION", Gui.Purple, 620f, 140f, 48);
        collBtn.RT.Place(0f, 190f, 620f, 140f, 0.5f, 0f);
        collBtn.onClick = () => GameManager.I.Show<CollectionScreen>();

        // Bouton son ON / OFF
        var soundBtn = Gui.Button(rt, Sfx.Muted ? "MUET" : "SON", Gui.Grey, 150f, 90f, 32);
        soundBtn.RT.Place(105f, -80f, 150f, 90f, 0f, 1f);
        soundBtn.onClick = () =>
        {
            Sfx.Muted = !Sfx.Muted;
            soundBtn.label.text = Sfx.Muted ? "MUET" : "SON";
            soundBtn.SetColor(Sfx.Muted ? new Color(0.6f, 0.25f, 0.3f) : Gui.Grey);
        };
        if (Sfx.Muted) soundBtn.SetColor(new Color(0.6f, 0.25f, 0.3f));

        // TODO : bouton de test temporaire, +5 boosters (présent dans toutes les versions pour l'instant, à enlever plus tard)
        var dbg = Gui.Button(rt, "+5", Gui.Grey, 120f, 90f, 36);
        dbg.RT.Place(260f, -80f, 120f, 90f, 0f, 1f);
        dbg.onClick = () => { Save.Data.packs += 5; Save.Write(); };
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
        timerText.text = d.packs >= Save.MaxPacks
            ? "Réserve de boosters pleine"
            : "Prochain booster dans " + FormatTime(Save.TimeToNextPack);
        dustText.text = d.dust.ToString();
        collBtn.label.text = "COLLECTION  " + Save.UniqueOwned + "/" + CardDatabase.Count;
    }

    static string FormatTime(System.TimeSpan t) => ((int)t.TotalMinutes).ToString("00") + ":" + t.Seconds.ToString("00");

    void OpenPack()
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
        Tween.Scale(pack.rt, 1.3f, 0.3f, Ease.InBack, 0f, () => GameManager.I.Show<OpeningScreen>());
    }
}
