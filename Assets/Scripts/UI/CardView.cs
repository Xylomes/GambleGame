using UnityEngine;
using UnityEngine.UI;

// Affichage d'une carte (recto + verso), avec retournement, holo et reflet qui suivent l'inclinaison.
// La mise en page est dans le prefab Assets/Prefabs/Card.prefab ; Setup() y met les infos de la carte.
public class CardView : MonoBehaviour
{
    public const float W = 500f, H = 700f;

    [System.NonSerialized] public CardDef card;
    [HideInInspector] public bool prismatic, faceUp;
    [System.NonSerialized] public bool hyper;          // Hyper Supernova (bleu-blanc)
    [System.NonSerialized] public float hyperBlend;    // 0 = Supernova normale, 1 = Hyper : plasma bleu et filets (transformation dans le booster)
    [HideInInspector] public Vector2 extraTilt;  // inclinaison ajoutée à la main (drag dans la vue détail)
    public bool useInputTilt = true;             // suit l'inclinaison du téléphone

    [Header("Structure")]
    public RectTransform flipper;
    public RectTransform front, back;
    public GameObject newBadge;

    [Header("Recto")]
    [SerializeField] Image glow;
    [SerializeField] Image frame, inner, artBorder;
    [SerializeField] RawImage art;
    [SerializeField] Text nameText, rarityText, flavorText, setText, numberText;
    [SerializeField] Image[] stars = new Image[5];   // une étoile par niveau de rareté
    [SerializeField] RawImage holo;
    [SerializeField] Image shine;                // reflet fin qui traverse la carte de temps en temps (pas lié à l'inclinaison)
    [SerializeField] float shinePeriod = 4f;     // secondes entre deux passages

    [Header("Photo")]
    [SerializeField] AspectRatioFitter artFitter;      // la photo remplit le cadre (bords coupés), sauf si elle est très large
    [SerializeField] GameObject fullArtGroup;          // pleine carte (Nébuleuse, Supernova) : photo + ombre en bas
    [SerializeField] RawImage fullArt;
    [SerializeField] AspectRatioFitter fullArtFitter;

    [Header("Cartes rares")]
    [SerializeField] RawImage goldFoil;                // bord métallique (Nébuleuse, Supernova), teinté couleur de la rareté
    [Range(0f, 1f)]
    [SerializeField] float foilWhiten = 0.15f;         // 0 = couleur de la rareté pure, 1 = argent (texture MetalFoil, grise)
    [SerializeField] Texture metalFoil;                // texture du bord des cartes rares (MetalFoil)
    [SerializeField] Texture prismFoil;                // bord arc-en-ciel des cartes prismatiques (PrismFoil)
    [SerializeField] Image rarityBadge;                // étiquette sombre derrière « FAMILLE · RARETÉ »
    [SerializeField] Outline rarityBadgeOutline;       // contour de l'étiquette, couleur de la rareté
    [SerializeField] float rarityMaxWidth = 430f;      // le texte rétrécit s'il est plus large
    [SerializeField] float normalBorder = 14f;         // épaisseur du bord (cartes normales)
    [SerializeField] float rareBorder = 22f;           // épaisseur du bord doré (Nébuleuse, Supernova)
    [SerializeField] RectTransform innerRect;          // fond de la carte (Front/Inner), réduit pour épaissir le bord

    [Header("Bordure solaire (Supernova, non prismatique)")]
    [SerializeField] RawImage solarPlasma;             // feu qui coule dans le bord (par-dessus le métal)
    [SerializeField] Image outerLine, innerLine;       // filets dorés qui respirent
    [SerializeField] RectTransform[] cornerStars;      // étoiles qui scintillent aux 4 coins
    [SerializeField] Vector2 plasmaFlow = new Vector2(0.035f, 0.022f);
    [SerializeField] float plasmaScale = 0.55f;        // plus petit = volutes plus grandes
    [SerializeField] Color lineColor = new Color(1f, 0.85f, 0.45f);

    [Header("Hyper Supernova (bleu-blanc)")]
    [SerializeField] RawImage hyperPlasma;             // plasma bleu posé sur le plasma orange (sa transparence = hyperBlend)
    [SerializeField] Material heatMaterial;            // photo qui ondule (shader CielProfond/UI Hyper Heat)
    [SerializeField] Color hyperLineColor = new Color(0.75f, 0.92f, 1.3f);
    [SerializeField] Color hyperStarColor = new Color(0.85f, 0.95f, 1f);
    [SerializeField] RawImage backPlasma;              // dos : bord de plasma bleu
    [SerializeField] RawImage backCracks;              // dos : fissures de lumière (shader CielProfond/UI Hyper Cracks)
    [Tooltip("Dos d'une Supernova dans la vue détaillée : éclairs orange (même shader, autre couleur)")]
    [SerializeField] Material supernovaCracksMaterial;
    [SerializeField] RectTransform backPattern;        // dos : motif, réduit pour épaissir le bord
    [SerializeField] Image emblemGlow;
    [SerializeField] float normalBackInset = 12f, hyperBackInset = 22f;

    [Header("Infos réelles")]
    [SerializeField] Text[] statLabels = new Text[3];  // ex. "Diamètre"
    [SerializeField] Text[] statValues = new Text[3];  // ex. "6 779 km"

    [Header("Verso")]
    [SerializeField] Text logoText;
    [SerializeField] Image emblem, backTint;

    float ambientGlow, seed;
    bool defaultsSaved;
    Color[] cornerStarDefault;
    Color emblemDefault, emblemGlowDefault, logoDefault;

    public RectTransform rt => (RectTransform)transform;

    // Crée une carte à partir du prefab
    public static CardView Spawn(CardView prefab, Transform parent, CardDef card, bool prismatic, bool faceUp, bool hyper = false)
    {
        var cv = Instantiate(prefab, parent, false);
        cv.name = "Card_" + card.name;
        cv.Setup(card, prismatic, faceUp, hyper);
        return cv;
    }

    public void Setup(CardDef c, bool prism, bool up, bool hyperVersion = false)
    {
        SaveDefaults();
        card = c; prismatic = prism; seed = Random.value * 10f;
        int r = (int)card.rarity;
        Color rc = RarityInfo.GetColor(card.rarity);

        glow.color = rc;
        SetGlow(0f);
        ambientGlow = r >= 2 ? new[] { 0.2f, 0.35f, 0.55f }[r - 2] : 0f;
        if (prismatic) ambientGlow = Mathf.Max(ambientGlow, 0.4f);

        // ---------- Recto ----------
        frame.color = prismatic ? Color.white : rc;
        frame.material = (r >= (int)Rarity.Supernova || prismatic) ? Proc.Hdr(1.45f) : null; // le cadre lui-même brille
        // Photo : dans le cadre (cartes peu rares) ou sur toute la carte (Nébuleuse, Supernova,
        // et toute photo haute ou carrée, qui laisserait des bandes noires dans le cadre, plus large que haut)
        var photo = Proc.Photo(card);
        float aspect = photo != null ? photo.width / (float)photo.height : 1f;
        bool full = card.FullArt || (photo != null && aspect < 1.2f);
        artBorder.gameObject.SetActive(!full);
        fullArtGroup.SetActive(full);
        inner.color = full ? new Color(0.01f, 0.01f, 0.03f) : Color.Lerp(new Color(0.03f, 0.03f, 0.08f), rc, 0.12f);
        artBorder.color = Color.Lerp(rc, Color.black, 0.45f);
        var target = full ? fullArt : art;
        (full ? fullArtFitter : artFitter).aspectRatio = aspect;
        // Pleine carte : la photo remplit toujours toute la zone (côtés coupés si elle est large), sinon on voit le bord de l'image
        fullArtFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        // Cadre : la photo le remplit toujours (côtés coupés si elle est très large ; avant, les photos
        // très larges entraient entières et laissaient des bandes en haut et en bas)
        artFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        Proc.RequestArt(card, target); // photo tout de suite ; illustration générée dans les frames suivantes

        nameText.text = card.name;
        for (int k = 0; k < statLabels.Length; k++)
        {
            bool has = card.stats != null && k < card.stats.Length;
            statLabels[k].transform.parent.gameObject.SetActive(has);
            if (!has) continue;
            statLabels[k].text = card.stats[k].label;
            statValues[k].text = card.stats[k].value;
        }
        for (int k = 0; k < stars.Length; k++)
        {
            bool on = k <= r;
            stars[k].gameObject.SetActive(on);
            if (!on) continue;
            stars[k].color = rc;
            stars[k].rectTransform.anchoredPosition = new Vector2((k - r * 0.5f) * 40f, 0f);
            stars[k].material = r >= (int)Rarity.Stellaire ? Proc.Hdr(1.5f + 0.4f * r) : null;
        }
        // Ligne « FAMILLE · RARETÉ » sur une étiquette sombre, pour qu'elle reste lisible sur les photos
        rarityText.text = "<color=#FFFFFFDD>" + card.family.ToUpper() + "</color>  ·  "
                        + RarityInfo.Name(card.rarity).ToUpper() + (prismatic ? "  ·  PRISMATIQUE" : "");
        rarityText.color = Color.Lerp(rc, Color.white, 0.2f);
        rarityText.fontSize = 18;
        while (rarityText.preferredWidth > rarityMaxWidth && rarityText.fontSize > 12) rarityText.fontSize--;
        rarityBadgeOutline.effectColor = new Color(rc.r, rc.g, rc.b, 0.9f);

        // Bord métallique pour les plus rares, teinté de la couleur de la rareté ; bord arc-en-ciel épais pour toute carte prismatique
        goldFoil.gameObject.SetActive(card.FullArt || prismatic);   // bord métallique : cartes rares seulement
        goldFoil.texture = prismatic ? prismFoil : metalFoil;
        goldFoil.color = prismatic ? Color.white : Color.Lerp(rc, Color.white, foilWhiten);
        float border = (card.FullArt || prismatic) ? rareBorder : normalBorder;
        foreach (var r2 in new[] { innerRect, (RectTransform)fullArtGroup.transform })
        { r2.offsetMin = new Vector2(border, border); r2.offsetMax = new Vector2(-border, -border); }
        if (goldFoil.gameObject.activeSelf) goldFoil.material = Proc.Hdr(prismatic ? 1.2f : r >= (int)Rarity.Supernova ? 1.35f : 1.15f);
        bool solar = r >= (int)Rarity.Supernova && !prismatic;
        solarPlasma.gameObject.SetActive(solar);
        outerLine.gameObject.SetActive(solar);
        innerLine.gameObject.SetActive(solar);
        foreach (var st in cornerStars) st.gameObject.SetActive(solar);
        flavorText.text = card.flavor;
        setText.text = card.set;
        numberText.text = card.setNumber.ToString("00") + "/" + card.SetCount;

        // Holo (Nébuleuse, Supernova, Prismatique) et reflet (Stellaire et plus)
        holo.color = new Color(1f, 1f, 1f, prismatic ? 0.14f : 0.18f);   // bandes arc-en-ciel légères : elles ternissaient la photo
        holo.enabled = r >= (int)Rarity.Nebuleuse || prismatic;
        shine.color = new Color(1f, 1f, 1f, prismatic ? 0.3f : 0.08f + 0.04f * r);   // discret : il cachait la carte sur téléphone
        shine.material = Proc.Hdr(1.2f);
        shine.enabled = r >= (int)Rarity.Stellaire || prismatic;

        // ---------- Verso ----------
        logoText.text = CardDatabase.GameName;
        SetBackTint(Color.white, 0f);

        newBadge.SetActive(false);
        ApplyHyper(hyperVersion);
        SetFace(up);
    }

    // Couleurs du prefab, pour pouvoir les remettre quand la carte n'est pas Hyper
    void SaveDefaults()
    {
        if (defaultsSaved) return;
        defaultsSaved = true;
        cornerStarDefault = new Color[cornerStars.Length];
        for (int i = 0; i < cornerStars.Length; i++) cornerStarDefault[i] = cornerStars[i].GetComponent<Graphic>().color;
        emblemDefault = emblem.color;
        emblemGlowDefault = emblemGlow.color;
        logoDefault = logoText.color;
    }

    // Passe la carte en Hyper Supernova (ou la remet normale). Seulement pour une Supernova non prismatique.
    public void SetHyper(bool on)
    {
        if (on == hyper) return;
        if (on) ApplyHyper(true);
        else Setup(card, prismatic, faceUp, false);
    }

    // Look « tout ou rien » de la Hyper : cadre, étoiles, étiquette, photo qui ondule, dos fissuré.
    // Le plasma bleu et les filets, eux, suivent hyperBlend dans Update (pour la transformation).
    void ApplyHyper(bool on)
    {
        hyper = on && card.rarity == Rarity.Supernova && !prismatic;
        hyperBlend = hyper ? 1f : 0f;
        bool solar = solarPlasma.gameObject.activeSelf;
        hyperPlasma.gameObject.SetActive(solar);   // invisible tant que hyperBlend = 0
        hyperPlasma.canvasRenderer.SetAlpha(hyperBlend);

        fullArt.material = hyper ? heatMaterial : null;
        for (int i = 0; i < cornerStars.Length; i++) cornerStars[i].GetComponent<Graphic>().color = hyper ? hyperStarColor : cornerStarDefault[i];
        backPlasma.gameObject.SetActive(hyper);
        if (cracksMaterial == null) cracksMaterial = backCracks.material;
        backCracks.material = cracksMaterial;   // (les éclairs orange de SetSupernovaCracks sont enlevés)
        backCracks.canvasRenderer.SetAlpha(1f);
        backCracks.gameObject.SetActive(hyper);
        float inset = hyper ? hyperBackInset : normalBackInset;
        backPattern.offsetMin = new Vector2(inset, inset);
        backPattern.offsetMax = new Vector2(-inset, -inset);
        emblem.color = hyper ? hyperStarColor : emblemDefault;
        emblemGlow.color = hyper ? new Color(RarityInfo.HyperColor.r, RarityInfo.HyperColor.g, RarityInfo.HyperColor.b, 0.7f) : emblemGlowDefault;
        logoText.color = hyper ? Color.Lerp(RarityInfo.HyperColor, Color.white, 0.5f) : logoDefault;
        if (!hyper) return;

        Color hc = RarityInfo.HyperColor;
        frame.color = hc;
        glow.color = hc;
        goldFoil.color = Color.Lerp(hc, Color.white, foilWhiten);
        foreach (var s in stars) if (s.gameObject.activeSelf) s.color = hyperStarColor;
        rarityText.text = rarityText.text.Replace("SUPERNOVA", "HYPER SUPERNOVA");
        rarityText.color = Color.Lerp(hc, Color.white, 0.3f);
        rarityText.fontSize = 18;
        while (rarityText.preferredWidth > rarityMaxWidth && rarityText.fontSize > 12) rarityText.fontSize--;
        rarityBadgeOutline.effectColor = new Color(hc.r, hc.g, hc.b, 0.9f);
    }

    // Éclairs orange sur le dos d'une Supernova : vue détaillée de la collection, et révélation épique du booster
    // (ils poussent pendant l'anticipation : progress 0..1,05 ; light = lumière). Remis à zéro par Setup.
    Material cracksMaterial;          // matériau d'origine (fissures bleues de la Hyper)
    Material supernovaCracksInstance; // copie : l'asset SupernovaCracks.mat ne change pas
    public void SetSupernovaCracks(bool on, float progress = 1.05f, float light = 1f)
    {
        if (card == null || hyper || supernovaCracksMaterial == null) return;
        bool show = on && card.rarity == Rarity.Supernova;
        if (cracksMaterial == null) cracksMaterial = backCracks.material;
        if (backCracks.gameObject.activeSelf != show) backCracks.gameObject.SetActive(show);
        if (!show) { backCracks.material = cracksMaterial; return; }
        if (supernovaCracksInstance == null) supernovaCracksInstance = new Material(supernovaCracksMaterial);
        if (backCracks.material != supernovaCracksInstance) backCracks.material = supernovaCracksInstance;
        supernovaCracksInstance.SetFloat("_Progress", progress);
        var m = backCracks.materialForRendering;   // copie faite par le Mask du dos
        if (m != supernovaCracksInstance) m.SetFloat("_Progress", progress);
        backCracks.canvasRenderer.SetAlpha(light);
    }

    public void SetFace(bool up)
    {
        faceUp = up;
        front.gameObject.SetActive(up);
        back.gameObject.SetActive(!up);
        if (!up) SetGlow(0f);
    }

    // Retournement : la carte s'écrase horizontalement, change de face, puis revient avec un rebond
    public void Flip(float duration, System.Action onMid = null, System.Action onDone = null)
    {
        Sfx.Flip();
        Tween.Run(flipper, Tween.ChScale, duration * 0.5f, Ease.InQuad,
            k => flipper.localScale = new Vector3(1f - k, 1f + k * 0.08f, 1f),
            () =>
            {
                SetFace(!faceUp);
                onMid?.Invoke();
                Tween.Run(flipper, Tween.ChScale, duration * 0.5f, Ease.OutBack,
                    k => flipper.localScale = new Vector3(k, 1.08f - 0.08f * k, 1f), onDone);
            });
    }

    // Alpha du CanvasRenderer : la lueur pulse sans reconstruire sa forme à chaque image
    public void SetGlow(float a) => glow.canvasRenderer.SetAlpha(a);

    public void SetBackTint(Color c, float a) { c.a = a; backTint.color = c; }

    void Update()
    {
        if (card == null) return;
        float t = Time.time + seed;
        if (faceUp)
        {
            Vector2 tilt = extraTilt + (useInputTilt ? TiltInput.Value : Vector2.zero);
            if (holo.enabled) holo.uvRect = new Rect(tilt.x * 0.5f + t * 0.03f, tilt.y * 0.5f, 1.3f, 1.3f);
            if (shine.enabled) shine.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-700f, 700f, Mathf.Repeat(t / shinePeriod, 1f)), 0f);
            if (goldFoil.gameObject.activeSelf) goldFoil.uvRect = new Rect(tilt.x * 0.6f + t * (prismatic ? 0.25f : 0.05f), tilt.y * 0.6f, 1f, 1.4f); // reflets qui glissent (l'arc-en-ciel tourne plus vite)
            if (ambientGlow > 0f) SetGlow(ambientGlow * (0.75f + 0.25f * Mathf.Sin(t * 2.5f)));
            if (solarPlasma.gameObject.activeSelf) AnimateSolarBorder(t);
        }
        else
        {
            emblem.rectTransform.localEulerAngles = new Vector3(0f, 0f, t * 15f);
            if (hyper) backPlasma.uvRect = new Rect(t * plasmaFlow.x, t * plasmaFlow.y, plasmaScale, plasmaScale * 1.4f);
        }
    }

    // Bordure solaire : le plasma coule, les filets respirent, les étoiles scintillent
    void AnimateSolarBorder(float t)
    {
        var uv = new Rect(t * plasmaFlow.x, t * plasmaFlow.y, plasmaScale, plasmaScale * 1.4f);
        solarPlasma.uvRect = uv;
        if (hyperBlend > 0f) hyperPlasma.uvRect = uv;
        hyperPlasma.canvasRenderer.SetAlpha(hyperBlend);
        float lp = 0.8f + 0.2f * Mathf.Sin(t * (hyperBlend > 0.5f ? 3.2f : 2.4f));
        Color lc = Color.Lerp(lineColor, hyperLineColor, hyperBlend);
        outerLine.color = lc * lp;
        innerLine.color = lc * (1.8f - lp);
        for (int i = 0; i < cornerStars.Length; i++)
        {
            float s = 0.75f + 0.35f * Mathf.Sin(t * 3.1f + i * 1.9f);
            cornerStars[i].localScale = Vector3.one * Mathf.Max(0.2f, s);
            cornerStars[i].localRotation = Quaternion.Euler(0f, 0f, t * 25f * (i % 2 == 0 ? 1f : -1f));
        }
    }
}
