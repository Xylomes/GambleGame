using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Tous les effets de "game feel" : tremblement d'écran, hit-stop, flash, particules, anneaux, vibration.
public class Juice : MonoBehaviour
{
    public static Juice I;

    RectTransform shakeTarget, fx;
    Image flash;
    float trauma, hitStopUntil;

    // Post-effets : bloom (lumière qui "bave" autour des éléments brillants) + vignette
    const float BaseBloom = 1.1f, BaseVignette = 0.22f;
    Bloom bloom;
    Vignette vignette;
    float bloomBoost, vignetteExtra, vignetteTarget;

    class Particle
    {
        public RectTransform rt; public Image img;
        public Vector2 vel; public Color color;
        public float life, maxLife, size, spin, gravity, drag;
        public bool fadeIn;
    }
    readonly List<Particle> live = new List<Particle>();
    public static int ParticleCount => I != null ? I.live.Count : 0;   // compteur de FPS (cheat mode)
    readonly Stack<Particle> pool = new Stack<Particle>();

    // Les références sont réglées dans l'Inspector (objet GameManager de la scène)
    [SerializeField] RectTransform shakeTargetRef, fxRef;
    [SerializeField] Image flashRef;
    [SerializeField] Volume volume;   // Volume global avec Bloom + Vignette (profil Assets/Settings/PostFX.asset)

    void Awake()
    {
        I = this;
        shakeTarget = shakeTargetRef;
        fx = fxRef;
        flash = flashRef;
        if (volume != null)
        {
            var profile = volume.profile; // copie : on ne modifie pas le fichier du profil en jouant
            profile.TryGet(out bloom);
            profile.TryGet(out vignette);
        }
    }

    // Coup de lumière : le bloom s'intensifie d'un coup puis redescend
    public static void BloomPulse(float amount) { if (I) I.bloomBoost = Mathf.Max(I.bloomBoost, amount); }

    // Assombrit les bords de l'écran (0 = normal, 1 = très sombre) : pour la tension avant une grosse carte
    public static void SetVignette(float extra) { if (I) I.vignetteTarget = extra; }

    // ---------- Effets écran ----------

    // Ajoute du "trauma" : l'écran tremble (fort au début, puis se calme)
    public static void Shake(float amount) { if (I) I.trauma = Mathf.Min(1f, I.trauma + amount); }

    // Gèle le jeu une fraction de seconde pour donner du poids à un impact
    public static void HitStop(float seconds) { if (I) I.hitStopUntil = Mathf.Max(I.hitStopUntil, Time.unscaledTime + seconds); }

    // Ralenti (scale = vitesse du jeu) pendant quelques secondes réelles, puis la vitesse revient en douceur (0,25 s)
    public static void SlowMo(float scale, float seconds) { if (I) { I.slowScale = scale; I.slowUntil = Time.unscaledTime + seconds; } }
    float slowUntil = -1f, slowScale = 1f;
    const float SlowRamp = 0.25f;

    public static void Flash(Color c, float duration)
    {
        if (!I) return;
        var f = I.flash;
        f.color = c;
        Tween.Run(f, Tween.ChFade, duration, Ease.OutQuad, k => { var col = c; col.a = c.a * (1f - k); f.color = col; });
    }

    public static void Vibrate()
    {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        Handheld.Vibrate();
#endif
    }

    // ---------- Particules ----------

    // Explosion de particules depuis un point
    public static void Burst(Vector3 worldPos, Color color, int count, float speed = 900f, float life = 0.8f, float size = 36f, float gravity = -900f, bool rainbow = false)
    {
        if (!I) return;
        Vector2 p = I.fx.InverseTransformPoint(worldPos);
        for (int n = 0; n < count; n++)
        {
            var q = I.Get();
            float a = Random.value * Mathf.PI * 2f;
            q.vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (speed * Random.Range(0.3f, 1f));
            q.rt.anchoredPosition = p;
            q.maxLife = q.life = life * Random.Range(0.6f, 1.2f);
            q.size = size * Random.Range(0.5f, 1.3f);
            q.spin = Random.Range(-360f, 360f);
            q.gravity = gravity; q.drag = 2.5f; q.fadeIn = false;
            q.color = rainbow ? Color.HSVToRGB(Random.value, 0.6f, 1f) : Color.Lerp(color, Color.white, Random.value * 0.4f);
            q.img.sprite = Random.value < 0.6f ? Proc.Sparkle : Proc.Glow;
        }
    }

    // Particules aspirées vers un point (anticipation)
    public static void Implode(Vector3 worldPos, Color color, int count, float radius, float duration)
    {
        if (!I) return;
        Vector2 center = I.fx.InverseTransformPoint(worldPos);
        for (int n = 0; n < count; n++)
        {
            var q = I.Get();
            float a = Random.value * Mathf.PI * 2f;
            float life = duration * Random.Range(0.35f, 1f);
            float dist = radius * Random.Range(0.6f, 1.2f);
            Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            q.rt.anchoredPosition = center + dir * dist;
            q.vel = -dir * (dist / life);
            q.maxLife = q.life = life;
            q.size = Random.Range(16f, 34f);
            q.gravity = 0f; q.drag = 0f; q.spin = 180f; q.fadeIn = true;
            q.color = Color.Lerp(color, Color.white, Random.value * 0.5f);
            q.img.sprite = Proc.Sparkle;
        }
    }

    // Onde circulaire qui s'agrandit
    public static void Ring(Vector3 worldPos, Color color, float size, float duration, float delay = 0f, Sprite sprite = null)
    {
        if (!I) return;
        var img = Gui.Img("Ring", I.fx, sprite != null ? sprite : Proc.Ring, new Color(color.r, color.g, color.b, 0f));
        img.material = Proc.Hdr(2.5f);
        var rt = img.rectTransform;
        rt.sizeDelta = Vector2.one * size;
        rt.anchoredPosition = I.fx.InverseTransformPoint(worldPos);
        rt.localScale = Vector3.one * 0.1f;
        Tween.Run(img, Tween.ChOther, duration, Ease.OutCubic, k =>
        {
            rt.localScale = Vector3.one * Mathf.Lerp(0.1f, 1f, k);
            img.color = new Color(color.r, color.g, color.b, (1f - k) * color.a);
        }, () => Destroy(img.gameObject), delay);
    }

    // Effet complet quand une carte est révélée : plus la rareté est haute, plus c'est violent
    // soft : le grand moment vient d'avoir lieu (création d'une Supernova) : pas d'écran blanc ni d'anneau blanc devant la carte, son un peu moins fort
    public static void RevealFX(RectTransform card, Rarity rarity, bool prismatic, bool soft = false)
    {
        int r = (int)rarity;
        Color rc = RarityInfo.GetColor(rarity);
        Vector3 pos = card.position;

        Tween.Punch(card, 0.1f + r * 0.04f, 0.5f, 1f);
        Sfx.Reveal(rarity, prismatic, soft ? 0.7f : 1f);
        SetVignette(0f);
        if (r >= 2 || prismatic) BloomPulse(prismatic ? 6f : 1.5f * (r - 1));
        Burst(pos, rc, 6 + r * r * 7, 650f + r * 250f, 0.7f + r * 0.12f, 30f + r * 4f, -800f);
        if (r >= 1) Ring(pos, rc, 750f + r * 180f, 0.45f);
        if (r >= 2)
        {
            HitStop(0.03f + 0.03f * r);
            Shake(0.15f + 0.14f * r);
            Flash(new Color(rc.r, rc.g, rc.b, soft ? 0.18f : 0.12f + 0.1f * r), 0.35f + 0.1f * r);
        }
        if (r >= 3) { Vibrate(); if (!soft) Ring(pos, Color.white, 1300f, 0.6f, 0.12f); }
        if (r >= 4)
        {
            if (!soft) Flash(new Color(1f, 1f, 1f, 0.9f), 0.8f);
            Burst(pos, Color.white, 70, 2000f, 1.3f, 54f, -400f);
            Ring(pos, rc, 2000f, 0.8f, 0.25f);
            Shake(0.4f);
        }
        if (prismatic)
        {
            Burst(pos, Color.white, 60, 1500f, 1.1f, 40f, -600f, true);
            Flash(new Color(1f, 1f, 1f, 0.5f), 0.5f);
            Vibrate();
        }
    }

    Particle Get()
    {
        Particle p;
        if (pool.Count > 0) p = pool.Pop();
        else
        {
            p = new Particle();
            p.img = Gui.Img("P", fx, Proc.Sparkle, Color.white);
            p.img.material = Proc.Hdr(3f); // les particules brillent avec le bloom
            p.rt = p.img.rectTransform;
        }
        p.rt.gameObject.SetActive(true);
        live.Add(p);
        return p;
    }

    void Update()
    {
        // Hit-stop : on ralentit quasiment tout le jeu
        float now = Time.unscaledTime;
        Time.timeScale = now < hitStopUntil ? 0.02f
            : now < slowUntil ? slowScale
            : now < slowUntil + SlowRamp ? Mathf.Lerp(slowScale, 1f, (now - slowUntil) / SlowRamp)
            : 1f;

        float dt = Time.deltaTime;
        for (int i = live.Count - 1; i >= 0; i--)
        {
            var p = live[i];
            p.life -= dt;
            if (p.life <= 0f)
            {
                p.rt.gameObject.SetActive(false);
                pool.Push(p);
                live.RemoveAt(i);
                continue;
            }
            p.vel *= Mathf.Max(0f, 1f - p.drag * dt);
            p.vel.y += p.gravity * dt;
            p.rt.anchoredPosition += p.vel * dt;
            p.rt.localEulerAngles = new Vector3(0f, 0f, p.rt.localEulerAngles.z + p.spin * dt);
            float k = p.life / p.maxLife;
            float alpha = p.fadeIn ? Mathf.Clamp01((1f - k) * 3f) : k;
            // Taille et couleur posées une fois ; ensuite échelle + alpha du CanvasRenderer (pas de reconstruction de la forme à chaque image)
            if (p.rt.sizeDelta.x != p.size) p.rt.sizeDelta = Vector2.one * p.size;
            var c = new Color(p.color.r, p.color.g, p.color.b, 1f);
            if (p.img.color != c) p.img.color = c;
            p.rt.localScale = Vector3.one * (p.fadeIn ? 1f : 0.3f + 0.7f * k);
            p.img.canvasRenderer.SetAlpha(alpha);
        }

        // Bloom et vignette reviennent doucement à la normale
        float udt = Time.unscaledDeltaTime;
        bloomBoost *= Mathf.Exp(-udt * 2.2f);
        vignetteExtra = Mathf.Lerp(vignetteExtra, vignetteTarget, 1f - Mathf.Exp(-udt * 4f));
        if (bloom != null) bloom.intensity.value = BaseBloom + bloomBoost;
        if (vignette != null) vignette.intensity.value = BaseVignette + vignetteExtra * 0.35f;

        // Tremblement d'écran (bruit de Perlin, intensité = trauma²)
        trauma = Mathf.Max(0f, trauma - Time.unscaledDeltaTime * 1.5f);
        float s = trauma * trauma, t = Time.unscaledTime * 35f;
        shakeTarget.anchoredPosition = new Vector2(Mathf.PerlinNoise(t, 1.3f) - 0.5f, Mathf.PerlinNoise(4.7f, t) - 0.5f) * (2f * s * 70f);
        shakeTarget.localEulerAngles = new Vector3(0f, 0f, (Mathf.PerlinNoise(t, t * 0.5f) - 0.5f) * 2f * s * 4f);
    }
}
