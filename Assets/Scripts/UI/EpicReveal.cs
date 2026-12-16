using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Révélation « épique » des cartes Nébuleuse et Supernova dans un booster (objet OpeningScreen/EpicFX de la scène).
// Piloté par OpeningScreen : Anticipate (carte de dos) → retournement 3D → Impact → Release (la carte est rangée).
// - Nébuleuse : la carte grossit et tremble, lueur violette/rose, énergie qui converge, écran assombri ;
//   puis flash, onde de choc, nuages de nébuleuse qui explosent derrière la carte, rayons qui tournent.
// - Supernova : plus long et plus fort, fissures de lumière orange sur le dos (Card3DStudio), énorme flash,
//   3 ondes de choc, ralenti d'un instant, explosion de braises ; la couronne (SupernovaFX) s'allume à l'impact.
// Prototype : scène Assets/Scenes/TestReveal.unity (RevealFXTest). Tous les réglages sont dans l'Inspector.
public class EpicReveal : MonoBehaviour
{
    [System.Serializable]
    public class Tier
    {
        public Color color = Color.white;          // couleur principale (lueur, énergie, ondes)
        public Color color2 = Color.white;         // 2e couleur (rayons, nuages)

        [Header("Anticipation (carte de dos)")]
        public float anticipation = 1.8f;          // durée (secondes)
        public float scaleUp = 1.15f;              // la carte grossit (elle « avance »)
        public float tremble = 8f;                 // tremblement de la carte (pixels)
        public float trembleAngle = 2f;            // tremblement de la carte (degrés)
        public float shake = 1.2f;                 // tremblement de l'écran qui monte
        public float glowSize = 1500f;             // lueur derrière la carte (pixels)
        public float glowAlpha = 0.8f;
        public int implode = 60;                   // grains d'énergie qui convergent (en tout)
        public float implodeRadius = 750f;
        public float dim = 0.85f;                  // écran assombri (transparence du fond noir)
        public float vignette = 1f;                // bords de l'écran assombris
        public bool cracks;                        // fissures de lumière sur le dos (Supernova)
        public float riser = 0.6f;                 // volume du son de montée

        [Header("Impact")]
        public float flash = 0.75f;                // flash blanc (0..1)
        public float flashTime = 0.45f;
        public int shockwaves = 1;
        public float shockwaveSize = 2200f;
        public float shockwaveDelay = 0.12f;
        public float impactShake = 0.5f;
        public float hitStop = 0.05f;
        public float slowMoScale = 1f;             // ralenti (1 = aucun)
        public float slowMoTime = 0f;              // durée du ralenti (secondes réelles)
        public float bloom = 3f;
        public int sparks = 60;                    // étincelles / braises
        public float sparkSpeed = 1400f;
        public float sparkSize = 40f;
        public int clouds = 0;                     // nuages de nébuleuse
        public float cloudSize = 520f;
        public float cloudSpeed = 700f;
        public float raysAlpha = 0.8f;             // rayons qui tournent
        public float raysTime = 2.2f;              // temps pour redescendre au niveau « au repos »
        public float aura = 0.3f;                  // lueur + rayons qui restent tant que la carte est affichée
    }

    [SerializeField] Image dim;                    // OpeningScreen/Dim
    [SerializeField] Image glow;                   // lueur derrière la carte
    [SerializeField] Image raysA, raysB;           // rayons qui tournent en sens inverse
    [SerializeField] RectTransform cloudLayer;     // nuages de nébuleuse (créés à partir de cloudTemplate)
    [SerializeField] Image cloudTemplate;
    [SerializeField] float raysSpin = 22f;
    [SerializeField] float raysSize = 1900f;

    [Header("Les 2 niveaux")]
    [SerializeField] Tier nebuleuse = new Tier
    {
        color = new Color(0.95f, 0.45f, 1f), color2 = new Color(0.45f, 0.65f, 1f),
        anticipation = 1.8f, scaleUp = 1.12f, tremble = 7f, trembleAngle = 2f, shake = 1.2f,
        glowSize = 1500f, glowAlpha = 0.85f, implode = 70, dim = 0.85f, vignette = 0.8f, riser = 0.55f,
        flash = 0.7f, flashTime = 0.45f, shockwaves = 1, shockwaveSize = 2200f, impactShake = 0.5f, hitStop = 0.05f, bloom = 3f,
        sparks = 60, sparkSpeed = 1400f, sparkSize = 40f, clouds = 24, raysAlpha = 0.45f, raysTime = 2.2f, aura = 0.18f
    };
    [SerializeField] Tier supernova = new Tier
    {
        color = new Color(1f, 0.6f, 0.15f), color2 = new Color(1f, 0.3f, 0.06f),
        anticipation = 3f, scaleUp = 1.22f, tremble = 14f, trembleAngle = 3.5f, shake = 2.2f,
        glowSize = 1800f, glowAlpha = 1f, implode = 200, dim = 0.95f, vignette = 1f, cracks = true, riser = 0.85f,
        flash = 1f, flashTime = 0.45f, shockwaves = 3, shockwaveSize = 2800f, shockwaveDelay = 0.13f, impactShake = 1f, hitStop = 0f,
        slowMoScale = 0.15f, slowMoTime = 0.35f, bloom = 6f, sparks = 160, sparkSpeed = 2200f, sparkSize = 46f, clouds = 0,
        raysAlpha = 0.7f, raysTime = 2f, aura = 0.2f
    };

    class Cloud { public Image img; public Vector2 vel; public float life, maxLife, size, spin; public Color color; }
    readonly List<Cloud> clouds = new List<Cloud>();
    readonly Stack<Cloud> cloudPool = new Stack<Cloud>();

    Tier cur;
    Color tint = Color.white, tint2 = Color.white;
    float glowK, raysK, glowSizeK = 1f;
    Vector2 center;
    Coroutine fade;

    public bool Handles(Pull p) => p.card.rarity >= Rarity.Nebuleuse;
    Tier TierOf(Pull p) => p.card.rarity == Rarity.Supernova ? supernova : nebuleuse;

    // Remise à zéro (ouverture d'un nouveau booster)
    public void ResetAll()
    {
        StopAllCoroutines();
        Sfx.DuckMusic(false);
        fade = null;
        glowK = raysK = 0f;
        foreach (var c in clouds) { c.img.gameObject.SetActive(false); cloudPool.Push(c); }
        clouds.Clear();
        cloudTemplate.gameObject.SetActive(false);
        Apply();
    }

    // ---------- Anticipation : la carte (déjà en 3D, de dos) tremble, grossit et se charge ----------
    public IEnumerator Anticipate(CardView cv, Card3DStudio studio, Pull p)
    {
        if (fade != null) { StopCoroutine(fade); fade = null; }
        var t = cur = TierOf(p);
        tint = t.color; tint2 = t.color2;
        center = ((RectTransform)transform).InverseTransformPoint(cv.rt.position);
        raysK = 0f;
        Vector2 basePos = cv.rt.anchoredPosition;

        Sfx.StartRiser(t.anticipation, t.riser);
        Sfx.DuckMusic(true);   // la musique baisse jusqu'à ce que la carte soit rangée
        Tween.Fade(dim, t.dim, t.anticipation * 0.7f);
        Juice.SetVignette(t.vignette);
        float implodeAcc = 0f;
        for (float u = 0f; u < t.anticipation; u += Time.deltaTime)
        {
            float k = u / t.anticipation, e = k * k;
            cv.rt.anchoredPosition = basePos + Random.insideUnitCircle * (t.tremble * e);
            cv.rt.localEulerAngles = new Vector3(0f, 0f, Random.Range(-1f, 1f) * t.trembleAngle * e);
            float squash = k > 0.9f ? Mathf.Lerp(1f, 0.95f, (k - 0.9f) / 0.1f) : 1f;   // la carte « se ramasse » avant d'exploser
            cv.rt.localScale = Vector3.one * Mathf.Lerp(1f, t.scaleUp, 1f - (1f - k) * (1f - k)) * squash;
            glowK = Mathf.Lerp(0.15f, 1f, e);
            glowSizeK = 0.55f + 0.45f * e;
            Juice.Shake(Time.deltaTime * t.shake * e);
            if (t.cracks) studio.SetSupernovaCracks(true, Mathf.Lerp(0.05f, 1.05f, k), Mathf.Lerp(0.5f, 1f, e));
            // l'énergie arrive de plus en plus vite
            implodeAcc += t.implode * (0.4f + 1.2f * k) / t.anticipation * Time.deltaTime;
            if (implodeAcc >= 4f)
            {
                int n = (int)implodeAcc;
                implodeAcc -= n;
                Juice.Implode(cv.rt.position, Color.Lerp(tint, tint2, Random.value), n, t.implodeRadius, Mathf.Lerp(0.8f, 0.45f, k));
            }
            yield return null;
        }
        cv.rt.anchoredPosition = basePos;
        cv.rt.localEulerAngles = Vector3.zero;
    }

    // ---------- Impact (au milieu du retournement) ----------
    public void Impact(CardView cv, Pull p, Card3DStudio studio)
    {
        var t = cur = TierOf(p);
        Vector3 pos = cv.rt.position;
        if (studio != null) studio.SetSupernovaCracks(false);
        Sfx.StopRiser();
        Sfx.Reveal(p.card.rarity, p.prismatic);
        Juice.SetVignette(0f);
        Juice.Flash(new Color(1f, 1f, 1f, t.flash), t.flashTime);
        Juice.Shake(t.impactShake);
        Juice.BloomPulse(t.bloom);
        Juice.Vibrate();
        if (t.hitStop > 0f) Juice.HitStop(t.hitStop);
        if (t.slowMoTime > 0f) Juice.SlowMo(t.slowMoScale, t.slowMoTime);
        Tween.Scale(cv.rt, 1f, 0.5f, Ease.OutBack);
        for (int i = 0; i < t.shockwaves; i++)
            Juice.Ring(pos, i == 0 ? Color.white : Color.Lerp(tint, Color.white, 0.3f), t.shockwaveSize * (1f - 0.15f * i), 0.7f + 0.15f * i, i * t.shockwaveDelay);
        Juice.Burst(pos, tint, t.sparks, t.sparkSpeed, 1.2f, t.sparkSize, -500f);
        Juice.Burst(pos, Color.white, t.sparks / 4, t.sparkSpeed * 1.2f, 0.9f, t.sparkSize * 0.8f, -300f);
        for (int i = 0; i < t.clouds; i++) SpawnCloud(t);
        glowK = 1.6f;
        raysK = t.raysAlpha;
        fade = StartCoroutine(Settle(t));
    }

    // Les rayons et la lueur redescendent au niveau « au repos » (l'aura reste tant que la carte est là)
    IEnumerator Settle(Tier t)
    {
        for (float u = 0f; u < t.raysTime; u += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, u / t.raysTime);
            raysK = Mathf.Lerp(t.raysAlpha, t.aura, k);
            glowK = Mathf.Lerp(1.6f, t.aura, Mathf.Min(1f, u / 0.8f));
            glowSizeK = 1f;
            yield return null;
        }
        raysK = glowK = t.aura;
        fade = null;
    }

    // La carte est rangée : tout s'efface
    public void Release()
    {
        Sfx.DuckMusic(false);
        if (fade != null) StopCoroutine(fade);
        fade = StartCoroutine(FadeOut());
    }

    IEnumerator FadeOut()
    {
        float g = glowK, r = raysK;
        for (float u = 0f; u < 1f; u += Time.deltaTime / 0.3f)
        {
            glowK = g * (1f - u);
            raysK = r * (1f - u);
            yield return null;
        }
        glowK = raysK = 0f;
        fade = null;
    }

    // Hyper Supernova : les rayons et la lueur passent au bleu pendant la transformation
    public void SetTint(Color c)
    {
        tint = c;
        tint2 = Color.Lerp(c, Color.white, 0.3f);
    }

    void SpawnCloud(Tier t)
    {
        var c = cloudPool.Count > 0 ? cloudPool.Pop() : new Cloud { img = Instantiate(cloudTemplate, cloudLayer, false) };
        Vector2 d = Random.insideUnitCircle.normalized;
        c.img.rectTransform.anchoredPosition = center + d * Random.Range(20f, 160f);
        c.vel = d * t.cloudSpeed * Random.Range(0.4f, 1f);
        c.maxLife = c.life = Random.Range(2.2f, 3.4f);
        c.size = t.cloudSize * Random.Range(0.6f, 1.3f);
        c.spin = Random.Range(-25f, 25f);
        c.img.rectTransform.localEulerAngles = new Vector3(0f, 0f, Random.Range(0f, 360f));
        c.color = Color.Lerp(t.color, t.color2, Random.value);
        c.img.color = c.color;
        c.img.rectTransform.sizeDelta = Vector2.one * c.size;
        c.img.canvasRenderer.SetAlpha(0f);
        c.img.gameObject.SetActive(true);
        clouds.Add(c);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        // Nuages : partent vite, ralentissent, grossissent puis s'effacent
        for (int i = clouds.Count - 1; i >= 0; i--)
        {
            var c = clouds[i];
            c.life -= dt;
            if (c.life <= 0f) { c.img.gameObject.SetActive(false); clouds.RemoveAt(i); cloudPool.Push(c); continue; }
            float k = 1f - c.life / c.maxLife;
            c.vel *= Mathf.Exp(-2.2f * dt);
            var rt = c.img.rectTransform;
            rt.anchoredPosition += c.vel * dt;
            rt.localEulerAngles += new Vector3(0f, 0f, c.spin * dt);
            rt.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.6f, Mathf.Sqrt(k));
            float a = k < 0.08f ? k / 0.08f : Mathf.Lerp(1f, 0f, (k - 0.08f) / 0.92f);
            c.img.canvasRenderer.SetAlpha(a);
        }
        Apply();
    }

    void Apply()
    {
        float t = Time.unscaledTime;
        bool showGlow = glowK > 0.001f && cur != null;
        if (glow.gameObject.activeSelf != showGlow) glow.gameObject.SetActive(showGlow);
        if (showGlow)
        {
            glow.rectTransform.anchoredPosition = center;
            glow.rectTransform.localScale = Vector3.one * (cur.glowSize * glowSizeK / glow.rectTransform.sizeDelta.x);
            if (glow.color != tint) glow.color = tint;
            glow.canvasRenderer.SetAlpha(Mathf.Min(1f, cur.glowAlpha * glowK) * (0.9f + 0.1f * Mathf.Sin(t * 3f)));
        }
        bool showRays = raysK > 0.001f;
        if (raysA.gameObject.activeSelf != showRays) { raysA.gameObject.SetActive(showRays); raysB.gameObject.SetActive(showRays); }
        if (showRays)
        {
            float b = 1f + 0.05f * Mathf.Sin(t * 1.4f);
            raysA.rectTransform.anchoredPosition = raysB.rectTransform.anchoredPosition = center;
            raysA.rectTransform.localRotation = Quaternion.Euler(0f, 0f, t * raysSpin);
            raysB.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -t * raysSpin * 0.7f + 20f);
            raysA.rectTransform.localScale = Vector3.one * (raysSize * b / raysA.rectTransform.sizeDelta.x);
            raysB.rectTransform.localScale = Vector3.one * (raysSize * 0.85f / b / raysB.rectTransform.sizeDelta.x);
            if (raysA.color != tint) raysA.color = tint;     // (seulement quand la couleur change : .color reconstruit l'image)
            if (raysB.color != tint2) raysB.color = tint2;
            raysA.canvasRenderer.SetAlpha(raysK * (0.8f + 0.2f * Mathf.Sin(t * 2.3f)));
            raysB.canvasRenderer.SetAlpha(raysK * (0.8f + 0.2f * Mathf.Sin(t * 1.7f + 1f)));
        }
    }
}
