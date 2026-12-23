using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Ouverture d'un booster :
// 1) on déchire le sachet en glissant le doigt
// 2) les cartes sortent, on les retourne une par une : révélation rapide (la carte sort de l'ombre, un reflet la dévoile)
//    ou, pour les plus rares, « Suspense » (EpicReveal : la couleur monte cran par cran)
// 3) récapitulatif
// Mise en page : objet Canvas/World/SafeArea/Screens/OpeningScreen de la scène.
// Le sachet et les cartes sont créés dans "Stage" à partir des prefabs Pack et Card.
public class OpeningScreen : GameScreen, IPointerClickHandler, IDragHandler, IBeginDragHandler
{
    public enum State { Busy, Tear, Reveal, Shown, Summary }

    static readonly Vector2 Center = new Vector2(0f, 150f);

    [Header("Révélation rapide (cartes peu rares)")]
    [SerializeField] float quickFlip = 0.34f, quickSweep = 0.3f;
    [SerializeField] float prismaticCharge = 0.6f;   // petite attente avant une prismatique

    [SerializeField] Image dim, rays;
    [SerializeField] Text hint, label, sublabel;
    [SerializeField] RectTransform stage;
    [SerializeField] JuicyButton continueBtn, againBtn;
    [SerializeField] PackView packPrefab;
    [SerializeField] CardView cardPrefab;
    [SerializeField] Card3DDisplay card3D;   // Supernova : la carte se retourne et s'affiche en vraie 3D
    [Tooltip("Révélation « Suspense » des cartes les plus rares (objet EpicFX de la scène)")]
    [SerializeField] EpicReveal epic;

    [Header("Compteur : où on en est dans le booster (objet Counter de la scène)")]
    [SerializeField] RectTransform counter;
    [SerializeField] Text counterText;            // « CARTE 2 / 5 », puis « DERNIÈRE CARTE ! »
    [SerializeField] Image[] counterDots;         // un point par carte : couleur de la rareté une fois retournée
    [SerializeField] Color dotWaiting = new Color(1f, 1f, 1f, 0.22f);
    [SerializeField] Color lastCardColor = new Color(1f, 0.85f, 0.35f);

    // Booster spécial à ouvrir (n° dans SaveData.specialPacks), réglé par l'accueil juste avant d'afficher l'écran ; -1 = booster normal
    public static int pendingSpecial = -1;

    State state = State.Busy;
    public State Phase => state;   // pour le tuto
    List<Pull> pulls;
    readonly List<CardView> cards = new List<CardView>();
    PackView pack;
    float tear, nextSpark, hintAlpha = 1f;
    int index;
    Vector2 labelPos, sublabelPos;
    float dimAlpha;
    bool layoutSaved;

    protected override void OnShow()
    {
        if (!layoutSaved)
        {
            var hc = hint.color; hc.a = 1f; hint.color = hc;   // la transparence qui pulse passe par le CanvasRenderer (Update)
            labelPos = label.rectTransform.anchoredPosition;
            sublabelPos = sublabel.rectTransform.anchoredPosition;
            dimAlpha = dim.color.a;
            layoutSaved = true;
        }

        // Remise à zéro (l'écran peut être rouvert avec "ENCORE !")
        state = State.Busy;
        StopAllCoroutines();   // révélation en cours
        if (card3D != null) card3D.Detach();   // avant de détruire les cartes (elle peut être accrochée à l'une d'elles)
        foreach (Transform child in stage) if (child != rays.transform) Destroy(child.gameObject);
        cards.Clear();
        index = 0;
        tear = 0f;
        rays.gameObject.SetActive(false);
        var dc = dim.color; dc.a = dimAlpha; dim.color = dc;
        Juice.SetVignette(0f);
        if (epic != null) epic.ResetAll();
        ResetText(label, labelPos);
        ResetText(sublabel, sublabelPos);
        continueBtn.gameObject.SetActive(false);
        againBtn.gameObject.SetActive(false);
        counter.gameObject.SetActive(false);

        pack = Instantiate(packPrefab, stage, false);
        pack.name = "Pack";
        pack.rt.anchoredPosition = new Vector2(0f, 120f);
        pack.rt.localScale = Vector3.one * 0.3f;
        Tween.Scale(pack.rt, 1.1f, 0.5f, Ease.OutBack);

        if (pendingSpecial >= 0 && pendingSpecial < Save.Data.specialPacks.Count)
        {
            Pack3DStudio.I.SetAlbum(Booster.SpecialSet(Save.Data.specialPacks[pendingSpecial]));
            SetHint(Booster.SpecialName(Save.Data.specialPacks[pendingSpecial]) + "\n" + Lang.T("Glisse ton doigt pour le déchirer"));
            pulls = Booster.OpenSpecial(pendingSpecial);
        }
        else
        {
            Pack3DStudio.I.SetAlbum(Save.Data.boosterSet);
            SetHint(Lang.T("Glisse ton doigt sur le booster\npour le déchirer"));
            pulls = Booster.Open(Save.Data.boosterSet, Save.Data.packsOpened == 0, Booster.FavoriteChance);   // le tout premier contient une carte rare
        }
        pendingSpecial = -1;
        state = State.Tear;
    }

    static void ResetText(Text t, Vector2 pos)
    {
        t.text = "";
        t.color = Color.white;
        t.rectTransform.anchoredPosition = pos;
        t.rectTransform.localScale = Vector3.one;
    }

    void Update()
    {
        // Alpha du CanvasRenderer : changer hint.color refaisait le texte à chaque image
        hint.canvasRenderer.SetAlpha(hintAlpha * (0.6f + 0.4f * Mathf.Sin(Time.time * 4f)));

        // Le point de la carte à retourner respire (localScale : pas de reconstruction de l'UI)
        if (counter.gameObject.activeSelf && index < counterDots.Length && state == State.Reveal && index < cards.Count)
            counterDots[index].rectTransform.localScale = Vector3.one * (1.25f + 0.2f * Mathf.Sin(Time.time * 6f));
    }

    // ---------- Compteur ----------

    void ShowCounter()
    {
        for (int i = 0; i < counterDots.Length; i++)
        {
            counterDots[i].gameObject.SetActive(i < cards.Count);
            counterDots[i].color = dotWaiting;
            counterDots[i].rectTransform.localScale = Vector3.one;
        }
        counter.gameObject.SetActive(true);
        PopIn(counter, 0f);
        UpdateCounter();
    }

    void UpdateCounter()
    {
        bool last = index == cards.Count - 1;
        counterText.text = last && cards.Count > 1 ? Lang.T("DERNIÈRE CARTE !") : Lang.F("CARTE {0} / {1}", index + 1, cards.Count);
        counterText.color = last && cards.Count > 1 ? lastCardColor : Color.white;
        if (index < counterDots.Length) counterDots[index].color = Color.white;
        Tween.Punch(counterText.rectTransform, last ? 0.25f : 0.12f, 0.35f);
    }

    // La carte n° i vient d'être retournée : son point prend la couleur de sa rareté
    void MarkDot(int i, Pull p)
    {
        if (i >= counterDots.Length) return;
        var dot = counterDots[i];
        dot.color = p.hyper ? RarityInfo.HyperColor : p.prismatic ? Color.HSVToRGB(Random.value, 0.4f, 1f) : RarityInfo.GetColor(p.card.rarity);
        dot.rectTransform.localScale = Vector3.one;
        Tween.Punch(dot.rectTransform, 0.6f, 0.4f);
    }

    void SetHint(string s) { hint.text = s; hintAlpha = string.IsNullOrEmpty(s) ? 0f : 1f; }

    // ---------- Entrées ----------

    public void OnBeginDrag(PointerEventData e) { }

    public void OnDrag(PointerEventData e)
    {
        if (state != State.Tear) return;
        float dx = e.delta.x / GameManager.I.canvas.scaleFactor;
        AddTear(Mathf.Abs(dx) / 700f);
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (e.dragging) return;
        switch (state)
        {
            case State.Tear: AddTear(0.34f); Tween.Punch(pack.rt, 0.06f, 0.3f, 1.1f); break;
            case State.Reveal: RevealCurrent(); break;
            case State.Shown: DismissCurrent(); break;
            case State.Busy: epic.Hurry(); break;   // pendant le suspense : on passe
        }
    }

    // ---------- 1) Déchirer ----------

    void AddTear(float amount)
    {
        if (amount <= 0f) return;
        tear = Mathf.Clamp01(tear + amount);
        pack.SetTear(tear);
        pack.rt.localEulerAngles = new Vector3(0f, 0f, Random.Range(-1f, 1f) * (1f + tear * 4f));
        Juice.Shake(amount * 0.5f);
        if (Time.unscaledTime >= nextSpark)
        {
            nextSpark = Time.unscaledTime + 0.05f;
            Sfx.TearGrain();
            Juice.Burst(pack.TearPoint, new Color(1f, 0.85f, 0.4f), 4, 500f, 0.45f, 24f, -900f);
        }
        if (tear >= 1f) TearOpen();
    }

    void TearOpen()
    {
        state = State.Busy;
        SetHint("");
        pack.rt.localEulerAngles = Vector3.zero;

        Sfx.TearBig();
        Juice.BloomPulse(2f);
        Juice.Vibrate();
        Juice.Flash(new Color(1f, 0.85f, 0.5f, 0.3f), 0.6f);
        Juice.Burst(pack.top.position, new Color(1f, 0.85f, 0.5f), 24, 500f, 1.1f, 30f, 60f);

        // Style « Cinéma » : le haut du sachet monte doucement et s'efface
        var top = pack.top;
        top.SetParent(stage, true);
        Tween.Move(top, top.anchoredPosition + new Vector2(0f, 200f), 0.8f, Ease.OutCubic);
        Tween.Fade(top.GetComponent<Graphic>(), 0f, 0.7f, Ease.InQuad);

        // Les cartes sont créées DERRIÈRE le sachet (face cachée), la carte 0 au-dessus de la pile
        for (int i = pulls.Count - 1; i >= 0; i--)
        {
            var cv = CardView.Spawn(cardPrefab, stage, pulls[i].card, pulls[i].prismatic, false);
            cv.rt.SetSiblingIndex(pack.rt.GetSiblingIndex());
            cv.rt.anchoredPosition = pack.rt.anchoredPosition + new Vector2(0f, -60f);
            cv.rt.localScale = Vector3.one * 0.85f;
            cv.SetBackTint(Color.black, 0.9f);   // les cartes sortent de l'ombre
            cards.Insert(0, cv);
        }

        // ... et montent sans bruit pour former une pile au centre
        for (int i = 0; i < cards.Count; i++)
        {
            var cv = cards[i];
            float delay = 0.25f + (cards.Count - 1 - i) * 0.05f;
            Tween.Move(cv.rt, Center + new Vector2(i * 8f, -i * 8f), 0.7f, Ease.OutCubic, delay);
            Tween.Scale(cv.rt, 1f, 0.7f, Ease.OutCubic, delay);
            Tween.Run(cv, Tween.ChOther, 0.6f, Ease.InOutQuad, k => cv.SetBackTint(Color.black, 0.9f * (1f - k)), null, delay + 0.1f);
        }

        Tween.Delay(this, 0.12f, () => Sfx.Whoosh(1.1f));

        // Le sachet vide descend et s'efface
        var gone = pack;
        Tween.Move(gone.rt, gone.rt.anchoredPosition + new Vector2(0f, -260f), 0.7f, Ease.InOutQuad, 0.1f);
        Tween.Fade(gone.gameObject.AddComponent<CanvasGroup>(), 0f, 0.6f, Ease.InOutQuad, 0.1f, () => Destroy(gone.gameObject));
        Tween.Delay(this, 1.1f, () => { state = State.Reveal; SetHint(Lang.T("Touche la carte pour la retourner")); ShowCounter(); });
    }

    // ---------- 2) Révéler ----------

    void RevealCurrent()
    {
        state = State.Busy;
        SetHint("");
        var cv = cards[index];
        var p = pulls[index];
        cv.rt.SetAsLastSibling();
        card3D.AttachTo(cv, false);        // toutes les cartes se retournent en vraie 3D ; ensuite on peut les tourner au doigt
        StartCoroutine(IsEpic(p) ? EpicRevealRoutine(cv, p) : QuickReveal(cv, p));
    }

    bool IsEpic(Pull p) => epic.Handles(p);

    // Cartes peu rares : la carte se retourne dans l'ombre, puis un trait de lumière la dévoile
    IEnumerator QuickReveal(CardView cv, Pull p)
    {
        if (p.prismatic)
        {
            Sfx.StartRiser(prismaticCharge, 0.6f);
            Juice.Implode(cv.rt.position, Color.white, 30, 650f, prismaticCharge);
            yield return new WaitForSeconds(prismaticCharge);
        }
        bool turned = false;
        card3D.Flip(quickFlip, () => card3D.SetShade(1f), () => turned = true);
        while (!turned) yield return null;

        Impact(cv, p);
        Tween.Run(card3D, Tween.ChOther, quickSweep, Ease.InOutQuad, k => card3D.SetShade(1f - k));
        Shown(cv, p);
    }

    // Cartes rares : « Suspense » (EpicReveal), puis retournement et explosion
    IEnumerator EpicRevealRoutine(CardView cv, Pull p)
    {
        var studio = card3D.Studio;
        studio.SetFxEnabled(false);        // la couronne ne s'allume qu'à l'impact
        card3D.onTap = epic.Hurry;         // toucher la carte : on passe le suspense
        yield return epic.Suspense(cv, studio, p);
        card3D.onTap = () => { };
        card3D.Flip(0.6f, () =>
        {
            studio.SetFxEnabled(true);
            if (p.hyper)
            {
                studio.BecomeHyper();
                cv.SetHyper(true);         // la petite carte 2D (rangée ensuite en bas) devient Hyper elle aussi
                Tween.Run(studio, Tween.ChOther, 0.8f, Ease.OutBack, k => studio.SetRingGrow(k), null, 0.15f);
                Sfx.Hyper();
            }
            else studio.Burst();
            Impact(cv, p);
        }, () => Shown(cv, p));
    }

    // La carte est retournée : son nom de rareté, et on peut passer à la suivante
    void Shown(CardView cv, Pull p)
    {
        state = State.Shown;
        ShowLabel(p, cv);
        card3D.onTap = () => { if (state == State.Shown) DismissCurrent(); };
    }

    void Impact(CardView cv, Pull p)
    {
        MarkDot(index, p);
        if (IsEpic(p)) { epic.Impact(cv, p); return; }
        Sfx.StopRiser();
        Juice.RevealFX(cv.rt, p.card.rarity, p.prismatic);
        if (!p.prismatic) return;
        rays.gameObject.SetActive(true);
        rays.color = new Color(1f, 1f, 1f, 0f);
        rays.rectTransform.anchoredPosition = Center;
        rays.rectTransform.SetSiblingIndex(0);
        rays.rectTransform.localScale = Vector3.one * 0.3f;
        Tween.Scale(rays.rectTransform, 1f, 0.6f, Ease.OutBack);
        Tween.Fade(rays, 0.55f, 0.3f);
    }

    void ShowLabel(Pull p, CardView cv)
    {
        Color rc = p.hyper ? RarityInfo.HyperColor : RarityInfo.GetColor(p.card.rarity);
        label.text = p.hyper ? "HYPER SUPERNOVA !" : (p.prismatic ? Lang.T("PRISMATIQUE") + " · " : "") + RarityInfo.Name(p.card.rarity).ToUpper();
        label.color = p.prismatic ? Color.HSVToRGB(Random.value, 0.35f, 1f) : rc;
        label.rectTransform.localScale = Vector3.zero;
        Tween.Scale(label.rectTransform, IsEpic(p) ? 1.15f : 1f, 0.45f, Ease.OutBack);

        // 1re Hyper de la partie : le bouton HYPER apparaît dans les filtres de la collection
        bool newAlbum = p.hyper && p.dust == 0 && Save.UniqueHyper == 1;
        sublabel.text = newAlbum ? Lang.T("COLLECTION HYPER DÉBLOQUÉE !")
            : p.isNew ? Lang.T("NOUVELLE CARTE !")
            : p.dust > 0 ? Lang.F("Doublon  ·  +{0} poussière d'étoile", p.dust)
            : Lang.T("Nouvelle version !");
        sublabel.color = newAlbum ? RarityInfo.HyperColor : p.isNew ? new Color(1f, 0.9f, 0.3f) : new Color(0.8f, 0.8f, 1f);
        sublabel.rectTransform.localScale = Vector3.zero;
        Tween.Scale(sublabel.rectTransform, 1f, 0.45f, Ease.OutBack, 0.1f);

        if (p.isNew) Tween.Delay(this, 0.15f, Sfx.Ding);
        else if (p.dust > 0) Tween.Delay(this, 0.15f, Sfx.Dust);

        if (p.isNew)
        {
            cv.newBadge.SetActive(true);
            cv.newBadge.transform.localScale = Vector3.zero;
            Tween.Scale(cv.newBadge.transform, 1f, 0.6f, Ease.OutElastic, 0.15f);
        }
        SetHint(Lang.T("Touche pour continuer"));
    }

    void DismissCurrent()
    {
        state = State.Busy;
        SetHint("");
        var cv = cards[index];
        if (card3D.transform.parent == cv.transform) card3D.Detach(); // la petite carte rangée redevient 2D
        Sfx.Whoosh(1.6f);

        // La carte révélée va se ranger en bas de l'écran
        Vector2 slot = new Vector2((index - 2) * 205f, -650f);
        Tween.Move(cv.rt, slot, 0.4f, Ease.OutCubic);
        Tween.Scale(cv.rt, 0.36f, 0.4f, Ease.OutCubic);
        Tween.Rotate(cv.rt, 0f, 0.3f);
        Tween.Scale(label.rectTransform, 0f, 0.15f, Ease.InQuad);
        Tween.Scale(sublabel.rectTransform, 0f, 0.15f, Ease.InQuad);
        Tween.Fade(dim, 0.35f, 0.3f);
        if (epic != null) epic.Release();
        if (rays.gameObject.activeSelf)
            Tween.Fade(rays, 0f, 0.3f, null, 0f, () => rays.gameObject.SetActive(false));

        index++;
        if (index < cards.Count)
        {
            var next = cards[index];
            Tween.Move(next.rt, Center, 0.3f, Ease.OutBack);
            Tween.Rotate(next.rt, 0f, 0.3f);
            Tween.Delay(this, 0.3f, () => { state = State.Reveal; SetHint(Lang.T("Touche la carte pour la retourner")); });
            UpdateCounter();
        }
        else
        {
            Tween.Scale(counter, 0f, 0.25f, Ease.InBack, 0f, () => counter.gameObject.SetActive(false));
            Tween.Delay(this, 0.45f, ShowSummary);
        }
    }

    // ---------- 3) Récapitulatif ----------

    void ShowSummary()
    {
        state = State.Summary;
        int news = 0, dust = 0;
        foreach (var p in pulls) { if (p.isNew) news++; dust += p.dust; }

        Vector2[] pos = { new Vector2(-330f, 380f), new Vector2(0f, 380f), new Vector2(330f, 380f), new Vector2(-170f, -90f), new Vector2(170f, -90f) };
        for (int i = 0; i < cards.Count; i++)
        {
            Tween.Move(cards[i].rt, pos[i], 0.5f, Ease.OutBack, i * 0.06f);
            Tween.Scale(cards[i].rt, 0.6f, 0.5f, Ease.OutBack, i * 0.06f);
        }

        label.rectTransform.anchoredPosition = new Vector2(0f, 760f);
        label.text = Lang.T("BOOSTER OUVERT !");
        label.color = Color.white;
        label.rectTransform.localScale = Vector3.zero;
        Tween.Scale(label.rectTransform, 1f, 0.5f, Ease.OutBack, 0.2f);

        sublabel.rectTransform.anchoredPosition = new Vector2(0f, -400f);
        sublabel.text = Lang.F(news > 1 ? "{0} nouvelles cartes" : "{0} nouvelle carte", news) + (dust > 0 ? "   ·   +" + Lang.F("{0} poussière", dust) : "");
        sublabel.color = new Color(1f, 0.9f, 0.4f);
        sublabel.rectTransform.localScale = Vector3.zero;
        Tween.Scale(sublabel.rectTransform, 1f, 0.5f, Ease.OutBack, 0.3f);

        Juice.Burst(label.rectTransform.position, Color.white, 40, 1100f, 1.2f, 34f, -1200f, true);
        Sfx.Reveal(Rarity.Lunaire, false);
        if (dust > 0) Tween.Delay(this, 0.3f, Sfx.Dust);

        continueBtn.gameObject.SetActive(true);
        PopIn(continueBtn.RT, 0.4f);

        if (Save.Data.packs > 0)
        {
            againBtn.gameObject.SetActive(true);
            againBtn.label.text = Lang.F("ENCORE !  (x{0})", Save.Data.packs);
            PopIn(againBtn.RT, 0.5f);
        }
    }

    // ---------- Actions des boutons (réglées dans l'Inspector) ----------

    public void Continue() => GameManager.I.Show<HomeScreen>();

    public void OpenAnother()
    {
        if (Save.Data.packs <= 0) return;
        Save.Data.packs--;
        Save.UpdatePackTimer();
        Save.Write();
        Juice.Flash(new Color(1f, 1f, 1f, 0.5f), 0.3f);
        GameManager.I.Show<OpeningScreen>();
    }

    static void PopIn(RectTransform t, float delay)
    {
        t.localScale = Vector3.zero;
        Tween.Scale(t, 1f, 0.5f, Ease.OutBack, delay);
    }
}
