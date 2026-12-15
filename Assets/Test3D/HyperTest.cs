using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// TEST « Hyper Supernova » (scène Assets/Scenes/TestHyper.unity, pas encore dans le jeu).
// Par-dessus la Supernova normale (Card3DTest + SupernovaFX), passe tout en feu bleu-blanc très chaud
// et ajoute des effets : couronne plus grande, plus de braises, anneau en orbite, éclairs, photo qui ondule.
// Le passage Supernova → Hyper est progressif (blend 0..1) pour pouvoir montrer la transformation.
// Touches : R = transformation (la carte sort en Supernova normale, puis devient Hyper) ;
//           E = révélation directe (dos fissuré) ; H = Hyper oui / non (pour comparer) ;
//           flèches gauche / droite = Supernova précédente / suivante. Glisser = tourner, clic = retourner.
public class HyperTest : MonoBehaviour
{
    [SerializeField] Card3DTest cardTest;
    [SerializeField] bool hyper = true;
    [SerializeField] Transform shakeTarget;            // la caméra, secouée pendant la révélation

    [Header("Couleurs Hyper (HDR : > 1 = brille avec le bloom)")]
    [SerializeField] Color coronaColorA = new Color(0.18f, 0.42f, 1f);
    [SerializeField] Color coronaColorB = new Color(0.55f, 0.85f, 1f);
    [SerializeField] Color haloColor = new Color(0.12f, 0.32f, 1f);
    [SerializeField] float coronaIntensity = 2.2f;
    [SerializeField] float coronaScale = 1.25f;        // couronne plus grande que la Supernova normale
    [SerializeField] Color edgeColor = new Color(0.6f, 0.85f, 1f);
    [SerializeField] float edgePulseMin = 1f, edgePulseMax = 4f, edgePulseSpeed = 3.5f;
    [SerializeField] Color lineColor = new Color(0.75f, 0.92f, 1.3f);
    [SerializeField] Color starColor = new Color(0.85f, 0.95f, 1f);
    [SerializeField] Color frameColor = new Color(0.55f, 0.82f, 1f);
    [SerializeField] Color lightColor = new Color(0.6f, 0.8f, 1f);
    [SerializeField] Gradient emberColors;

    [Header("Carte filmée (bordure, photo)")]
    [SerializeField] RawImage solarPlasma;
    [SerializeField] RawImage hyperPlasmaFront;        // plasma bleu posé sur l'orange : sa transparence suit le blend
    [SerializeField] Texture hyperPlasma;
    [SerializeField] Image outerLine, innerLine, frame, glow;
    [SerializeField] Image[] cornerStars;
    [SerializeField] RawImage fullArt;
    [SerializeField] Material heatMaterial;            // ondulation de chaleur + reflets (shader HyperHeat)
    [SerializeField] Text rarityText;
    [SerializeField] Image[] rarityStars;              // les 5 petites étoiles sous le nom
    [SerializeField] Outline rarityBadgeOutline;       // contour de l'étiquette « FAMILLE · RARETÉ »

    [Header("Dos de la carte")]
    [SerializeField] RawImage backPlasma;              // bord de plasma bleu (comme le recto)
    [SerializeField] RawImage backCracks;              // fissures de lumière (shader HyperCracks)
    [SerializeField] RectTransform backPattern;        // motif du dos, réduit pour épaissir le bord
    [SerializeField] float backBorder = 22f;
    [SerializeField] Image backEmblem, backEmblemGlow;
    [SerializeField] Text backLogo;
    [SerializeField] float cracksRest = 0.32f;         // fissures au repos (0 = aucune, 1 = jusqu'aux bords)
    [SerializeField] float cracksRestLight = 0.55f;    // lumière des fissures au repos
    [SerializeField] float cracksChargeLight = 1.6f;   // lumière des fissures à la fin de la charge

    [Header("Effets 3D (ceux de SupernovaFX)")]
    [SerializeField] Transform coronaA, coronaB;
    [SerializeField] Renderer coronaARenderer, coronaBRenderer, haloRenderer;
    [SerializeField] ParticleSystem embers, flipBurst;
    [SerializeField] Light sweepLight;
    [SerializeField] MeshRenderer cardRenderer;
    [SerializeField] float embersMultiplier = 2.5f;

    [Header("Anneau en orbite")]
    [SerializeField] Transform ring;
    [SerializeField] Renderer ringRenderer;
    [SerializeField] Color ringColor = new Color(0.5f, 0.8f, 1.8f);
    [SerializeField] float ringSpin = 30f, ringTilt = 72f, ringScale = 10f;

    [Header("Éclairs")]
    [SerializeField] LineRenderer[] bolts;
    [SerializeField] Color boltColor = new Color(0.7f, 0.9f, 3f);
    [SerializeField] Vector2 boltInterval = new Vector2(0.15f, 0.9f);
    [SerializeField] float boltLife = 0.14f;

    [Header("Révélation directe (touche E)")]
    [SerializeField] Image flash;
    [SerializeField] Text revealText;
    [SerializeField] float chargeTime = 1.4f;

    [Header("Transformation (touche R)")]
    [SerializeField] float calmTime = 2f;              // la Supernova normale reste tranquille
    [SerializeField] float anomalyTime = 2.4f;         // le bleu gagne, ça tremble, ça grésille
    [SerializeField] float anomalyBlend = 0.55f;       // jusqu'où le bleu monte avant l'explosion
    [SerializeField] float glitchChance = 0.18f;       // à la fin de l'anomalie : clignote orange / bleu

    // Valeurs d'origine, remises quand on coupe le mode Hyper
    Material origArtMat;
    Color[] origStarColors;
    Color origLightColor, origEmblem, origEmblemGlow, origLogo;
    Vector2 origPatternMin, origPatternMax;
    ParticleSystem.MinMaxGradient origEmberStart, origBurstStart;
    float origEmberRate;
    bool origEmberCol;

    MaterialPropertyBlock block;
    Vector3 shakeBase;
    float shake, charge;
    float blend;          // 0 = Supernova normale, 1 = Hyper (couronne, tranche, filets, plasma, éclairs, lumière)
    float ringGrow = 1f;  // apparition de l'anneau
    bool isSupernova, look, busy;
    float[] boltTimers;
    List<CardDef> supernovas;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        origArtMat = fullArt.material == fullArt.defaultMaterial ? null : fullArt.material;
        origStarColors = new Color[cornerStars.Length];
        for (int i = 0; i < cornerStars.Length; i++) origStarColors[i] = cornerStars[i].color;
        origLightColor = sweepLight.color;
        origEmblem = backEmblem.color; origEmblemGlow = backEmblemGlow.color; origLogo = backLogo.color;
        origPatternMin = backPattern.offsetMin; origPatternMax = backPattern.offsetMax;
        var em = embers.main; origEmberStart = em.startColor;
        var fb = flipBurst.main; origBurstStart = fb.startColor;
        origEmberRate = embers.emission.rateOverTimeMultiplier;
        origEmberCol = embers.colorOverLifetime.enabled;
        // Éclairs derrière la carte (comme la couronne) ; l'anneau, lui, passe devant ET derrière (file 3000 + profondeur)
        boltTimers = new float[bolts.Length];
        foreach (var b in bolts) { b.material.renderQueue = 1990; b.enabled = false; }
        if (shakeTarget != null) shakeBase = shakeTarget.localPosition;
        supernovas = CardDatabase.All.FindAll(c => c.rarity == Rarity.Supernova);
        hyperPlasmaFront.texture = hyperPlasma;
    }

    void OnEnable() { cardTest.CardChanged += Apply; }
    void OnDisable() { cardTest.CardChanged -= Apply; }

    void Start()
    {
        Apply();
        SetFlash(0f);
        revealText.gameObject.SetActive(false);
    }

    // Nouvelle carte affichée (ou H) : tout Hyper ou tout normal
    void Apply()
    {
        var c = cardTest.Current;
        isSupernova = c != null && c.rarity == Rarity.Supernova;
        blend = hyper ? 1f : 0f;
        ringGrow = 1f;
        SetLook(hyper);
    }

    // Les parties « tout ou rien » du look Hyper (photo, couleurs fixes de la carte, dos, braises).
    // Le reste (couronne, tranche, filets, plasma, éclairs, anneau, lumière) suit le blend dans LateUpdate.
    void SetLook(bool on)
    {
        look = on && isSupernova;
        bool l = look;
        fullArt.material = l ? heatMaterial : origArtMat;
        for (int i = 0; i < cornerStars.Length; i++) cornerStars[i].color = l ? starColor : origStarColors[i];
        if (l)
        {
            frame.color = frameColor;
            glow.color = frameColor;
            if (!rarityText.text.Contains("HYPER")) rarityText.text = rarityText.text.Replace("SUPERNOVA", "HYPER SUPERNOVA");
            foreach (var s in rarityStars) s.color = starColor;
            rarityBadgeOutline.effectColor = frameColor;
            rarityText.color = Color.Lerp(frameColor, Color.white, 0.3f);
        }
        else if (isSupernova && rarityText.text.Contains("HYPER"))
            cardTest.ShowCard(cardTest.Current);   // remet la carte normale (CardView.Setup) puis rappelle Apply

        // Dos : bord de plasma, fissures, emblème bleu-blanc qui brille
        backPlasma.gameObject.SetActive(l);
        backCracks.gameObject.SetActive(l);
        backPattern.offsetMin = l ? new Vector2(backBorder, backBorder) : origPatternMin;
        backPattern.offsetMax = l ? new Vector2(-backBorder, -backBorder) : origPatternMax;
        backEmblem.color = l ? starColor : origEmblem;
        // (pas de matériau HDR sur l'emblème : le bloom fait ressortir le fond carré du sprite Sparkle)
        backLogo.color = l ? Color.Lerp(frameColor, Color.white, 0.5f) : origLogo;
        backEmblemGlow.color = l ? frameColor : origEmblemGlow;
        backEmblemGlow.canvasRenderer.SetAlpha(1f);

        var em = embers.main; em.startColor = l ? new ParticleSystem.MinMaxGradient(emberColors) : origEmberStart;
        var fb = flipBurst.main; fb.startColor = l ? new ParticleSystem.MinMaxGradient(emberColors) : origBurstStart;
        var emi = embers.emission; emi.rateOverTimeMultiplier = origEmberRate * (l ? embersMultiplier : 1f);
        var col = embers.colorOverLifetime; col.enabled = !l && origEmberCol;   // la couleur d'origine (orange) est coupée
    }

    void Update()
    {
        float dt = Time.deltaTime;
        var kb = Keyboard.current;
        if (kb != null && !busy)
        {
            if (kb.hKey.wasPressedThisFrame) { hyper = !hyper; Apply(); }
            if (kb.rKey.wasPressedThisFrame && isSupernova) StartCoroutine(Transformation());
            if (kb.eKey.wasPressedThisFrame && isSupernova) StartCoroutine(Reveal());
            if (kb.rightArrowKey.wasPressedThisFrame) NextSupernova(1);
            if (kb.leftArrowKey.wasPressedThisFrame) NextSupernova(-1);
        }

        // Tremblement de la caméra
        if (shakeTarget != null)
        {
            Vector2 r = Random.insideUnitCircle * shake;
            shakeTarget.localPosition = shakeBase + new Vector3(r.x, r.y, 0f);
        }
        if (!busy) shake = Mathf.MoveTowards(shake, 0f, dt * 2f);

        if (isSupernova) UpdateBolts(dt);
    }

    void LateUpdate()
    {
        bool on = isSupernova && blend > 0.001f;
        ring.gameObject.SetActive(on && ringGrow > 0.001f);
        hyperPlasmaFront.gameObject.SetActive(isSupernova);
        hyperPlasmaFront.canvasRenderer.SetAlpha(isSupernova ? blend : 0f);
        if (!on) return;

        float t = Time.time;
        float b = blend;
        float boost = 1f + charge * 1.5f;

        // Couronne : SupernovaFX vient de régler échelle et couleurs (orange) ; on mélange vers le bleu
        float grow = Mathf.Lerp(1f, coronaScale, b) * (1f + charge * 0.25f);
        coronaA.localScale *= grow;
        coronaB.localScale *= grow;
        MixColor(coronaARenderer, coronaColorA * coronaIntensity * boost * (0.55f + 0.15f * Mathf.Sin(t * 2.6f)), b);
        MixColor(coronaBRenderer, coronaColorB * coronaIntensity * boost * (0.45f + 0.15f * Mathf.Sin(t * 2.0f + 2f)), b);
        MixColor(haloRenderer, haloColor * boost * (1.1f + 0.3f * Mathf.Sin(t * 1.6f)), b);
        sweepLight.color = Color.Lerp(origLightColor, lightColor, b);

        // Tranche qui pulse en bleu-blanc, plus fort et plus vite
        float k = Mathf.Lerp(edgePulseMin, edgePulseMax, 0.5f + 0.5f * Mathf.Sin(t * edgePulseSpeed));
        cardRenderer.GetPropertyBlock(block, 2);
        Color baseC = block.GetColor("_BaseColor"), emiC = block.GetColor("_EmissionColor");
        block.SetColor("_BaseColor", Color.Lerp(baseC, edgeColor, b));
        block.SetColor("_EmissionColor", Color.Lerp(emiC, edgeColor * k * boost, b));
        cardRenderer.SetPropertyBlock(block, 2);

        // Bordure : le plasma bleu suit l'orange ; filets (CardView les remet en doré à chaque image)
        hyperPlasmaFront.uvRect = solarPlasma.uvRect;
        float lp = 0.8f + 0.2f * Mathf.Sin(t * 3.2f);
        outerLine.color = Color.Lerp(outerLine.color, lineColor * lp, b);
        innerLine.color = Color.Lerp(innerLine.color, lineColor * (1.8f - lp), b);

        // Dos : le plasma coule, les fissures grésillent (et s'étendent pendant la charge de la révélation)
        if (look)
        {
            backPlasma.uvRect = new Rect(t * 0.035f, t * 0.022f, 0.55f, 0.55f * 1.4f);
            var cm = backCracks.materialForRendering;   // le matériau vraiment utilisé (copie faite par le Mask du dos)
            cm.SetFloat("_Progress", Mathf.Lerp(cracksRest + 0.02f * Mathf.Sin(t * 1.7f), 1f, charge));
            backCracks.canvasRenderer.SetAlpha(Mathf.Lerp(cracksRestLight * (0.85f + 0.15f * Mathf.Sin(t * 2.3f)), cracksChargeLight, charge));
            backEmblemGlow.canvasRenderer.SetAlpha(Mathf.Lerp(0.55f + 0.2f * Mathf.Sin(t * 2.3f), 1f, charge));
        }

        // Anneau en orbite : penché, il passe devant puis derrière la carte
        ring.localRotation = Quaternion.Euler(ringTilt + 6f * Mathf.Sin(t * 0.7f), 18f * Mathf.Sin(t * 0.45f), t * ringSpin);
        ring.localScale = Vector3.one * ringScale * ringGrow * (1f + 0.03f * Mathf.Sin(t * 2.2f) + charge * 0.15f);
        ringRenderer.GetPropertyBlock(block);
        block.SetColor("_BaseColor", ringColor * boost * b * (0.8f + 0.2f * Mathf.Sin(t * 4.1f)));
        ringRenderer.SetPropertyBlock(block);
    }

    // Mélange la couleur réglée par SupernovaFX (orange) avec la couleur Hyper
    void MixColor(Renderer r, Color hyperColor, float b)
    {
        r.GetPropertyBlock(block);
        block.SetColor("_BaseColor", Color.Lerp(block.GetColor("_BaseColor"), hyperColor, b));
        r.SetPropertyBlock(block);
    }

    // Éclairs : petits arcs électriques qui jaillissent du bord de la carte, au hasard (plus nombreux avec le blend)
    void UpdateBolts(float dt)
    {
        for (int i = 0; i < bolts.Length; i++)
        {
            var b = bolts[i];
            if (blend <= 0.001f) { b.enabled = false; continue; }
            boltTimers[i] -= dt * (1f + charge * 4f) * blend;
            if (b.enabled && boltTimers[i] < 0f) { b.enabled = false; boltTimers[i] = Random.Range(boltInterval.x, boltInterval.y); }
            else if (!b.enabled && boltTimers[i] < 0f) { MakeBolt(b); b.enabled = true; boltTimers[i] = boltLife; }
            else if (b.enabled && Random.value < 0.35f) MakeBolt(b, false);   // l'éclair crépite (même direction, autre forme)
        }
    }

    Vector3[] boltPts = new Vector3[10];
    Vector2[] boltDir = new Vector2[8];

    void MakeBolt(LineRenderer b, bool newDirection = true)
    {
        int id = System.Array.IndexOf(bolts, b);
        if (newDirection) boltDir[id] = new Vector2(Random.Range(0f, Mathf.PI * 2f), Random.Range(1.2f, 2.8f));
        float a = boltDir[id].x, len = boltDir[id].y;
        Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        // départ sur le bord de la carte (5 × 7)
        Vector2 start = dir * Mathf.Min(2.4f / Mathf.Max(0.01f, Mathf.Abs(dir.x)), 3.4f / Mathf.Max(0.01f, Mathf.Abs(dir.y)));
        Vector2 side = new Vector2(-dir.y, dir.x);
        b.positionCount = boltPts.Length;
        for (int p = 0; p < boltPts.Length; p++)
        {
            float u = p / (float)(boltPts.Length - 1);
            float jitter = (p == 0) ? 0f : Random.Range(-0.35f, 0.35f) * (1f - u * 0.5f);
            Vector2 q = start + dir * (len * u) + side * jitter;
            boltPts[p] = new Vector3(q.x, q.y, 0.25f);
        }
        b.SetPositions(boltPts);
        b.widthMultiplier = Random.Range(0.06f, 0.12f) * (1f + charge);
        b.GetPropertyBlock(block);
        block.SetColor("_BaseColor", boltColor * Random.Range(0.7f, 1.3f));
        b.SetPropertyBlock(block);
    }

    void NextSupernova(int step)
    {
        int i = supernovas.IndexOf(cardTest.Current);
        i = (i + step + supernovas.Count) % supernovas.Count;
        cardTest.ShowCard(supernovas[i]);
    }

    // ---------- TRANSFORMATION (touche R) ----------
    // 1. la carte sort comme une Supernova normale (orange) ; 2. quelques secondes de calme ;
    // 3. anomalie : le bleu gagne la couronne et la bordure, des éclairs apparaissent, ça tremble de plus en plus,
    //    la carte clignote entre orange et bleu ; 4. explosion : flash, la carte tourne sur elle-même,
    //    tout passe en Hyper sous le flash, l'anneau apparaît, texte « HYPER SUPERNOVA ! ».
    IEnumerator Transformation()
    {
        busy = true;
        hyper = false;
        blend = 0f; charge = 0f;
        SetLook(false);
        if (cardTest.FaceUp) { cardTest.Flip(); yield return new WaitForSeconds(0.7f); }
        yield return new WaitForSeconds(0.4f);

        // 1. révélation d'une Supernova normale
        shake = 0.15f;
        cardTest.Flip();
        yield return new WaitForSeconds(0.25f);
        shake = 0f;

        // 2. calme
        yield return new WaitForSeconds(calmTime);

        // 3. anomalie
        for (float t = 0f; t < anomalyTime; t += Time.deltaTime)
        {
            float k = t / anomalyTime;
            float smooth = k * k;
            blend = smooth * anomalyBlend;
            // instabilité : de plus en plus souvent, une image tout en bleu
            if (k > 0.45f && Random.value < glitchChance * k) blend = 1f;
            charge = smooth;
            shake = 0.015f + smooth * 0.2f;
            SetFlash(smooth * 0.25f);
            yield return null;
        }

        // 4. explosion
        charge = 0f;
        blend = 1f;
        hyper = true;
        SetLook(true);
        SetFlash(1f);
        shake = 0.9f;
        cardTest.Spin(1);
        flipBurst.Emit(250);
        ringGrow = 0f;
        busy = false;   // le tremblement redescend tout seul
        yield return PopText(t => ringGrow = Ease.OutBack(t));
    }

    // ---------- RÉVÉLATION DIRECTE (touche E) ----------
    // La carte de dos (fissurée) se charge (tremblement qui monte, éclairs, couronne qui gonfle),
    // puis flash bleu-blanc, gros tremblement, retournement avec étincelles et texte « HYPER SUPERNOVA ! »
    IEnumerator Reveal()
    {
        busy = true;
        hyper = true;
        Apply();
        if (cardTest.FaceUp) { cardTest.Flip(); yield return new WaitForSeconds(0.7f); }

        for (float t = 0f; t < chargeTime; t += Time.deltaTime)
        {
            float k = t / chargeTime;
            charge = k * k;
            shake = 0.02f + charge * 0.22f;
            SetFlash(charge * 0.3f);
            yield return null;
        }

        // BOUM
        charge = 0f;
        cardTest.Flip();
        flipBurst.Emit(250);
        shake = 0.8f;
        busy = false;   // le tremblement redescend tout seul
        yield return PopText(null);
    }

    // Flash qui s'efface + texte « HYPER SUPERNOVA ! » qui arrive en grossissant, reste, puis s'efface
    IEnumerator PopText(System.Action<float> during)
    {
        revealText.gameObject.SetActive(true);
        var rt = revealText.rectTransform;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
        {
            SetFlash(1f - t);
            rt.localScale = Vector3.one * Mathf.LerpUnclamped(2.4f, 1f, Ease.OutBack(t));
            revealText.canvasRenderer.SetAlpha(Mathf.Clamp01(t * 3f));
            during?.Invoke(t);
            yield return null;
        }
        during?.Invoke(1f);
        SetFlash(0f);
        rt.localScale = Vector3.one;
        yield return new WaitForSeconds(1.6f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
        {
            revealText.canvasRenderer.SetAlpha(1f - t);
            yield return null;
        }
        revealText.gameObject.SetActive(false);
    }

    void SetFlash(float a) => flash.canvasRenderer.SetAlpha(a);
}
