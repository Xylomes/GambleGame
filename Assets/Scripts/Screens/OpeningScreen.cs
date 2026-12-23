using System.Collections;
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

    [Header("Hyper Supernova : elle sort comme une Supernova normale puis se transforme")]
    [SerializeField] float hyperCalm = 2f;        // on croit avoir une Supernova normale
    [SerializeField] float hyperAnomaly = 2.4f;   // le bleu gagne, éclairs, tremblement, clignotement
    [SerializeField] float hyperAnomalyBlend = 0.55f;
    [SerializeField] float hyperGlitch = 0.18f;   // chance par image de clignoter en bleu (fin de l'anomalie)

    [SerializeField] Image dim, rays;
    [SerializeField] Text hint, label, sublabel;
    [SerializeField] RectTransform stage;
    [SerializeField] JuicyButton continueBtn, againBtn;
    [SerializeField] PackView packPrefab;
    [SerializeField] CardView cardPrefab;
    [SerializeField] Card3DDisplay card3D;   // Supernova : la carte se retourne et s'affiche en vraie 3D
    [Tooltip("Révélation épique des Nébuleuse et Supernova (objet EpicFX de la scène)")]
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
        StopAllCoroutines();   // transformation Hyper en cours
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
            SetHint(Booster.SpecialName(Save.Data.specialPacks[pendingSpecial]) + "\nGlisse ton doigt pour le déchirer");
            pulls = Booster.OpenSpecial(pendingSpecial);
        }
        else
        {
            SetHint("Glisse ton doigt sur le booster\npour le déchirer");
            pulls = Booster.Open(Save.Data.boosterSet, false, Booster.FavoriteChance);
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
        counterText.text = last && cards.Count > 1 ? "DERNIÈRE CARTE !" : "CARTE " + (index + 1) + " / " + cards.Count;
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
        Tween.Delay(this, 1.25f, () => { state = State.Reveal; SetHint("Touche la carte pour la retourner"); ShowCounter(); });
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
        if (IsEpic(p)) { StartCoroutine(EpicRevealRoutine(cv, p)); return; }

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
                    if (p.hyper) { StartCoroutine(HyperTransformation(cv, p)); return; }
                    state = State.Shown;
                    ShowLabel(p, cv);
                    card3D.onTap = () => { if (state == State.Shown) DismissCurrent(); };
                });
            }
            else
            {
                if (p.hyper) cv.SetHyper(true);   // sans carte 3D : pas de transformation
                cv.Flip(0.34f, () => Impact(cv, p), () => { state = State.Shown; ShowLabel(p, cv); });
            }
        });
    }

    // Nébuleuse et Supernova : révélation épique (EpicReveal), la carte est en 3D dès l'anticipation
    bool IsEpic(Pull p) => epic != null && card3D != null && p.card.Is3D && epic.Handles(p);

    IEnumerator EpicRevealRoutine(CardView cv, Pull p)
    {
        var studio = card3D.Studio;
        card3D.AttachTo(cv, false);        // de dos : les fissures (Supernova) poussent sur le vrai dos 3D
        studio.SetFxEnabled(false);        // la couronne ne s'allume qu'à l'impact
        yield return epic.Anticipate(cv, studio, p);
        card3D.Flip(0.6f, () =>
        {
            studio.SetFxEnabled(true);
            studio.Burst();
            Impact(cv, p);
        }, () =>
        {
            if (p.hyper) { StartCoroutine(HyperTransformation(cv, p)); return; }
            state = State.Shown;
            ShowLabel(p, cv);
            card3D.onTap = () => { if (state == State.Shown) DismissCurrent(); };
        });
    }

    void Impact(CardView cv, Pull p)
    {
        if (!p.hyper) MarkDot(index, p);   // Hyper : le point passe en bleu après la transformation (sinon ça la gâcherait)
        cv.SetBackTint(Color.white, 0f);
        if (IsEpic(p)) { epic.Impact(cv, p, card3D.Studio); return; }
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

    // ---------- Hyper Supernova : transformation ----------
    // 1) calme : la carte vient de sortir, c'est « juste » une Supernova (orange) ;
    // 2) anomalie : le bleu gagne la couronne, la tranche et la bordure, des éclairs apparaissent,
    //    ça tremble de plus en plus et la carte clignote entre orange et bleu ;
    // 3) explosion : flash, la carte fait un tour sur elle-même, tout passe en Hyper, l'anneau apparaît.
    IEnumerator HyperTransformation(CardView cv, Pull p)
    {
        state = State.Busy;
        var studio = card3D.Studio;
        card3D.onTap = () => { };   // pas de retournement pendant la transformation

        // 1) Calme
        Color rc = RarityInfo.GetColor(p.card.rarity);
        label.text = RarityInfo.Name(p.card.rarity).ToUpper();
        label.color = rc;
        label.rectTransform.localScale = Vector3.zero;
        Tween.Scale(label.rectTransform, 1f, 0.45f, Ease.OutBack);
        yield return new WaitForSeconds(hyperCalm);

        // 2) Anomalie
        Sfx.StartRiser(hyperAnomaly, 1f);
        Color hc = RarityInfo.HyperColor;
        float t = 0f;
        while (t < hyperAnomaly)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / hyperAnomaly), k2 = k * k;
            float blend = k2 * hyperAnomalyBlend;
            if (k > 0.45f && Random.value < hyperGlitch * k) blend = 1f;   // la carte « clignote » en bleu
            studio.SetHyperBlend(blend, k2);
            Juice.Shake(Time.deltaTime * (0.4f + k2 * 3.5f));
            if (Random.value < k2 * 0.06f) { Juice.Flash(new Color(0.8f, 0.93f, 1f, 0.15f + 0.25f * k), 0.15f); Sfx.Zap(); }
            else if (Random.value < 0.015f + k2 * 0.05f) Sfx.Zap();   // la carte grésille
            label.color = Color.Lerp(rc, hc, blend);
            label.rectTransform.anchoredPosition = labelPos + Random.insideUnitCircle * (k2 * 14f);
            if (rays.gameObject.activeSelf) { var c = Color.Lerp(rc, hc, k); c.a = rays.color.a; rays.color = c; }
            if (epic != null) epic.SetTint(Color.Lerp(rc, hc, k));
            yield return null;
        }

        // 3) Explosion
        Sfx.StopRiser();
        Sfx.Hyper();
        label.rectTransform.anchoredPosition = labelPos;
        studio.BecomeHyper();
        cv.SetHyper(true);   // la petite carte 2D (rangée ensuite en bas) devient Hyper elle aussi
        Juice.Flash(new Color(0.8f, 0.93f, 1f, 1f), 0.9f);
        Juice.Shake(1f);
        Juice.BloomPulse(6f);
        Juice.HitStop(0.1f);
        Juice.Vibrate();
        Juice.Burst(card3D.rt.position, hc, 60, 1500f, 1.1f, 40f, 0f);
        card3D.Spin(0.9f);
        Tween.Run(studio, Tween.ChOther, 0.8f, Ease.OutBack, k => studio.SetRingGrow(k), null, 0.15f);
        if (rays.gameObject.activeSelf)
        {
            rays.color = new Color(hc.r, hc.g, hc.b, 0.7f);
            rays.rectTransform.localScale = Vector3.one * 0.5f;
            Tween.Scale(rays.rectTransform, 1.3f, 0.6f, Ease.OutBack);
        }
        yield return new WaitForSeconds(0.35f);

        state = State.Shown;
        MarkDot(index, p);
        ShowLabel(p, cv);
        card3D.onTap = () => { if (state == State.Shown) DismissCurrent(); };
    }

    void ShowLabel(Pull p, CardView cv)
    {
        Color rc = p.hyper ? RarityInfo.HyperColor : RarityInfo.GetColor(p.card.rarity);
        label.text = p.hyper ? "HYPER SUPERNOVA !" : (p.prismatic ? "PRISMATIQUE · " : "") + RarityInfo.Name(p.card.rarity).ToUpper();
        label.color = p.prismatic ? Color.HSVToRGB(Random.value, 0.35f, 1f) : rc;
        label.rectTransform.localScale = Vector3.zero;
        Tween.Scale(label.rectTransform, p.hyper || IsEpic(p) ? 1.15f : 1f, 0.45f, Ease.OutBack);

        // 1re Hyper de la partie : le bouton HYPER apparaît dans les filtres de la collection
        bool newAlbum = p.hyper && p.dust == 0 && Save.UniqueHyper == 1;
        sublabel.text = newAlbum ? "COLLECTION HYPER DÉBLOQUÉE !"
            : p.isNew ? "NOUVELLE CARTE !"
            : p.dust > 0 ? "Doublon  ·  +" + p.dust + " poussière d'étoile"
            : "Nouvelle version !";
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
        if (epic != null) epic.Release();
        if (rays.gameObject.activeSelf)
            Tween.Fade(rays, 0f, 0.3f, null, 0f, () => rays.gameObject.SetActive(false));

        index++;
        if (index < cards.Count)
        {
            var next = cards[index];
            Tween.Move(next.rt, Center, 0.3f, Ease.OutBack);
            Tween.Rotate(next.rt, 0f, 0.3f);
            Tween.Delay(this, 0.3f, () => { state = State.Reveal; SetHint("Touche la carte pour la retourner"); });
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
