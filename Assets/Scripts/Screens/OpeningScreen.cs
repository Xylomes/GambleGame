using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Ouverture d'un booster :
// 1) on déchire le sachet en glissant le doigt
// 2) les cartes sortent, on les retourne une par une (anticipation selon la rareté)
// 3) récapitulatif
// Mise en page : objet Canvas/World/SafeArea/Screens/OpeningScreen de la scène.
// Le sachet et les cartes sont créés dans "Stage" à partir des prefabs Pack et Card.
public class OpeningScreen : GameScreen, IPointerClickHandler, IDragHandler, IBeginDragHandler
{
    enum State { Busy, Tear, Reveal, Shown, Summary }

    static readonly Vector2 Center = new Vector2(0f, 150f);
    // Durée d'anticipation avant le retournement, par rareté
    static readonly float[] Anticipation = { 0.12f, 0.45f, 0.75f, 1.1f, 1.8f };

    [SerializeField] Image dim, rays;
    [SerializeField] Text hint, label, sublabel;
    [SerializeField] RectTransform stage;
    [SerializeField] JuicyButton continueBtn, againBtn;
    [SerializeField] PackView packPrefab;
    [SerializeField] CardView cardPrefab;
    [SerializeField] Card3DDisplay card3D;   // Supernova : la carte se retourne et s'affiche en vraie 3D

    State state = State.Busy;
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
            labelPos = label.rectTransform.anchoredPosition;
            sublabelPos = sublabel.rectTransform.anchoredPosition;
            dimAlpha = dim.color.a;
            layoutSaved = true;
        }

        // Remise à zéro (l'écran peut être rouvert avec "ENCORE !")
        state = State.Busy;
        if (card3D != null) card3D.Detach();   // avant de détruire les cartes (elle peut être accrochée à l'une d'elles)
        foreach (Transform child in stage) if (child != rays.transform) Destroy(child.gameObject);
        cards.Clear();
        index = 0;
        tear = 0f;
        rays.gameObject.SetActive(false);
        var dc = dim.color; dc.a = dimAlpha; dim.color = dc;
        Juice.SetVignette(0f);
        ResetText(label, labelPos);
        ResetText(sublabel, sublabelPos);
        continueBtn.gameObject.SetActive(false);
        againBtn.gameObject.SetActive(false);

        pack = Instantiate(packPrefab, stage, false);
        pack.name = "Pack";
        pack.rt.anchoredPosition = new Vector2(0f, 120f);
        pack.rt.localScale = Vector3.one * 0.3f;
        Tween.Scale(pack.rt, 1.1f, 0.5f, Ease.OutBack);

        SetHint("Glisse ton doigt sur le booster\npour le déchirer");

        pulls = Booster.Open();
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
        var c = hint.color;
        c.a = hintAlpha * (0.6f + 0.4f * Mathf.Sin(Time.time * 4f));
        hint.color = c;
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
        Juice.BloomPulse(2.5f);
        Juice.HitStop(0.08f);
        Juice.Shake(0.6f);
        Juice.Vibrate();
        Juice.Flash(new Color(1f, 1f, 1f, 0.75f), 0.45f);
        Juice.Burst(pack.top.position, new Color(1f, 0.85f, 0.5f), 50, 1400f, 0.9f, 42f, -1500f);
        Juice.Ring(pack.top.position, Color.white, 1000f, 0.5f);

        // Le haut du sachet s'envole
        var top = pack.top;
        top.SetParent(stage, true);
        Tween.Move(top, top.anchoredPosition + new Vector2(650f, 1100f), 0.8f, Ease.OutQuad);
        Tween.Rotate(top, 200f, 0.8f, Ease.OutQuad);
        Tween.Fade(top.GetComponent<Graphic>(), 0f, 0.8f, Ease.InQuad);

        // Les cartes sont créées DERRIÈRE le sachet (face cachée), la carte 0 au-dessus de la pile
        for (int i = pulls.Count - 1; i >= 0; i--)
        {
            var cv = CardView.Spawn(cardPrefab, stage, pulls[i].card, pulls[i].prismatic, false);
            cv.rt.SetSiblingIndex(pack.rt.GetSiblingIndex());
            cv.rt.anchoredPosition = pack.rt.anchoredPosition + new Vector2(0f, -60f);
            cv.rt.localScale = Vector3.one * 0.85f;
            cards.Insert(0, cv);
        }

        // ... et jaillissent en arc pour former une pile au centre
        for (int i = 0; i < cards.Count; i++)
        {
            var cv = cards[i];
            float delay = 0.15f + (cards.Count - 1 - i) * 0.07f;
            Vector2 start = cv.rt.anchoredPosition, end = Center + new Vector2(i * 8f, -i * 8f);
            Tween.Run(cv.rt, Tween.ChMove, 0.75f, Ease.OutQuad,
                k => cv.rt.anchoredPosition = Vector2.LerpUnclamped(start, end, k) + new Vector2(0f, Mathf.Sin(k * Mathf.PI) * 650f),
                () => { Sfx.Thud(); Juice.Burst(cv.rt.position, new Color(0.7f, 0.6f, 1f), 5, 350f, 0.35f, 22f, 0f); }, delay);
            Tween.Scale(cv.rt, 1f, 0.75f, Ease.OutBack, delay);
            Tween.Rotate(cv.rt, i == 0 ? 0f : Random.Range(-6f, 6f), 0.75f, Ease.OutQuad, delay);
        }

        Tween.Delay(this, 0.12f, () => Sfx.Whoosh(1.1f));

        // Le sachet vide tombe hors de l'écran
        Tween.Move(pack.rt, pack.rt.anchoredPosition + new Vector2(0f, -1600f), 0.6f, Ease.InBack, 0.45f, () => Destroy(pack.gameObject));
        Tween.Delay(this, 1.25f, () => { state = State.Reveal; SetHint("Touche la carte pour la retourner"); });
    }

    // ---------- 2) Révéler ----------

    void RevealCurrent()
    {
        state = State.Busy;
        SetHint("");
        var cv = cards[index];
        var p = pulls[index];
        int r = (int)p.card.rarity;
        Color rc = p.prismatic ? Color.white : RarityInfo.GetColor(p.card.rarity);
        cv.rt.SetAsLastSibling();

        float antic = Anticipation[r];
        if (p.prismatic) antic = Mathf.Max(antic, 0.9f);
        int intensity = p.prismatic ? Mathf.Max(r, 3) : r;
        Vector2 basePos = cv.rt.anchoredPosition;

        if (intensity >= 1) Sfx.StartRiser(antic, 0.25f + 0.15f * intensity);
        if (intensity >= 3) { Tween.Fade(dim, 0.85f, antic * 0.8f); Juice.SetVignette(1f); }
        if (intensity >= 2) Juice.Implode(cv.rt.position, rc, 8 + intensity * 10, 650f, antic);

        // Anticipation : la carte tremble de plus en plus et brille de la couleur de sa rareté
        Tween.Run(cv, Tween.ChOther, antic, Ease.Linear, k =>
        {
            float shake = k * k * intensity;
            cv.rt.anchoredPosition = basePos + Random.insideUnitCircle * (shake * 5f);
            cv.rt.localEulerAngles = new Vector3(0f, 0f, Random.Range(-1f, 1f) * shake * 1.2f);
            cv.rt.localScale = Vector3.one * (1f + 0.1f * k * Mathf.Min(intensity, 1));
            if (intensity >= 1) { cv.SetGlow(k * (0.25f + 0.15f * intensity)); cv.SetBackTint(rc, k * 0.5f); }
            if (intensity >= 3) Juice.Shake(Time.deltaTime * k * 1.4f);
        }, () =>
        {
            cv.rt.anchoredPosition = basePos;
            cv.rt.localEulerAngles = Vector3.zero;
            if (p.card.Is3D && card3D != null)
            {
                // Supernova : la carte passe en 3D et se retourne pour de vrai ; ensuite on peut la tourner au doigt
                card3D.AttachTo(cv, false);
                card3D.Flip(0.6f, () => Impact(cv, p), () =>
                {
                    state = State.Shown;
                    ShowLabel(p, cv);
                    card3D.onTap = () => { if (state == State.Shown) DismissCurrent(); };
                });
            }
            else cv.Flip(0.34f, () => Impact(cv, p), () => { state = State.Shown; ShowLabel(p, cv); });
        });
    }

    void Impact(CardView cv, Pull p)
    {
        cv.SetBackTint(Color.white, 0f);
        Sfx.StopRiser();
        Juice.RevealFX(cv.rt, p.card.rarity, p.prismatic);

        if ((int)p.card.rarity >= 3 || p.prismatic)
        {
            Color rc = p.prismatic ? Color.white : RarityInfo.GetColor(p.card.rarity);
            rays.gameObject.SetActive(true);
            rays.color = new Color(rc.r, rc.g, rc.b, 0f);
            rays.rectTransform.anchoredPosition = Center;
            rays.rectTransform.SetSiblingIndex(0);
            rays.rectTransform.localScale = Vector3.one * 0.3f;
            Tween.Scale(rays.rectTransform, 1f, 0.6f, Ease.OutBack);
            Tween.Fade(rays, 0.55f, 0.3f);
        }
    }

    void ShowLabel(Pull p, CardView cv)
    {
        Color rc = RarityInfo.GetColor(p.card.rarity);
        label.text = (p.prismatic ? "PRISMATIQUE · " : "") + RarityInfo.Name(p.card.rarity).ToUpper();
        label.color = p.prismatic ? Color.HSVToRGB(Random.value, 0.35f, 1f) : rc;
        label.rectTransform.localScale = Vector3.zero;
        Tween.Scale(label.rectTransform, 1f, 0.45f, Ease.OutBack);

        sublabel.text = p.isNew ? "NOUVELLE CARTE !"
            : p.dust > 0 ? "Doublon  ·  +" + p.dust + " poussière d'étoile"
            : "Nouvelle version !";
        sublabel.color = p.isNew ? new Color(1f, 0.9f, 0.3f) : new Color(0.8f, 0.8f, 1f);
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
        SetHint("Touche pour continuer");
    }

    void DismissCurrent()
    {
        state = State.Busy;
        SetHint("");
        var cv = cards[index];
        if (card3D != null && card3D.transform.parent == cv.transform) card3D.Detach(); // la petite carte rangée redevient 2D
        Sfx.Whoosh(1.6f);

        // La carte révélée va se ranger en bas de l'écran
        Vector2 slot = new Vector2((index - 2) * 205f, -650f);
        Tween.Move(cv.rt, slot, 0.4f, Ease.OutCubic);
        Tween.Scale(cv.rt, 0.36f, 0.4f, Ease.OutCubic);
        Tween.Rotate(cv.rt, 0f, 0.3f);
        Tween.Scale(label.rectTransform, 0f, 0.15f, Ease.InQuad);
        Tween.Scale(sublabel.rectTransform, 0f, 0.15f, Ease.InQuad);
        Tween.Fade(dim, 0.35f, 0.3f);
        if (rays.gameObject.activeSelf)
            Tween.Fade(rays, 0f, 0.3f, null, 0f, () => rays.gameObject.SetActive(false));

        index++;
        if (index < cards.Count)
        {
            var next = cards[index];
            Tween.Move(next.rt, Center, 0.3f, Ease.OutBack);
            Tween.Rotate(next.rt, 0f, 0.3f);
            Tween.Delay(this, 0.3f, () => { state = State.Reveal; SetHint("Touche la carte pour la retourner"); });
        }
        else Tween.Delay(this, 0.45f, ShowSummary);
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
        label.text = "BOOSTER OUVERT !";
        label.color = Color.white;
        label.rectTransform.localScale = Vector3.zero;
        Tween.Scale(label.rectTransform, 1f, 0.5f, Ease.OutBack, 0.2f);

        sublabel.rectTransform.anchoredPosition = new Vector2(0f, -400f);
        sublabel.text = news + (news > 1 ? " nouvelles cartes" : " nouvelle carte") + (dust > 0 ? "   ·   +" + dust + " poussière" : "");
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
            againBtn.label.text = "ENCORE !  (x" + Save.Data.packs + ")";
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
