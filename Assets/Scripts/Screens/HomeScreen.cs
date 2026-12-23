using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Écran d'accueil : un décor par album, booster qui flotte, bouton OUVRIR, événement du ciel.
// L'album affiché est l'album favori des boosters : glisser, ou toucher un booster des côtés (PackCarousel), pour en changer.
// Mise en page : objet Canvas/World/SafeArea/Screens/HomeScreen de la scène.
// Les boutons appellent les méthodes publiques ci-dessous (réglées dans l'Inspector, "On Pressed").
public class HomeScreen : GameScreen, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField] Graphic title;   // le logo (image Assets/Art/Logo/Logo.png, fabriquée par Tools/Logo/make_logo.py)
    [SerializeField] Text timerText, dustText, packCountText;
    [SerializeField] PackView pack;
    [SerializeField] RectTransform badge;
    [SerializeField] JuicyButton openBtn, packBtn;
    [SerializeField] float packMinScale = 0.8f, packMaxScale = 1.15f;   // le booster remplit la place libre
    [SerializeField] RectTransform packArea;                                 // la place libre entre le titre et les boutons
    [SerializeField] JuicyButton specialBtn;
    [SerializeField] MissionsPanel missionsPanel;
    [SerializeField] JuicyButton eventBtn;      // événement du vrai ciel (caché les autres jours)
    [SerializeField] GameObject eventOpen;      // le mot « Ouvrir », caché quand le booster est déjà pris
    [SerializeField] GameObject[] cheatButtons;   // +5 et +SPÉCIAUX : visibles seulement en cheat mode (Réglages)

    [System.Serializable]
    class AlbumLook { public string set; public Texture globe; public string photoKey; }   // globe = astre détouré à l'horizon ; sinon photo plein écran

    [Header("Décor des albums (le 1er = tous les albums, avec les cartes de la vitrine)")]
    [SerializeField] AlbumLook[] looks;
    [SerializeField] Text albumTitle, albumCount, showcaseText;
    [SerializeField] RawImage globe, photo;
    [SerializeField] AspectRatioFitter photoFitter;
    [SerializeField] PackCarousel carousel;
    [Header("Objectif des débutants : débloquer le combat (caché ensuite)")]
    [SerializeField] GameObject goal;
    [SerializeField] Text goalText;
    [SerializeField] RectTransform goalFill;     // ancre droite = part des cartes déjà obtenues
    [Header("Changement d'album (style Cinéma) : un trait d'or balaie l'écran, l'ancien décor reste derrière le rideau")]
    [SerializeField] RectTransform curtain;      // masque penché ; l'ancien décor y est copié
    [SerializeField] RectTransform goldLine;     // le trait, au bord du rideau (même inclinaison)
    [SerializeField] float wipeTime = 0.9f;
    [SerializeField] float showcaseTime = 6f, openWidth = 970f, openWidthWithSpecial = 620f;

    int lastPacks = -1;
    int album, showcaseIndex;      // album : 0 = tous, puis l'ordre de CardDatabase.Sets
    float nextShowcase, lastFree;
    int lastSeconds, lastDust, lastSpecial;   // textes réécrits seulement quand la valeur change (pas de texte neuf à chaque image)
    bool busy;
    SkyEvent skyEvent;
    int eventDay;
    float messageUntil;   // un message remplace le minuteur jusqu'à ce moment

    protected override void OnShow()
    {
        busy = false;
        EndWipe();
        lastPacks = -1;
        lastSeconds = lastDust = lastSpecial = int.MinValue;
        missionsPanel.Close();
        Daily.Check();
        RefreshEvent();
        album = CardDatabase.Sets.IndexOf(Save.Data.boosterSet) + 1;
        showcaseIndex = 0;
        RefreshGoal();
        RefreshAlbum(0);
        lastFree = 0f;
        FitPack();
        foreach (var b in cheatButtons) b.SetActive(SettingsScreen.CheatMode);
        Refresh();
    }

    void Update()
    {
        Save.UpdatePackTimer();
        Daily.Check();   // minuit peut passer pendant que l'accueil est affiché
        Refresh();
        FitPack();
        UpdateShowcase();
        title.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 2f) * 0.015f);
    }

    void RefreshGoal()
    {
        int owned = Save.UniqueOwned;
        goal.SetActive(!SkyMap.InProgress && owned < SkyMap.CardsToUnlock);
        goalText.text = Lang.F("Combat débloqué à {0} cartes : {1} / {0}", SkyMap.CardsToUnlock, owned);
        goalFill.anchorMax = new Vector2(Mathf.Clamp01(owned / (float)SkyMap.CardsToUnlock), 1f);
    }

    // Le booster grandit avec la place libre (téléphones plus ou moins longs)
    void FitPack()
    {
        float free = packArea.rect.height;
        if (busy || free <= 0f || Mathf.Approximately(free, lastFree)) return;
        lastFree = free;
        packBtn.baseScale = Mathf.Clamp(free / (PackView.H * 1.12f), packMinScale, packMaxScale);
        pack.rt.localScale = Vector3.one * packBtn.baseScale;
        carousel.SetPackScale(packBtn.baseScale);
    }

    // ---------- Albums ----------

    int AlbumCount => CardDatabase.Sets.Count + 1;
    AlbumLook Look(int i) { string set = i == 0 ? "" : CardDatabase.Sets[i - 1]; return System.Array.Find(looks, l => l.set == set) ?? looks[0]; }   // album sans décor : celui de « tous »

    public void PreviousAlbum() => ChangeAlbum(-1);
    public void NextAlbum() => ChangeAlbum(1);

    void ChangeAlbum(int dir)
    {
        if (busy) return;
        carousel.Finish();
        album = (album + dir + AlbumCount) % AlbumCount;
        Save.Data.boosterSet = album == 0 ? "" : CardDatabase.Sets[album - 1];
        Sfx.Whoosh(0.8f);
        StartWipe(dir);
        RefreshAlbum(dir);
        ShowMessage(Lang.T(album > 0 ? "Environ 1 carte sur 2 viendra de cet album" : "Les cartes viennent de tous les albums"));
    }

    GameObject oldDecor;

    // L'ancien décor est copié dans le rideau, qui sort de l'écran : il découvre le nouveau
    void StartWipe(int dir)
    {
        EndWipe();
        var g = globe.gameObject.activeSelf ? globe : photo;
        oldDecor = Instantiate(g.gameObject, g.transform.parent);
        var old = (RectTransform)oldDecor.transform;
        oldDecor.GetComponent<RawImage>().canvasRenderer.SetAlpha(1f);
        Destroy(oldDecor.GetComponent<AspectRatioFitter>());
        old.sizeDelta = g.rectTransform.rect.size;
        old.anchorMin = old.anchorMax = new Vector2(0.5f, 0.5f);
        old.position = g.transform.position;
        Vector3 place = g.transform.position;
        old.SetParent(curtain, true);
        curtain.gameObject.SetActive(true);
        goldLine.gameObject.SetActive(true);
        float edge = curtain.rect.width / 2f, end = 760f;   // 760 : bord de l'écran + inclinaison du trait
        Tween.Run(curtain, Tween.ChMove, wipeTime, Ease.InOutQuad, k =>
        {
            float x = Mathf.Lerp(end, -end, k) * dir;       // le trait ; l'ancien décor est du côté où il va
            goldLine.anchoredPosition = new Vector2(x, 0f);
            curtain.anchoredPosition = new Vector2(x - edge * dir, 0f);
            if (oldDecor != null) old.SetPositionAndRotation(place, Quaternion.identity);   // l'image, elle, ne bouge pas
        }, () => { EndWipe(); Save.Write(); });   // après le trait : écrire sur le téléphone fait sauter des images
    }

    void EndWipe()
    {
        if (oldDecor != null) Destroy(oldDecor);
        oldDecor = null;
        curtain.gameObject.SetActive(false);
        goldLine.gameObject.SetActive(false);
    }

    // dir : sens du balayage (0 = sans animation)
    void RefreshAlbum(int dir)
    {
        var cards = album == 0 ? CardDatabase.All : CardDatabase.InSet(CardDatabase.Sets[album - 1]);
        int owned = 0;
        foreach (var c in cards) if (Save.Owned(c.id) > 0) owned++;
        albumTitle.text = album == 0 ? Lang.T("Tous les albums") : CardDatabase.SetTitle(CardDatabase.Sets[album - 1]);
        albumCount.text = Lang.F(owned > 1 ? "{0} cartes sur {1}" : "{0} carte sur {1}", owned, cards.Count);

        bool isGlobe = Look(album).globe != null;
        globe.gameObject.SetActive(isGlobe);
        photo.gameObject.SetActive(!isGlobe);
        showcaseText.text = "";
        if (isGlobe) globe.texture = Look(album).globe;
        else ShowPhoto();
        foreach (int next in new[] { album + 1, album + AlbumCount - 1 })
        {
            var look = Look(next % AlbumCount);
            if (look.globe == null) Proc.Preload(CardDatabase.ByKey(look.photoKey));
        }
        if (dir == 0) { carousel.Show(album); return; }
        carousel.Slide(dir, album);
        // Le nouveau décor recule lentement, le titre apparaît après le passage du trait
        var g = isGlobe ? globe : photo;
        g.canvasRenderer.SetAlpha(1f);
        g.transform.localScale = Vector3.one * 1.12f;
        Tween.Scale(g.transform, 1f, 1.8f, Ease.OutCubic);
        foreach (var t in new[] { albumTitle, albumCount })
        {
            t.canvasRenderer.SetAlpha(0f);
            Tween.Run(t, Tween.ChOther, 0.5f, Ease.OutQuad, k => t.canvasRenderer.SetAlpha(k), null, wipeTime * 0.55f);
        }
    }

    // Photo de l'album ; dans « Tous les albums », les cartes de la vitrine passent l'une après l'autre
    void ShowPhoto()
    {
        nextShowcase = Time.time + showcaseTime;
        var list = Save.Data.showcase;
        var card = album == 0 && list.Count > 0 ? CardDatabase.ByKey(list[showcaseIndex % list.Count]) : null;
        if (card != null && !goal.activeSelf) showcaseText.text = Lang.F("Dans ta vitrine : {0}", card.name);
        var tex = Proc.Art(card ?? CardDatabase.ByKey(Look(album).photoKey));
        photo.texture = tex;
        photoFitter.aspectRatio = tex.width / (float)tex.height;
    }

    void UpdateShowcase()
    {
        if (album != 0 || Save.Data.showcase.Count < 2 || Time.time < nextShowcase) return;
        showcaseIndex++;
        ShowPhoto();
        photo.canvasRenderer.SetAlpha(0f);
        Tween.Run(photo, Tween.ChOther, 0.6f, Ease.OutQuad, k => photo.canvasRenderer.SetAlpha(k));
    }

    // Glisser le doigt pour changer d'album : les boosters suivent le doigt
    public void OnBeginDrag(PointerEventData e) => carousel.Finish();
    public void OnDrag(PointerEventData e) { if (!busy) carousel.Drag(DragX(e)); }
    public void OnEndDrag(PointerEventData e)
    {
        if (busy) return;
        float dx = DragX(e);
        if (Mathf.Abs(dx) > 120f) ChangeAlbum(dx < 0f ? 1 : -1);
        else carousel.Release();
    }

    static float DragX(PointerEventData e) => (e.position.x - e.pressPosition.x) / GameManager.I.canvas.scaleFactor;

    void Refresh()
    {
        var d = Save.Data;
        if (d.day != eventDay) RefreshEvent();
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
                ? Lang.T("Réserve de boosters pleine")
                : Lang.F("Prochain booster dans {0}", FormatTime(Save.TimeToNextPack));
        }
        if (d.dust != lastDust) { lastDust = d.dust; dustText.text = d.dust.ToString(); }
        if (d.specialPacks.Count != lastSpecial)
        {
            lastSpecial = d.specialPacks.Count;
            specialBtn.gameObject.SetActive(lastSpecial > 0);
            if (lastSpecial > 0) specialBtn.label.text = Lang.F("SPÉCIAL  x{0}", lastSpecial);
            var size = openBtn.RT.sizeDelta;   // OUVRIR laisse la place au bouton des boosters spéciaux
            openBtn.RT.sizeDelta = new Vector2(lastSpecial > 0 ? openWidthWithSpecial : openWidth, size.y);
            openBtn.RT.anchoredPosition = new Vector2(lastSpecial > 0 ? (openWidthWithSpecial - openWidth) / 2f : 0f, openBtn.RT.anchoredPosition.y);
        }
    }

    void RefreshEvent()
    {
        eventDay = Save.Data.day;
        skyEvent = SkyEvents.At(System.DateTime.Now);
        eventBtn.gameObject.SetActive(skyEvent != null);
        if (skyEvent == null) return;
        bool taken = SkyEvents.Taken(skyEvent);
        eventBtn.label.text = (taken ? skyEvent.Title : Lang.F("{0} : booster offert", skyEvent.Title)) + "\n<size=30>" + skyEvent.Text + "</size>";
        eventOpen.SetActive(!taken);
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
        carousel.Finish();
        if (Save.Data.packsOpened > 0) Save.Data.packs--;   // le tout premier est offert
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
        carousel.Finish();
        OpeningScreen.pendingSpecial = 0;
        Juice.Flash(new Color(1f, 0.85f, 0.4f, 0.6f), 0.4f);
        Juice.Burst(specialBtn.RT.position, Gui.Gold, 40, 1100f, 0.8f, 36f, -600f);
        Sfx.Whoosh(0.8f);
        Tween.Delay(this, 0.3f, () => GameManager.I.Show<OpeningScreen>());
    }

    // Booster offert de l'événement du ciel, ouvert tout de suite
    public void OpenEvent()
    {
        if (busy || skyEvent == null) return;
        if (SkyEvents.Take(skyEvent)) OpenSpecial();
        else ShowMessage(Lang.T("Booster de l'événement déjà ouvert"));
    }

    // Appelés par la barre de menu (NavBar)
    public void ToggleMissions() { if (missionsPanel.gameObject.activeSelf) missionsPanel.Close(); else missionsPanel.Open(); }
    public void CloseMissions() => missionsPanel.Close();
    public void ExplainCombatLock() => ShowMessage(Lang.F("Il faut {0} cartes différentes pour combattre (tu en as {1})", SkyMap.CardsToUnlock, Save.UniqueOwned));

    // Message à la place du minuteur, pendant 3 s
    void ShowMessage(string text)
    {
        timerText.text = text;
        messageUntil = Time.time + 3f;
        lastSeconds = int.MinValue;
        Tween.Punch(timerText.rectTransform, 0.2f, 0.4f);
    }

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
