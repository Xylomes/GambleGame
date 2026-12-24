using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Coup de lame : un geste qui traverse le sachet le coupe en 2, dans n'importe quel sens.
// Objet « Coupe » du prefab Pack, éteint (enabled) tant qu'on ne touche pas au booster ; OpeningScreen lui passe les gestes.
// Les 2 morceaux sont l'image de Pack3DStudio, dont PackCut.shader ne montre qu'un côté.
// Positions en unités du sachet : image 560 x 780, centre (0, 0), y vers le haut.
public class PackSlash : MonoBehaviour
{
    [SerializeField] GameObject[] whole;       // le sachet entier, caché une fois coupé
    [SerializeField] RawImage bottom, top;
    [SerializeField] Material cutMaterial;
    [SerializeField] Image flash;
    [SerializeField] TrailRenderer trail;

    const float L = -239f, R = 239f, B = -341f, T = 341f;   // bords du sachet dans l'image
    const int N = 1024;                                     // la tranche : 1 case par unité

    Vector2 start, last, cutPoint, cutDir;
    int finger;
    bool held, cut;
    float time;
    Texture2D curve;

    // ---------- Gestes ----------

    Vector2 Local(PointerEventData e)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out var p);
        return p;
    }

    public void Down(PointerEventData e)
    {
        if (held && e.pointerId != finger) return;   // 2e doigt
        enabled = held = true;
        finger = e.pointerId;
        start = last = Local(e);
        trail.transform.position = transform.TransformPoint(last);
        trail.Clear();
        trail.emitting = true;
    }

    // Vrai si le booster vient d'être coupé
    public bool Drag(PointerEventData e)
    {
        if (!held || e.pointerId != finger) return false;
        last = Local(e);
        trail.transform.position = transform.TransformPoint(last);
        bool outside = last.x < L || last.x > R || last.y < B || last.y > T;
        return outside && Slices(start, last, out _, out float done) && done > 0.85f && Slash();
    }

    // corner : le geste n'enlève qu'un coin ou un bord
    public bool Up(PointerEventData e, out bool corner)
    {
        corner = false;
        if (!held || e.pointerId != finger) return false;
        held = trail.emitting = false;
        bool good = Slices(start, last, out bool small, out float done);
        corner = small && done > 0.5f;
        return good && done > 0.7f && Slash();
    }

    // Le geste a -> b coupe-t-il vraiment le sachet en 2 ? small : il n'enlève qu'un coin ou un bord.
    // done : part de la coupe faite par le doigt (le reste de la ligne est prolongé).
    public static bool Slices(Vector2 a, Vector2 b, out bool small, out float done)
    {
        small = false; done = 0f;
        if (!Chord(a, b, out var p, out var q, out bool facing)) return false;
        var d = (b - a).normalized;
        float s0 = Vector2.Dot(p - a, d), s1 = Vector2.Dot(q - a, d), len = (b - a).magnitude;
        done = Mathf.Max(0f, Mathf.Min(s1, len) - Mathf.Max(s0, 0f)) / Mathf.Max(1f, s1 - s0);

        // Aire d'un côté de la ligne
        var c = new[] { new Vector2(L, B), new Vector2(R, B), new Vector2(R, T), new Vector2(L, T) };
        float area = 0f;
        Vector2 prev = Vector2.zero, first = Vector2.zero;
        bool any = false;
        void Add(Vector2 v) { if (!any) { first = v; any = true; } else area += prev.x * v.y - prev.y * v.x; prev = v; }
        for (int i = 0; i < 4; i++)
        {
            Vector2 u = c[i], v = c[(i + 1) % 4];
            float du = d.x * (u.y - a.y) - d.y * (u.x - a.x), dv = d.x * (v.y - a.y) - d.y * (v.x - a.x);
            if (du >= 0f) Add(u);
            if (du * dv < 0f) Add(Vector2.Lerp(u, v, du / (du - dv)));
        }
        if (any) Add(first);
        float part = Mathf.Abs(area) * 0.5f / ((R - L) * (T - B));
        part = Mathf.Min(part, 1f - part);
        // D'un bord au bord d'en face : il suffit de passer sous la soudure dorée. Sinon il faut un gros morceau.
        small = part < (facing ? 0.09f : 0.2f);
        return !small;
    }

    // Morceau de la droite (a, b) qui est dans le sachet, du début à la fin du geste ; facing : relie 2 bords opposés
    public static bool Chord(Vector2 a, Vector2 b, out Vector2 p, out Vector2 q, out bool facing)
    {
        p = q = a; facing = false;
        var d = b - a;
        if (d.magnitude < 1f) return false;
        float t0 = float.NegativeInfinity, t1 = float.PositiveInfinity;
        int in0 = 0, out1 = 0;
        for (int k = 0; k < 2; k++)
        {
            float lo = k == 0 ? L : B, hi = k == 0 ? R : T;
            if (Mathf.Abs(d[k]) < 1e-4f) { if (a[k] < lo || a[k] > hi) return false; continue; }
            float u = (lo - a[k]) / d[k], v = (hi - a[k]) / d[k];
            if (u > v) (u, v) = (v, u);
            if (u > t0) { t0 = u; in0 = k; }
            if (v < t1) { t1 = v; out1 = k; }
        }
        if (t0 >= t1) return false;
        p = a + d * t0; q = a + d * t1; facing = in0 == out1;
        return true;
    }

    // ---------- La coupe ----------

    bool Slash()
    {
        Chord(start, last, out var p, out var q, out _);
        cutPoint = (p + q) * 0.5f;
        cutDir = (q - p).normalized;
        held = trail.emitting = false;
        cut = true;
        time = 0f;

        // Tranche presque nette, différente à chaque fois (voir PackCut.shader)
        curve = new Texture2D(N, 1, TextureFormat.RGBAHalf, false, true) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[N];
        float seed = Random.value * 100f;
        for (int i = 0; i < N; i++)
        {
            float jag = (Mathf.PerlinNoise(i / 9f, seed) - 0.5f) * 2.6f + Random.Range(-0.4f, 0.4f);
            pixels[i] = new Color(jag, 0f, 1.8f, jag);
        }
        curve.SetPixels(pixels);
        curve.Apply(false);
        Show(bottom, -1f);
        Show(top, 1f);
        foreach (var o in whole) o.SetActive(false);

        flash.gameObject.SetActive(true);
        flash.rectTransform.anchoredPosition = cutPoint;
        flash.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(cutDir.y, cutDir.x) * Mathf.Rad2Deg);
        for (int i = 0; i < 8; i++)
            Juice.Burst(transform.TransformPoint(Vector2.Lerp(p, q, i / 7f)), new Color(0.75f, 0.9f, 1f), 3, 420f, 0.6f, 22f, -700f);
        Sfx.Slash();
        Juice.Shake(0.35f);
        return true;
    }

    void Show(RawImage half, float side)
    {
        var m = new Material(cutMaterial);
        m.SetFloat("_Side", side);
        m.SetFloat("_Open", 1f);
        m.SetVector("_Cut", new Vector4(cutPoint.x, cutPoint.y, cutDir.x, cutDir.y));
        m.SetTexture("_TopTex", Pack3DStudio.I.TopTexture);
        m.SetTexture("_Curve", curve);
        half.texture = Pack3DStudio.I.BodyTexture;
        half.material = m;
        half.gameObject.SetActive(true);
    }

    void Update()
    {
        // Le sachet se tient droit quand on le touche, puis se balance de nouveau
        var studio = Pack3DStudio.I;
        bool still = held || cut;
        studio.calm = Mathf.MoveTowards(studio.calm, still ? 1f : 0f, Time.deltaTime * (still ? 9f : 1.5f));
        if (!cut) { enabled = still || studio.calm > 0f; return; }

        // Les 2 morceaux s'écartent, puis tombent
        time += Time.deltaTime;
        float open = Ease.OutCubic(Mathf.Clamp01(time / 0.55f)), late = Mathf.Max(0f, time - 0.22f), fall = late * late * 2600f;
        var away = new Vector2(-cutDir.y, cutDir.x) * (open * 58f) + cutDir * (open * 16f);
        float turn = open * 6f + fall * 0.035f, tilt = Mathf.Min(45f, fall * 0.12f);
        Place(top, away + Vector2.down * fall, turn, tilt);
        Place(bottom, -away + Vector2.down * fall, -turn, -tilt);
        float glow = 1f - Mathf.Clamp01(time / 0.16f);
        flash.canvasRenderer.SetAlpha(glow);
        flash.rectTransform.localScale = new Vector3(1f, glow, 1f);
    }

    void Place(RawImage half, Vector2 offset, float z, float y)
    {
        half.rectTransform.localRotation = Quaternion.Euler(0f, y, z);
        half.rectTransform.anchoredPosition = offset;
        half.canvasRenderer.SetAlpha(Mathf.Clamp01(3.4f - time * 4f));
    }

    void OnDestroy()
    {
        if (enabled && Pack3DStudio.I != null) Pack3DStudio.I.calm = 0f;
        if (!cut) return;
        Destroy(bottom.material);
        Destroy(top.material);
        Destroy(curve);
    }
}
