using UnityEngine;

// Effets spéciaux autour d'une carte Supernova en 3D (Card3DStudio/Stage3D/SupernovaFX dans la scène Main).
// - couronne solaire : 2 couches de rayons qui tournent en sens inverse et "respirent" ;
// - halo derrière la carte ;
// - braises qui montent derrière la carte ;
// - lumière qui tourne autour de la carte (les reflets glissent sur la surface et la tranche) ;
// - tranche qui pulse ;
// - explosion d'étincelles à chaque retournement.
// Hyper Supernova : tout passe en bleu-blanc, couronne plus grande, 2,5× plus de braises,
// anneau en orbite (passe devant puis derrière la carte) et éclairs qui jaillissent du bord.
// hyperBlend (0 = Supernova, 1 = Hyper) permet de montrer la transformation dans le booster.
// Tout est éteint pour les autres raretés. Piloté par Card3DStudio (jeu) ou Card3DTest (scène de test).
public class SupernovaFX : MonoBehaviour
{
    [Tooltip("Scène de test seulement (vide dans le jeu : c'est Card3DStudio qui appelle SetCard / Burst)")]
    [SerializeField] Card3DTest cardTest;

    [Header("Couronne et halo (derrière la carte)")]
    [SerializeField] Transform coronaA;
    [SerializeField] Transform coronaB;
    [SerializeField] Renderer coronaARenderer, coronaBRenderer, haloRenderer;
    [SerializeField] float coronaSpeedA = 8f, coronaSpeedB = -5f;   // degrés / seconde
    [SerializeField] float breathe = 0.06f;                          // amplitude du "souffle"
    [SerializeField] float coronaIntensity = 1.6f;                   // > 1 = brille avec le bloom
    [SerializeField] Color coronaColorA = new Color(1f, 0.28f, 0.05f);   // rayons du fond : orange-rouge
    [SerializeField] Color coronaColorB = new Color(1f, 0.5f, 0.1f);     // rayons du dessus : orange
    [SerializeField] Color haloColor = new Color(0.9f, 0.22f, 0.04f);

    [Header("Particules")]
    [SerializeField] ParticleSystem embers;
    [SerializeField] ParticleSystem flipBurst;

    [Header("Lumière qui tourne")]
    [SerializeField] Light sweepLight;
    [SerializeField] float sweepRadius = 5f, sweepSpeed = 0.6f;

    [Header("Tranche qui pulse")]
    [SerializeField] MeshRenderer cardRenderer;
    [SerializeField] float edgePulseMin = 0.4f, edgePulseMax = 2.2f, edgePulseSpeed = 2.2f;

    [Header("Hyper Supernova (bleu-blanc)")]
    [SerializeField] Color hyperCoronaA = new Color(0.18f, 0.42f, 1f);
    [SerializeField] Color hyperCoronaB = new Color(0.55f, 0.85f, 1f);
    [SerializeField] Color hyperHalo = new Color(0.12f, 0.32f, 1f);
    [SerializeField] float hyperIntensity = 2.2f;
    [SerializeField] float hyperCoronaScale = 1.25f;   // couronne plus grande
    [SerializeField] Color hyperEdge = new Color(0.6f, 0.85f, 1f);
    [SerializeField] float hyperEdgeMin = 1f, hyperEdgeMax = 4f, hyperEdgeSpeed = 3.5f;
    [SerializeField] Color hyperLight = new Color(0.6f, 0.8f, 1f);
    [SerializeField] Gradient hyperEmbers;
    [SerializeField] float hyperEmbersMultiplier = 2.5f;
    [SerializeField] Transform ring;                   // anneau en orbite (dessiné après la carte : il passe devant et derrière)
    [SerializeField] Renderer ringRenderer;
    [SerializeField] Color ringColor = new Color(0.5f, 0.8f, 1.8f);
    [SerializeField] float ringSpin = 30f, ringTilt = 62f, ringScale = 10f;
    [SerializeField] LineRenderer[] bolts;             // éclairs qui jaillissent du bord de la carte
    [SerializeField] Color boltColor = new Color(0.7f, 0.9f, 3f);
    [SerializeField] Vector2 boltInterval = new Vector2(0.15f, 0.9f);
    [SerializeField] float boltLife = 0.14f;

    [System.NonSerialized] public float hyperBlend;    // 0 = Supernova, 1 = Hyper
    [System.NonSerialized] public float charge;        // 0..1 : la couronne gonfle, les éclairs s'accélèrent (transformation)
    [System.NonSerialized] public float ringGrow = 1f; // apparition de l'anneau (0..1)

    MaterialPropertyBlock block;
    bool active, pulseEdge;
    Color rarityColor = Color.white, lightColor;
    ParticleSystem.MinMaxGradient emberStart, burstStart;
    float emberRate;
    bool emberCol;
    float[] boltTimers;
    Vector2[] boltDir;
    readonly Vector3[] boltPts = new Vector3[10];

    void Awake()
    {
        // Effets dessinés avant la carte (opaque, file 2000) : la carte les recouvre toujours, même quand elle tourne.
        // Réglé ici car URP remet la file des matériaux transparents à 3000 dans l'asset.
        foreach (var r in GetComponentsInChildren<Renderer>(true)) r.material.renderQueue = 1990;
        // Sauf l'anneau : dessiné après la carte, avec la profondeur, il passe devant puis derrière elle
        if (ringRenderer != null) ringRenderer.material.renderQueue = 3000;

        lightColor = sweepLight.color;
        var em = embers.main; emberStart = em.startColor;
        var fb = flipBurst.main; burstStart = fb.startColor;
        emberRate = embers.emission.rateOverTimeMultiplier;
        emberCol = embers.colorOverLifetime.enabled;
        if (bolts == null) bolts = new LineRenderer[0];
        boltTimers = new float[bolts.Length];
        boltDir = new Vector2[bolts.Length];
        foreach (var b in bolts) b.enabled = false;
        if (ring != null) ring.gameObject.SetActive(false);
    }

    void OnEnable()
    {
        if (cardTest == null) return;
        cardTest.CardChanged += Refresh;
        cardTest.Flipped += Burst;
    }

    void OnDisable()
    {
        if (cardTest == null) return;
        cardTest.CardChanged -= Refresh;
        cardTest.Flipped -= Burst;
    }

    void Start()
    {
        if (cardTest != null) Refresh();
        else SetCard(null, false);   // éteint au départ dans le jeu
    }

    void Refresh() => SetCard(cardTest.Current, false);

    // Allume les effets si la carte est une Supernova (null = tout éteindre).
    // Prismatique : la tranche arc-en-ciel de Card3DStudio est gardée (pas de pulsation).
    public void SetCard(CardDef c, bool prismatic, bool hyper = false)
    {
        active = c != null && c.rarity == Rarity.Supernova;
        pulseEdge = active && !prismatic;
        if (c != null) rarityColor = RarityInfo.GetColor(c.rarity);
        coronaA.gameObject.SetActive(active);
        coronaB.gameObject.SetActive(active);
        haloRenderer.gameObject.SetActive(active);
        sweepLight.enabled = active;
        charge = 0f;
        ringGrow = 1f;
        hyperBlend = active && hyper ? 1f : 0f;
        SetHyperLook(active && hyper);
        if (active) { if (!embers.isPlaying) embers.Play(); }
        else
        {
            embers.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            flipBurst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach (var b in bolts) b.enabled = false;
            if (ring != null) ring.gameObject.SetActive(false);
        }
    }

    // Braises et étincelles bleu-blanc (tout ou rien : au moment de l'explosion de la transformation)
    public void SetHyperLook(bool on)
    {
        var em = embers.main; em.startColor = on ? new ParticleSystem.MinMaxGradient(hyperEmbers) : emberStart;
        var fb = flipBurst.main; fb.startColor = on ? new ParticleSystem.MinMaxGradient(hyperEmbers) : burstStart;
        var emi = embers.emission; emi.rateOverTimeMultiplier = emberRate * (on ? hyperEmbersMultiplier : 1f);
        var col = embers.colorOverLifetime; col.enabled = !on && emberCol;   // la couleur d'origine (orange) est coupée
    }

    // Étincelles du retournement
    public void Burst()
    {
        if (active) flipBurst.Play();
    }

    // Grosse gerbe d'étincelles (explosion de la transformation Hyper)
    public void BigBurst(int count)
    {
        if (active) flipBurst.Emit(count);
    }

    void Update()
    {
        if (!active) return;
        float t = Time.time;
        float h = hyperBlend;
        float boost = 1f + charge * 1.5f;
        float b = 1f + Mathf.Sin(t * 1.3f) * breathe;
        float b2 = 1f + Mathf.Sin(t * 1.7f + 1.5f) * breathe;
        float grow = Mathf.Lerp(1f, hyperCoronaScale, h) * (1f + charge * 0.25f);
        coronaA.localRotation = Quaternion.Euler(0f, 0f, t * coronaSpeedA);
        coronaB.localRotation = Quaternion.Euler(0f, 0f, t * coronaSpeedB);
        coronaA.localScale = Vector3.one * 13f * b * grow;
        coronaB.localScale = Vector3.one * 11f * b2 * grow;

        // Couleurs HDR (le bloom les fait briller) : orange, ou bleu-blanc pour la Hyper
        float wA = 0.55f + 0.15f * Mathf.Sin(t * 2.1f), wB = 0.45f + 0.15f * Mathf.Sin(t * 1.6f + 2f);
        SetColor(coronaARenderer, Color.Lerp(coronaColorA * coronaIntensity * wA, hyperCoronaA * hyperIntensity * boost * wA, h));
        SetColor(coronaBRenderer, Color.Lerp(coronaColorB * coronaIntensity * wB, hyperCoronaB * hyperIntensity * boost * wB, h));
        SetColor(haloRenderer, Color.Lerp(haloColor * (0.9f + 0.25f * Mathf.Sin(t * 1.3f)), hyperHalo * boost * (1.1f + 0.3f * Mathf.Sin(t * 1.6f)), h));

        // Lumière qui tourne devant la carte
        float a = t * sweepSpeed;
        sweepLight.transform.localPosition = new Vector3(Mathf.Cos(a) * sweepRadius, Mathf.Sin(a * 1.3f) * sweepRadius * 0.8f, -3f);
        sweepLight.color = Color.Lerp(lightColor, hyperLight, h);

        // Tranche qui pulse (couleur de la rareté, ou bleu-blanc plus fort et plus vite)
        if (pulseEdge && cardRenderer != null)
        {
            if (block == null) block = new MaterialPropertyBlock();
            float k = Mathf.Lerp(edgePulseMin, edgePulseMax, 0.5f + 0.5f * Mathf.Sin(t * edgePulseSpeed));
            float kh = Mathf.Lerp(hyperEdgeMin, hyperEdgeMax, 0.5f + 0.5f * Mathf.Sin(t * hyperEdgeSpeed)) * boost;
            cardRenderer.GetPropertyBlock(block, 2);
            block.SetColor("_BaseColor", Color.Lerp(rarityColor, hyperEdge, h));
            block.SetColor("_EmissionColor", Color.Lerp(rarityColor * k, hyperEdge * kh, h));
            cardRenderer.SetPropertyBlock(block, 2);
        }

        UpdateRing(t, h, boost);
        UpdateBolts(Time.deltaTime, h);
    }

    // Anneau en orbite : penché, il passe devant puis derrière la carte
    void UpdateRing(float t, float h, float boost)
    {
        if (ring == null) return;
        bool show = h > 0.001f && ringGrow > 0.001f;
        if (ring.gameObject.activeSelf != show) ring.gameObject.SetActive(show);
        if (!show) return;
        ring.localRotation = Quaternion.Euler(ringTilt + 6f * Mathf.Sin(t * 0.7f), 18f * Mathf.Sin(t * 0.45f), t * ringSpin);
        ring.localScale = Vector3.one * ringScale * ringGrow * (1f + 0.03f * Mathf.Sin(t * 2.2f) + charge * 0.15f);
        SetColor(ringRenderer, ringColor * boost * h * (0.8f + 0.2f * Mathf.Sin(t * 4.1f)));
    }

    // Éclairs : petits arcs électriques qui jaillissent du bord de la carte, au hasard (plus nombreux avec hyperBlend)
    void UpdateBolts(float dt, float h)
    {
        for (int i = 0; i < bolts.Length; i++)
        {
            var b = bolts[i];
            if (h <= 0.001f) { if (b.enabled) b.enabled = false; continue; }
            boltTimers[i] -= dt * (1f + charge * 4f) * h;
            if (b.enabled && boltTimers[i] < 0f) { b.enabled = false; boltTimers[i] = Random.Range(boltInterval.x, boltInterval.y); }
            else if (!b.enabled && boltTimers[i] < 0f) { MakeBolt(i, true); b.enabled = true; boltTimers[i] = boltLife; }
            else if (b.enabled && Random.value < 0.35f) MakeBolt(i, false);   // l'éclair crépite (même direction, autre forme)
        }
    }

    void MakeBolt(int id, bool newDirection)
    {
        var b = bolts[id];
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
            float jitter = p == 0 ? 0f : Random.Range(-0.35f, 0.35f) * (1f - u * 0.5f);
            Vector2 q = start + dir * (len * u) + side * jitter;
            boltPts[p] = new Vector3(q.x, q.y, 0.25f);
        }
        b.SetPositions(boltPts);
        b.widthMultiplier = Random.Range(0.06f, 0.12f) * (1f + charge);
        SetColor(b, boltColor * Random.Range(0.7f, 1.3f));
    }

    void SetColor(Renderer r, Color c)
    {
        if (block == null) block = new MaterialPropertyBlock();
        r.GetPropertyBlock(block);
        block.SetColor("_BaseColor", c);
        r.SetPropertyBlock(block);
    }
}
