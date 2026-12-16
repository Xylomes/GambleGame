using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// TEST « révélation épique » (scène Assets/Scenes/TestReveal.unity, pas encore dans le jeu).
// Joue une révélation complète : carte de dos → anticipation → retournement → impact,
// avec 3 niveaux : simple (Poussière, Lunaire, Stellaire), Nébuleuse, Supernova.
// Touches : R = rejouer la révélation de la carte affichée ;
//           1 à 5 = carte au hasard de cette rareté (1 = Poussière … 5 = Supernova) puis révélation.
//           (Card3DTest : glisser = tourner, Espace / clic = retourner, N / P = carte suivante / précédente.)
// Tous les réglages sont dans l'Inspector : un bloc par niveau (simple, nebuleuse, supernova).
public class RevealFXTest : MonoBehaviour
{
    [System.Serializable]
    public class Tier
    {
        [Tooltip("Texte affiché à l'impact (vide = aucun)")]
        public string title = "";
        [Tooltip("Couleurs prises dans la rareté de la carte (sinon : color / color2)")]
        public bool useRarityColor;
        [ColorUsage(false, true)] public Color color = Color.white;
        [ColorUsage(false, true)] public Color color2 = Color.white;

        [Header("Anticipation (carte de dos)")]
        public float anticipation = 0.3f;     // durée (secondes)
        public float lift = 0f;               // la carte avance vers la caméra
        public float tremble = 0f;            // tremblement de la carte (unités)
        public float trembleAngle = 0f;       // tremblement de la carte (degrés)
        public float cameraShake = 0f;        // tremblement de la caméra à la fin de l'anticipation
        public float glowSize = 0f;           // lueur derrière la carte (0 = aucune)
        public float glowIntensity = 0f;
        public float convergeRate = 0f;       // énergie qui converge vers la carte (particules / s à la fin)
        public float darken = 0f;             // écran assombri (0..1)
        public float lightsDim = 0f;          // les lumières de la scène baissent (0..1)
        public float vignette = 0f;           // vignette en plus (0..1)
        public bool cracks;                   // fissures de lumière sur le dos
        public float riser = 0f;              // volume du son de montée (0 = aucun)

        [Header("Impact (retournement)")]
        public float flash = 0f;              // flash blanc (0..1)
        public float flashTime = 0.4f;
        public int shockwaves = 0;
        public float shockwaveSize = 20f;
        public float shockwaveTime = 0.8f;
        public float shockwaveDelay = 0.12f;  // écart entre deux ondes
        public float impactShake = 0.1f;
        public float fovPunch = 0f;           // la caméra zoome d'un coup puis revient (degrés)
        public float slowMoScale = 1f;        // ralenti (1 = aucun)
        public float slowMoTime = 0f;         // durée du ralenti (secondes réelles)
        public int sparks = 20;               // étincelles / braises
        public float sparkSpeed = 6f;
        public int clouds = 0;                // nuages de nébuleuse
        public float raysIntensity = 0f;      // rayons de lumière qui tournent
        public float raysTime = 2f;           // temps pour redescendre au niveau « au repos »
        public float aura = 0f;               // lueur + rayons qui restent tant que la carte est affichée
        public bool supernovaFX;              // allume SupernovaFX (couronne, braises, bordure…) à l'impact
    }

    [Header("Scène")]
    [SerializeField] Card3DTest cardTest;
    [SerializeField] SupernovaFX supernovaFX;
    [SerializeField] Transform card;                  // le modèle 3D (Card3DTest le replace à chaque image)
    [SerializeField] Camera cam;
    [SerializeField] Light[] sceneLights;
    [SerializeField] Volume postFX;

    [Header("Objets d'effets (RevealFX (TEST))")]
    [SerializeField] Renderer glow;                   // lueur derrière la carte
    [SerializeField] Renderer raysA, raysB;           // rayons qui tournent (sens inverse)
    [SerializeField] Renderer[] shockwaves;           // anneaux qui s'agrandissent
    [SerializeField] ParticleSystem converge;         // énergie qui converge
    [SerializeField] ParticleSystem clouds;           // nuages de nébuleuse
    [SerializeField] ParticleSystem sparks;           // étincelles / braises (passent devant et derrière la carte)
    [SerializeField] RawImage backCracks;             // Card (Back)/Flipper/Back/HyperCracks (fissures, shader HyperCracks)
    [SerializeField] float raysSpin = 25f;
    [SerializeField] float raysScale = 16f;
    [SerializeField] float cloudBrightness = 0.6f;   // trop fort = les nuages s'additionnent jusqu'au blanc

    [Header("Écran")]
    [SerializeField] Image flash;
    [SerializeField] Image darken;
    [SerializeField] Text revealText;
    [SerializeField] Text infoText;

    [Header("Les 3 niveaux")]
    [SerializeField] Tier simple = new Tier { useRarityColor = true, anticipation = 0.35f, tremble = 0.01f, glowSize = 7f, glowIntensity = 0.5f, impactShake = 0.08f, sparks = 25, sparkSpeed = 5f };
    [SerializeField] Tier nebuleuse = new Tier
    {
        title = "NÉBULEUSE !", color = new Color(1.6f, 0.45f, 2.2f), color2 = new Color(0.5f, 0.8f, 2.4f),
        anticipation = 1.8f, lift = 1.2f, tremble = 0.06f, trembleAngle = 2.5f, cameraShake = 0.08f,
        glowSize = 13f, glowIntensity = 1.6f, convergeRate = 120f, darken = 0.25f, lightsDim = 0.4f, vignette = 0.2f, riser = 0.5f,
        flash = 0.75f, flashTime = 0.45f, shockwaves = 1, shockwaveSize = 22f, shockwaveTime = 0.9f, impactShake = 0.45f, fovPunch = 4f,
        sparks = 80, sparkSpeed = 9f, clouds = 30, raysIntensity = 0.9f, raysTime = 2.5f, aura = 0.3f
    };
    [SerializeField] Tier supernova = new Tier
    {
        title = "SUPERNOVA !", color = new Color(2.6f, 1.1f, 0.25f), color2 = new Color(2.6f, 0.35f, 0.08f),
        anticipation = 3f, lift = 2f, tremble = 0.12f, trembleAngle = 4f, cameraShake = 0.2f,
        glowSize = 14f, glowIntensity = 1.3f, convergeRate = 320f, darken = 0.6f, lightsDim = 0.75f, vignette = 0.4f, cracks = true, riser = 0.8f,
        flash = 1f, flashTime = 0.6f, shockwaves = 3, shockwaveSize = 30f, shockwaveTime = 1.1f, shockwaveDelay = 0.14f, impactShake = 0.9f, fovPunch = 8f,
        slowMoScale = 0.12f, slowMoTime = 0.35f, sparks = 320, sparkSpeed = 14f, clouds = 0, raysIntensity = 1.2f, raysTime = 2f, aura = 0f, supernovaFX = true
    };
    [ColorUsage(false, true)] [SerializeField] Color cracksColor = new Color(3f, 1.2f, 0.2f);

    [Header("Captures d'écran (test)")]
    [Tooltip("Instants (secondes après la touche) où une capture est enregistrée dans Temp/Screenshots (vide = aucune)")]
    [SerializeField] float[] captureTimes = new float[0];

    // État animé (lu dans LateUpdate)
    float shake, lift, trembleK, glowK, raysK, darkK, squash = 1f, fovK;
    Tier cur;
    Color colA = Color.white, colB = Color.white;
    bool busy;
    Vector3 camBase;
    float baseFov;
    float[] lightBase;
    Vignette vignette;
    float vignetteBase;
    Material cracksMat;
    MaterialPropertyBlock block;
    Vector3 cardBaseScale;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        // Lueur, rayons, ondes et nuages derrière la carte (dessinés avant elle, comme SupernovaFX)
        foreach (var r in new[] { glow, raysA, raysB }) r.material.renderQueue = 1990;
        foreach (var r in shockwaves) { r.material.renderQueue = 1990; r.gameObject.SetActive(false); }
        clouds.GetComponent<ParticleSystemRenderer>().material.renderQueue = 1990;
        camBase = cam.transform.localPosition;
        baseFov = cam.fieldOfView;
        lightBase = new float[sceneLights.Length];
        for (int i = 0; i < sceneLights.Length; i++) lightBase[i] = sceneLights[i].intensity;
        if (postFX != null && postFX.profile.TryGet(out vignette)) vignetteBase = vignette.intensity.value;   // .profile = copie (l'asset ne change pas)
        cracksMat = new Material(backCracks.material);   // copie : l'asset HyperCracks.mat ne change pas
        backCracks.material = cracksMat;
        cardBaseScale = card.localScale;
    }

    void OnEnable() { cardTest.CardChanged += OnCardChanged; }
    void OnDisable() { cardTest.CardChanged -= OnCardChanged; Time.timeScale = 1f; }

    void Start()
    {
        SetAlpha(flash, 0f);
        SetAlpha(darken, 0f);
        revealText.gameObject.SetActive(false);
        OnCardChanged();
    }

    void OnCardChanged()
    {
        if (busy) return;
        cur = TierOf(cardTest.Current);
        SetColors(cur, cardTest.Current);
        raysK = glowK = cur.aura;   // l'aura de la carte affichée
        UpdateInfo();
    }

    Tier TierOf(CardDef c) => c.rarity == Rarity.Supernova ? supernova : c.rarity == Rarity.Nebuleuse ? nebuleuse : simple;

    void SetColors(Tier t, CardDef c)
    {
        if (t.useRarityColor) { colA = RarityInfo.GetColor(c.rarity) * 1.3f; colB = Color.Lerp(colA, Color.white, 0.4f); }
        else { colA = t.color; colB = t.color2; }
    }

    void UpdateInfo()
    {
        var c = cardTest.Current;
        if (infoText != null && c != null)
            infoText.text = c.name + "  ·  " + RarityInfo.Name(c.rarity).ToUpper() +
                            "\nR = révélation   1 à 5 = rareté (1 Poussière … 5 Supernova)\nN / P = carte   glisser = tourner   Espace = retourner";
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && !busy)
        {
            if (kb.rKey.wasPressedThisFrame) StartCoroutine(Reveal(cardTest.Current));
            Rarity? r = null;
            if (kb.digit1Key.wasPressedThisFrame) r = Rarity.Poussiere;
            if (kb.digit2Key.wasPressedThisFrame) r = Rarity.Lunaire;
            if (kb.digit3Key.wasPressedThisFrame) r = Rarity.Stellaire;
            if (kb.digit4Key.wasPressedThisFrame) r = Rarity.Nebuleuse;
            if (kb.digit5Key.wasPressedThisFrame) r = Rarity.Supernova;
            if (r != null) PlayRarity(r.Value);
        }
    }

    // Carte au hasard de cette rareté, puis révélation
    public void PlayRarity(Rarity r)
    {
        if (busy) return;
        var list = CardDatabase.All.FindAll(c => c.rarity == r);
        StartCoroutine(Reveal(list[Random.Range(0, list.Count)]));
    }

    void LateUpdate()
    {
        float t = Time.unscaledTime;
        float dt = Time.unscaledDeltaTime;

        // Caméra : tremblement + petit zoom de l'impact
        Vector2 s = Random.insideUnitCircle * shake;
        cam.transform.localPosition = camBase + new Vector3(s.x, s.y, 0f);
        cam.fieldOfView = baseFov - fovK;
        if (!busy || fovK > 0f) fovK = Mathf.MoveTowards(fovK, 0f, dt * 12f);

        // Carte : avance vers la caméra, tremble, s'écrase un peu juste avant le retournement
        // (Card3DTest vient de la placer dans son Update : on ajoute par-dessus)
        if (cur != null)
        {
            Vector3 jitter = Random.insideUnitSphere * cur.tremble * trembleK;
            card.localPosition += new Vector3(jitter.x, jitter.y + lift * 0.25f, -lift);
            Vector3 rj = Random.insideUnitSphere * cur.trembleAngle * trembleK;
            card.localRotation = card.localRotation * Quaternion.Euler(rj.x, rj.y, rj.z);
        }
        card.localScale = cardBaseScale * squash;

        // Lueur derrière la carte (suit la carte quand elle avance)
        float gs = cur != null ? cur.glowSize : 0f;
        glow.gameObject.SetActive(glowK > 0.001f && gs > 0f);
        if (glow.gameObject.activeSelf)
        {
            glow.transform.localPosition = new Vector3(0f, lift * 0.25f, 1.3f - lift);
            glow.transform.localScale = Vector3.one * gs * (0.55f + 0.45f * glowK) * (1f + 0.04f * Mathf.Sin(t * 9f) * trembleK);
            SetColor(glow, colA * (cur.glowIntensity * glowK * (0.9f + 0.1f * Mathf.Sin(t * 3f))));
        }

        // Rayons qui tournent en sens inverse
        bool showRays = raysK > 0.001f;
        raysA.gameObject.SetActive(showRays);
        raysB.gameObject.SetActive(showRays);
        if (showRays)
        {
            raysA.transform.localRotation = Quaternion.Euler(0f, 0f, t * raysSpin);
            raysB.transform.localRotation = Quaternion.Euler(0f, 0f, -t * raysSpin * 0.7f + 20f);
            float b = 1f + 0.05f * Mathf.Sin(t * 1.4f);
            raysA.transform.localScale = Vector3.one * raysScale * b * (0.7f + 0.3f * Mathf.Min(1f, raysK));
            raysB.transform.localScale = Vector3.one * raysScale * 0.85f / b * (0.7f + 0.3f * Mathf.Min(1f, raysK));
            SetColor(raysA, colA * raysK * (0.8f + 0.2f * Mathf.Sin(t * 2.3f)));
            SetColor(raysB, colB * raysK * (0.8f + 0.2f * Mathf.Sin(t * 1.7f + 1f)));
        }

        // Écran assombri, lumières qui baissent, vignette
        SetAlpha(darken, darkK * (cur != null ? cur.darken : 0f));
        float dim = 1f - darkK * (cur != null ? cur.lightsDim : 0f);
        for (int i = 0; i < sceneLights.Length; i++) sceneLights[i].intensity = lightBase[i] * dim;
        if (vignette != null) vignette.intensity.value = vignetteBase + darkK * (cur != null ? cur.vignette : 0f);

        if (!busy) shake = Mathf.MoveTowards(shake, 0f, dt * 1.5f);
    }

    // ---------- RÉVÉLATION ----------
    IEnumerator Reveal(CardDef c)
    {
        busy = true;
        Time.timeScale = 1f;
        revealText.gameObject.SetActive(false);
        if (captureTimes != null && captureTimes.Length > 0) StartCoroutine(Captures(c.rarity.ToString()));

        // 1. carte de dos, effets éteints
        supernovaFX.SetCard(null, false);
        raysK = 0f; glowK = 0f;
        if (cardTest.FaceUp) { cardTest.Flip(); yield return Wait(0.6f); }
        cardTest.ShowCard(c);              // la face cachée change, le dos reste le même
        supernovaFX.SetCard(null, false);  // (ShowCard l'avait rallumé si c'est une Supernova)
        var t = cur = TierOf(c);
        SetColors(t, c);
        UpdateInfo();
        yield return Wait(0.35f);

        // 2. anticipation
        if (t.riser > 0f) Sfx.StartRiser(t.anticipation, t.riser);
        if (t.cracks) backCracks.gameObject.SetActive(true);
        float emitAcc = 0f;
        for (float u = 0f; u < t.anticipation; u += Time.unscaledDeltaTime)
        {
            float k = u / t.anticipation;
            float e = k * k;
            lift = t.lift * (1f - (1f - k) * (1f - k) * (1f - k));
            trembleK = e;
            glowK = Mathf.Lerp(0.15f, 1f, e);
            darkK = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, k * 1.5f));
            shake = t.cameraShake * e;
            squash = k > 0.88f ? Mathf.Lerp(1f, 0.93f, (k - 0.88f) / 0.12f) : 1f;   // la carte « se ramasse » avant d'exploser
            emitAcc += t.convergeRate * (0.25f + 0.75f * k) * Time.unscaledDeltaTime;
            while (emitAcc >= 1f) { emitAcc -= 1f; EmitConverge(k); }
            if (t.cracks) SetCracks(Mathf.Lerp(0.05f, 1f, k), Mathf.Lerp(0.5f, 1.8f, e));
            yield return null;
        }

        // 3. IMPACT
        if (t.supernovaFX) supernovaFX.SetCard(c, false);   // couronne, braises, bordure solaire, lumière qui tourne
        cardTest.Flip();
        Sfx.StopRiser();
        Sfx.Reveal(c.rarity, false);
        backCracks.gameObject.SetActive(false);
        squash = 1f;
        trembleK = 0f;
        shake = t.impactShake;
        fovK = t.fovPunch;
        raysK = t.raysIntensity;
        glowK = 1.6f;
        EmitSparks(t.sparks, t.sparkSpeed);
        EmitClouds(t.clouds);
        for (int i = 0; i < t.shockwaves && i < shockwaves.Length; i++) StartCoroutine(Shockwave(shockwaves[i], i * t.shockwaveDelay, t));
        if (!string.IsNullOrEmpty(t.title)) StartCoroutine(PopText(t.title, colA));
        if (t.slowMoTime > 0f) StartCoroutine(SlowMo(t.slowMoScale, t.slowMoTime));

        // 4. retour au calme : flash qui s'efface, la carte revient en place, l'écran se rallume
        float liftFrom = lift;
        float settle = Mathf.Max(t.flashTime, 0.7f);
        for (float u = 0f; u < settle; u += Time.unscaledDeltaTime)
        {
            float k = u / settle;
            float fl = Mathf.Clamp01(1f - u / Mathf.Max(0.01f, t.flashTime));
            SetAlpha(flash, t.flash * fl * fl);   // s'efface vite au début : on voit les ondes de choc
            lift = liftFrom * (1f - Ease.OutBack(Mathf.Min(1f, k * 1.3f)));
            darkK = 1f - k;
            shake = Mathf.MoveTowards(shake, 0f, Time.unscaledDeltaTime * t.impactShake * 1.2f);
            glowK = Mathf.Lerp(1.6f, t.aura, k);
            yield return null;
        }
        SetAlpha(flash, 0f);
        lift = 0f; darkK = 0f;
        busy = false;   // le tremblement redescend tout seul

        // les rayons redescendent au niveau « au repos »
        for (float u = 0f; u < t.raysTime && !busy; u += Time.unscaledDeltaTime)
        {
            raysK = Mathf.Lerp(t.raysIntensity, t.aura, Mathf.SmoothStep(0f, 1f, u / t.raysTime));
            glowK = t.aura;
            yield return null;
        }
        if (!busy) { raysK = t.aura; glowK = t.aura; }
    }

    IEnumerator Captures(string label)
    {
        System.IO.Directory.CreateDirectory("Temp/Screenshots");
        float start = Time.unscaledTime;
        for (int i = 0; i < captureTimes.Length; i++)
        {
            while (Time.unscaledTime - start < captureTimes[i]) yield return null;
            ScreenCapture.CaptureScreenshot("Temp/Screenshots/reveal_" + label + "_" + i + ".png");
        }
    }

    IEnumerator Wait(float s) { for (float u = 0f; u < s; u += Time.unscaledDeltaTime) yield return null; }

    // Ralenti d'un instant, puis la vitesse revient en douceur
    IEnumerator SlowMo(float scale, float time)
    {
        Time.timeScale = scale;
        yield return Wait(time);
        for (float u = 0f; u < 0.25f; u += Time.unscaledDeltaTime)
        {
            Time.timeScale = Mathf.Lerp(scale, 1f, u / 0.25f);
            yield return null;
        }
        Time.timeScale = 1f;
    }

    // Onde de choc : anneau qui grandit vite en s'effaçant
    IEnumerator Shockwave(Renderer r, float delay, Tier t)
    {
        yield return Wait(delay);
        r.gameObject.SetActive(true);
        Color c = Color.Lerp(colA, Color.white, 0.35f) * 2f;
        for (float u = 0f; u < 1f; u += Time.unscaledDeltaTime / t.shockwaveTime)
        {
            float e = 1f - (1f - u) * (1f - u) * (1f - u);
            r.transform.localScale = Vector3.one * Mathf.Lerp(3f, t.shockwaveSize, e);
            SetColor(r, c * (1f - u) * (1f - u));
            yield return null;
        }
        r.gameObject.SetActive(false);
    }

    // Énergie qui converge : grains lancés depuis un grand cercle vers le centre de la carte
    void EmitConverge(float k)
    {
        float a = Random.Range(0f, Mathf.PI * 2f);
        float radius = Random.Range(6f, 9f);
        Vector3 target = new Vector3(0f, lift * 0.25f, -lift + 0.2f);
        Vector3 from = target + new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, Random.Range(-1.5f, 2f));
        float life = Mathf.Lerp(0.9f, 0.5f, k) * Random.Range(0.8f, 1.2f);
        var p = new ParticleSystem.EmitParams
        {
            position = from,
            velocity = (target - from) / life,
            startLifetime = life,
            startSize = Random.Range(0.06f, 0.16f) * (1f + k),
            startColor = Color.Lerp(colA, colB, Random.value) * Random.Range(0.8f, 1.4f),
            applyShapeToPosition = false
        };
        converge.Emit(p, 1);
    }

    // Explosion d'étincelles / braises dans toutes les directions (surtout dans le plan de la carte)
    void EmitSparks(int count, float speed)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 d = Random.insideUnitCircle.normalized;
            Vector3 dir = new Vector3(d.x, d.y, Random.Range(-0.6f, 0.4f)).normalized;
            float v = speed * Random.Range(0.35f, 1f);
            var p = new ParticleSystem.EmitParams
            {
                position = new Vector3(d.x * 2.3f, d.y * 3.2f, 0f) * Random.Range(0.3f, 1f),
                velocity = dir * v,
                startLifetime = Random.Range(0.7f, 1.6f),
                startSize = Random.Range(0.05f, 0.2f),
                startColor = Random.value < 0.3f ? Color.white * 2f : Color.Lerp(colA, colB, Random.value),
                applyShapeToPosition = false
            };
            sparks.Emit(p, 1);
        }
    }

    // Nuages de nébuleuse colorés qui explosent derrière la carte puis s'étalent doucement
    void EmitClouds(int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 d = Random.insideUnitCircle.normalized;
            var p = new ParticleSystem.EmitParams
            {
                position = new Vector3(d.x, d.y, 0f) * Random.Range(0.2f, 1.5f) + new Vector3(0f, 0f, 1.5f),
                velocity = new Vector3(d.x, d.y, 0f) * Random.Range(2.5f, 7f),
                startLifetime = Random.Range(2.2f, 3.4f),
                startSize = Random.Range(3f, 6.5f),
                rotation = Random.Range(0f, 360f),
                angularVelocity = Random.Range(-25f, 25f),
                startColor = Color.Lerp(colA, colB, Random.value) * cloudBrightness,
                applyShapeToPosition = false
            };
            clouds.Emit(p, 1);
        }
    }

    void SetCracks(float progress, float light)
    {
        foreach (var m in new[] { cracksMat, backCracks.materialForRendering })   // (le Mask du dos en fait une copie)
        {
            if (m == null) continue;
            m.SetColor("_Color", cracksColor);
            m.SetFloat("_Progress", progress);
        }
        backCracks.canvasRenderer.SetAlpha(light);
    }

    // Texte qui arrive en grossissant, reste, puis s'efface
    IEnumerator PopText(string text, Color c)
    {
        revealText.text = text;
        revealText.color = Color.Lerp(new Color(Mathf.Min(1f, c.r), Mathf.Min(1f, c.g), Mathf.Min(1f, c.b)), Color.white, 0.35f);
        revealText.gameObject.SetActive(true);
        var rt = revealText.rectTransform;
        for (float u = 0f; u < 1f; u += Time.unscaledDeltaTime / 0.45f)
        {
            rt.localScale = Vector3.one * Mathf.LerpUnclamped(2.4f, 1f, Ease.OutBack(u));
            revealText.canvasRenderer.SetAlpha(Mathf.Clamp01(u * 3f));
            yield return null;
        }
        rt.localScale = Vector3.one;
        yield return Wait(1.6f);
        for (float u = 0f; u < 1f; u += Time.unscaledDeltaTime / 0.5f)
        {
            revealText.canvasRenderer.SetAlpha(1f - u);
            yield return null;
        }
        revealText.gameObject.SetActive(false);
    }

    void SetColor(Renderer r, Color c)
    {
        r.GetPropertyBlock(block);
        block.SetColor("_BaseColor", c);
        r.SetPropertyBlock(block);
    }

    static void SetAlpha(Graphic g, float a) { if (g != null) g.canvasRenderer.SetAlpha(a); }
}
