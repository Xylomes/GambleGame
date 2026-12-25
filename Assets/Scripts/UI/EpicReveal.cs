using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Révélation « Suspense » des cartes les plus rares dans un booster (objet OpeningScreen/EpicFX de la scène).
// Piloté par OpeningScreen : Suspense (carte de dos) → retournement 3D → Impact → Release (la carte est rangée).
// - Suspense : la couleur monte cran par cran, de Poussière à la rareté de la carte ; une étoile s'allume à chaque cran.
//   Tout est pareil jusqu'au dernier cran, pour ne pas deviner où ça s'arrête.
//   Hyper Supernova : on croit que c'est fini à 5 étoiles, la lumière gagne le dos, puis la 6e étoile (bleue) arrive.
// - Impact Nébuleuse : flash, onde de choc, nuages qui explosent derrière la carte, rayons qui tournent.
// - Impact Supernova : énorme flash, 3 ondes de choc, ralenti d'un instant, braises ; la couronne (SupernovaFX) s'allume.
// Prototype : scène Assets/Scenes/TestReveal.unity (RevealFXTest). Tous les réglages sont dans l'Inspector.
public class EpicReveal : MonoBehaviour
{
    [System.Serializable]
    public class Tier
    {
        public Color color = Color.white;          // couleur principale (lueur, énergie, ondes)
        public Color color2 = Color.white;         // 2e couleur (rayons, nuages)

        public float glowSize = 1500f;             // lueur derrière la carte (pixels)
        public float glowAlpha = 0.8f;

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
    [SerializeField] Sprite waveSprite;            // onde de choc de l'impact : trait fin (vide = anneau épais de Juice)
    [SerializeField] RectTransform cloudLayer;     // nuages de nébuleuse (créés à partir de cloudTemplate)
    [SerializeField] Image cloudTemplate;
    [SerializeField] float raysSpin = 22f;
    [SerializeField] float raysSize = 1900f;

    [Header("Suspense")]
    [Tooltip("À partir de quelle rareté on a le suspense (en dessous : révélation rapide)")]
    [SerializeField] Rarity suspenseFrom = Rarity.Nebuleuse;
    [SerializeField] Image frame;                  // contour lumineux, posé derrière la carte
    [SerializeField] RectTransform starRow;        // les étoiles au-dessus de la carte (la 6e : Hyper)
    [SerializeField] Image[] stars = new Image[6];
    [SerializeField] Color starOff = new Color(0.17f, 0.18f, 0.23f);
    [SerializeField] float firstStep = 0.35f, stepTime = 0.33f, stepSlowdown = 0.11f;   // chaque cran est un peu plus long que le précédent
    [SerializeField] float hyperDoubt = 1.1f;      // Hyper : on croit que c'est fini, la lumière gagne la carte
    [SerializeField] float dimAmount = 0.85f;      // écran assombri

    [Header("L'explosion, selon la rareté")]
    [SerializeField] Tier nebuleuse = new Tier
    {
        color = new Color(0.95f, 0.45f, 1f), color2 = new Color(0.45f, 0.65f, 1f),
        glowSize = 1500f, glowAlpha = 0.85f,
        flash = 0.7f, flashTime = 0.45f, shockwaves = 1, shockwaveSize = 2200f, impactShake = 0.5f, hitStop = 0.05f, bloom = 3f,
        sparks = 60, sparkSpeed = 1400f, sparkSize = 40f, clouds = 24, raysAlpha = 0.45f, raysTime = 2.2f, aura = 0.18f
    };
    [SerializeField] Tier supernova = new Tier
    {
        color = new Color(1f, 0.6f, 0.15f), color2 = new Color(1f, 0.3f, 0.06f),
        glowSize = 1800f, glowAlpha = 1f,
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

    public bool Handles(Pull p) => p.card.rarity >= suspenseFrom;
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
        HideSuspense();
        Apply();
    }

    // ---------- Suspense : la carte (déjà en 3D, de dos) change de couleur cran par cran ----------
    public IEnumerator Suspense(CardView cv, Card3DStudio studio, Pull p)
    {
        if (fade != null) { StopCoroutine(fade); fade = null; }
        cur = nebuleuse;   // même lueur pour toutes : la rareté ne se devine pas
        center = ((RectTransform)transform).InverseTransformPoint(cv.rt.position);
        raysK = glowK = 0f;
        hurry = false;
        Vector2 basePos = cv.rt.anchoredPosition;
        int last = p.hyper ? 5 : (int)p.card.rarity;

        for (int i = 0; i < stars.Length; i++)
        {
            stars[i].gameObject.SetActive(i < 5);
            stars[i].color = starOff;
            stars[i].rectTransform.localScale = Vector3.one * 0.8f;
        }
        starRow.anchoredPosition = new Vector2(center.x, starRow.anchoredPosition.y);
        starRow.gameObject.SetActive(true);
        frame.transform.SetParent(cv.transform, false);   // suit la carte ; premier enfant = derrière elle
        frame.transform.SetAsFirstSibling();

        Sfx.DuckMusic(true);   // la musique baisse jusqu'à ce que la carte soit rangée
        Tween.Fade(dim, dimAmount, 0.6f);
        Juice.SetVignette(0.8f);
        yield return Tremble(cv, basePos, firstStep, 0f);
        for (int i = 0; i <= last; i++)
        {
            if (i == 5) yield return Doubt(cv, basePos, studio);
            Step(cv, i);
            yield return Tremble(cv, basePos, i == last ? stepTime : stepTime + stepSlowdown * i, i * 1.6f);
        }
        cv.rt.anchoredPosition = basePos;
        studio.SetSupernovaBack(false);
        frame.gameObject.SetActive(false);   // sinon on le voit quand la carte tourne
    }

    bool hurry;
    public void Hurry() => hurry = true;   // l'écran est touché : la suite du suspense passe d'un coup

    // Un cran : couleur suivante, une étoile de plus
    void Step(CardView cv, int i)
    {
        tint = i == 5 ? RarityInfo.HyperColor : RarityInfo.GetColor((Rarity)i);
        glowK = 0.35f + 0.12f * i;
        glowSizeK = 0.6f + 0.08f * i;
        frame.gameObject.SetActive(true);
        frame.color = tint;
        if (i == 5)
        {
            stars[5].gameObject.SetActive(true);
            float gap = stars[5].rectTransform.anchoredPosition.x - stars[4].rectTransform.anchoredPosition.x;
            Tween.Move(starRow, starRow.anchoredPosition + new Vector2(-gap / 2f, 0f), 0.2f);   // la rangée reste centrée
        }
        for (int s = 0; s <= i; s++) stars[s].color = tint;
        if (hurry) { stars[i].rectTransform.localScale = Vector3.one; return; }
        stars[i].rectTransform.localScale = Vector3.one * 2.6f;
        Tween.Scale(stars[i].rectTransform, 1f, 0.35f, Ease.OutCubic);
        Tween.Punch(cv.rt, 0.05f + 0.02f * i, 0.3f);
        Juice.Ring(cv.rt.position, tint, 900f + 150f * i, 0.5f);
        Juice.Shake(0.05f * i);
        Sfx.Step(i);
    }

    // Attente entre deux crans ; la carte tremble de plus en plus
    IEnumerator Tremble(CardView cv, Vector2 basePos, float time, float force)
    {
        for (float u = 0f; u < time && !hurry; u += Time.deltaTime)
        {
            cv.rt.anchoredPosition = basePos + Random.insideUnitCircle * force;
            yield return null;
        }
    }

    // Hyper : plus rien ne bouge... puis une étoile s'allume au centre du dos et gagne toute la carte
    IEnumerator Doubt(CardView cv, Vector2 basePos, Card3DStudio studio)
    {
        for (float u = 0f; u < hyperDoubt && !hurry; u += Time.deltaTime)
        {
            float k = Mathf.Clamp01((u / hyperDoubt - 0.3f) / 0.7f);
            if (k > 0f)
            {
                studio.SetSupernovaBack(true, k * 1.05f, 0.5f + 0.5f * k);
                Juice.Shake(Time.deltaTime * 2.5f * k);
            }
            cv.rt.anchoredPosition = basePos + Random.insideUnitCircle * (14f * k * k);
            yield return null;
        }
    }

    void HideSuspense()
    {
        starRow.gameObject.SetActive(false);
        frame.gameObject.SetActive(false);
        frame.transform.SetParent(transform, false);   // ne pas la laisser sur une carte qui va être détruite
    }

    // ---------- Impact (au milieu du retournement) ----------
    public void Impact(CardView cv, Pull p)
    {
        var t = cur = TierOf(p);
        tint = p.hyper ? RarityInfo.HyperColor : t.color;
        tint2 = p.hyper ? Color.Lerp(tint, Color.white, 0.3f) : t.color2;
        Vector3 pos = cv.rt.position;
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
            Juice.Ring(pos, i == 0 ? Color.white : Color.Lerp(tint, Color.white, 0.3f), t.shockwaveSize * (1f - 0.15f * i), 0.7f + 0.15f * i, i * t.shockwaveDelay, waveSprite);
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
        HideSuspense();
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
