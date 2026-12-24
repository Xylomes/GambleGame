using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ESSAI (scène TestOuverture, pas dans le jeu) : 2 façons d'ouvrir le booster 3D.
// - Déchirure au doigt : le papier se déchire sous le doigt, vers la gauche ou la droite ;
// - Coup de lame : un geste qui traverse le sachet le tranche en 2.
// Le sachet reste celui de Pack3DStudio, filmé en direct ; PackCut.shader ne montre qu'un côté de la coupe.
// Positions en unités du sachet : image 560 x 780, centre (0, 0), y vers le haut.
public class PackCutTest : MonoBehaviour, IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public enum Mode { Finger, Blade }
    public enum State { Idle, Drag, Run, Heal, Gone }

    [System.Serializable] class Look { public string album; public Texture back; }

    [Header("Le booster (de l'arrière vers l'avant)")]
    [SerializeField] RectTransform pack;
    [SerializeField] Image shadow;
    [SerializeField] RawImage inside;
    [SerializeField] RectTransform cards;
    [SerializeField] RawImage bottom, top;
    [SerializeField] Material cutMaterial;
    [SerializeField] Look[] looks;

    [Header("Lame")]
    [SerializeField] TrailRenderer trail;
    [SerializeField] Image flash;

    [Header("Interface")]
    [SerializeField] Text hint;
    [SerializeField] Image fingerButton, bladeButton;

    const float L = -239f, R = 239f, B = -341f, T = 341f;   // bords du sachet dans l'image
    const int N = 1024, Mid = N / 2;                        // la courbe : 1 case par unité

    public Mode mode = Mode.Blade;
    public State state;
    int look;
    float time, gap, healGap, grip, speed, nextSound, shake, side;
    int xa, xb, healA, healB;
    Vector2 start, last;
    float lastTime;
    Vector2 cutPoint, cutDir;
    readonly float[] height = new float[N], jag = new float[N], lip = new float[N];
    readonly Color[] pixels = new Color[N];
    Texture2D curve;
    Material[] mats;

    void OnEnable()
    {
        Application.targetFrameRate = 60;
        var studio = Pack3DStudio.I;
        studio.AddUser();
        curve = new Texture2D(N, 1, TextureFormat.RGBAHalf, false, true) { wrapMode = TextureWrapMode.Clamp };
        var layers = new[] { inside, bottom, top };
        mats = new Material[3];
        for (int i = 0; i < 3; i++)
        {
            mats[i] = new Material(cutMaterial);
            mats[i].SetFloat("_Side", i == 0 ? 0f : i == 1 ? -1f : 1f);
            mats[i].SetTexture("_TopTex", studio.TopTexture);
            mats[i].SetTexture("_Curve", curve);
            layers[i].texture = studio.BodyTexture;
            layers[i].material = mats[i];
        }
        Restart();
    }

    void OnDisable()
    {
        if (Pack3DStudio.I != null) Pack3DStudio.I.RemoveUser();
        foreach (var m in mats) Destroy(m);
        Destroy(curve);
    }

    // ---------- Boutons ----------

    public void UseFinger() { mode = Mode.Finger; Restart(); }
    public void UseBlade() { mode = Mode.Blade; Restart(); }
    public void NextPack() { look = (look + 1) % looks.Length; Restart(); }

    public void Restart()
    {
        state = State.Idle;
        time = gap = speed = shake = 0f;
        xa = xb = 0;
        var big = Noise(7f, 38f); var small = Noise(3f, 11f); var fibre = Noise(1.6f, 3f);
        var a = Noise(3.5f, 17f);
        for (int i = 0; i < N; i++)
        {
            jag[i] = big(i) + small(i) + fibre(i) + Random.Range(-0.5f, 0.5f);
            lip[i] = Mathf.Max(1f, 2f + a(i) + Random.Range(0f, 1.4f));
            height[i] = 0f;
        }
        SetCut(Vector2.zero, Vector2.right, false);
        Upload();

        Pack3DStudio.I.SetAlbum(looks[look].album);
        foreach (Transform c in cards) c.GetComponent<RawImage>().texture = looks[look].back;
        Place(top, Vector2.zero, 0f, 0f, Vector2.zero, 1f);
        Place(bottom, Vector2.zero, 0f, 0f, Vector2.zero, 1f);
        Place(inside, Vector2.zero, 0f, 0f, Vector2.zero, 1f);
        inside.enabled = true;
        shadow.canvasRenderer.SetAlpha(1f);
        flash.canvasRenderer.SetAlpha(0f);
        trail.emitting = false;
        trail.Clear();
        ShowCards(0f);
        pack.localEulerAngles = Vector3.zero;
        fingerButton.color = mode == Mode.Finger ? Color.white : new Color(1f, 1f, 1f, 0.35f);
        bladeButton.color = mode == Mode.Blade ? Color.white : new Color(1f, 1f, 1f, 0.35f);
        hint.text = mode == Mode.Finger ? "Glisse ton doigt sur le booster\npour le déchirer" : "Tranche le booster\nd'un geste";
    }

    // ---------- Gestes ----------

    public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;

    Vector2 Local(PointerEventData e)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(pack, e.position, e.pressEventCamera, out var p);
        return p;
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (state == State.Gone) { if (time > 1.4f) Restart(); return; }
        if (state == State.Heal) { gap = 0f; xa = xb = 0; state = State.Idle; }   // nouvel essai sans attendre que ça se referme
        if (state != State.Idle) return;
        var p = Local(e);
        start = last = p;
        lastTime = Time.unscaledTime;
        speed = 0f;
        grip = 4f;
        if (mode == Mode.Finger)
        {
            torn = p.x >= L && p.x <= R && p.y >= B && p.y <= T;   // sinon, la déchirure commence quand le doigt entre sur le sachet
            if (torn) BeginTear(p);
        }
        else
        {
            trail.transform.position = pack.TransformPoint(p);
            trail.Clear();
            trail.emitting = true;
        }
        state = State.Drag;
    }

    public void OnDrag(PointerEventData e)
    {
        if (state != State.Drag) return;
        var p = Local(e);
        float dt = Mathf.Max(0.004f, Time.unscaledTime - lastTime);
        lastTime = Time.unscaledTime;
        speed = Mathf.Lerp(speed, (p.x - last.x) / dt, 0.4f);
        var from = last;
        last = p;
        if (mode == Mode.Finger)
        {
            if (!torn && Enters(from, p, out var entry)) { torn = true; BeginTear(entry); }
            if (torn) Tear(p);
        }
        else
        {
            trail.transform.position = pack.TransformPoint(p);
            bool outside = p.x < L || p.x > R || p.y < B || p.y > T;
            if (outside && Slices(start, p, out _, out float done) && done > 0.85f) Slash(p);
        }
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (state != State.Drag) return;
        trail.emitting = false;
        if (mode == Mode.Finger && xb - xa > (R - L) * 0.5f) { Run(); return; }
        if (mode == Mode.Blade)
        {
            bool good = Slices(start, last, out bool small, out float done);
            if (good && done > 0.7f) { Slash(last); return; }
            if (small && done > 0.5f) hint.text = "Juste un coin, ça ne s'ouvre pas !\nCoupe le booster en deux";
        }
        state = State.Heal;
        time = 0f;
        healA = xa; healB = xb; healGap = gap;
    }

    // ---------- Déchirure au doigt ----------

    bool torn;   // le doigt a touché le sachet pendant ce geste

    void BeginTear(Vector2 p)
    {
        xa = xb = Mathf.RoundToInt(Mathf.Clamp(p.x, L, R));
        float y = Mathf.Clamp(p.y, B + 60f, T - 14f) - jag[xa + Mid];
        for (int i = 0; i < N; i++) height[i] = y;
    }

    // Le doigt, allé de a à b depuis la dernière image, est-il entré sur le sachet (même s'il l'a traversé d'un coup) ?
    static bool Enters(Vector2 a, Vector2 b, out Vector2 entry)
    {
        if (!Chord(a, b, out entry, out var exit, out _)) return false;
        return Vector2.Dot(entry - a, b - a) >= 0f && Vector2.Dot(entry - b, b - a) <= 0f;
    }

    // Le papier résiste, puis cède d'un coup : la déchirure suit le doigt par petits à-coups
    void Tear(Vector2 p)
    {
        float y = Mathf.Clamp(p.y, B + 60f, T - 14f);
        if (p.x - xb > grip) Extend(ref xb, 1, Mathf.RoundToInt(Mathf.Clamp(p.x - 2f, L, R)), y);
        if (xa - p.x > grip) Extend(ref xa, -1, Mathf.RoundToInt(Mathf.Clamp(p.x + 2f, L, R)), y);
        bool edge = xa <= L + 3f || xb >= R - 3f;
        if (xb - xa > (R - L) * (edge ? 0.4f : 0.68f)) Run();
    }

    void Extend(ref int end, int dir, int to, float y)
    {
        if ((to - end) * dir <= 0) return;
        while (end != to)
        {
            end += dir;
            int i = end + Mid;
            float missing = y - jag[i] * 0.4f - height[i - dir];
            height[i] = height[i - dir] + Mathf.Clamp(missing / Mathf.Max(1, Mathf.Abs(to - end) + 1), -1f, 1f);
        }
        for (int i = end + Mid + dir; i >= 0 && i < N; i += dir) height[i] = height[end + Mid];   // la suite, pas encore déchirée
        float v = Mathf.Clamp(Mathf.Abs(speed) / 900f, 0.15f, 1f);
        grip = Random.Range(2f, 15f);
        shake = 0.4f + v;
        Crack(new Vector2(end, height[end + Mid] + jag[end + Mid]), v);
    }

    void Crack(Vector2 p, float v)
    {
        if (Time.unscaledTime < nextSound) return;
        nextSound = Time.unscaledTime + 0.05f;
        Sfx.TearGrain();
        Juice.Burst(pack.TransformPoint(p), new Color(0.9f, 0.85f, 0.7f), v > 0.5f ? 4 : 2, 200f + 300f * v, 0.45f, 16f, -900f);
    }

    // La déchirure finit toute seule jusqu'aux 2 bords
    void Run() { state = State.Run; }

    void Upload()
    {
        for (int i = 0; i < N; i++)
        {
            float x = i - Mid, o = 0f;
            if (gap > 0f && x >= xa && x <= xb)
            {
                float a = xa <= L + 1f ? 1f : 1f - Mathf.Exp(-(x - xa) / 75f), b = xb >= R - 1f ? 1f : 1f - Mathf.Exp(-(xb - x) / 75f);
                o = gap * a * b;
            }
            pixels[i] = new Color(height[i] + jag[i], o, lip[i], jag[i]);
        }
        curve.SetPixels(pixels);
        curve.Apply(false);
    }

    void SetCut(Vector2 point, Vector2 dir, bool open)
    {
        cutPoint = point; cutDir = dir;
        foreach (var m in mats) { m.SetVector("_Cut", new Vector4(point.x, point.y, dir.x, dir.y)); m.SetFloat("_Open", open ? 1f : 0f); }
    }

    // ---------- Coup de lame ----------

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
    static bool Chord(Vector2 a, Vector2 b, out Vector2 p, out Vector2 q, out bool facing)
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

    void Slash(Vector2 end)
    {
        Chord(start, end, out var p, out var q, out _);
        var fine = Noise(1.3f, 9f);
        for (int i = 0; i < N; i++) { height[i] = 0f; jag[i] = fine(i) + Random.Range(-0.4f, 0.4f); lip[i] = 1.8f; }
        gap = 0f;
        SetCut((p + q) * 0.5f, (q - p).normalized, true);
        Upload();
        inside.enabled = false;
        flash.rectTransform.anchoredPosition = cutPoint;
        flash.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(cutDir.y, cutDir.x) * Mathf.Rad2Deg);
        for (int i = 0; i < 8; i++) Juice.Burst(pack.TransformPoint(Vector2.Lerp(p, q, i / 7f)), new Color(0.75f, 0.9f, 1f), 3, 420f, 0.6f, 22f, -700f);
        Sfx.Whoosh(1.5f);
        Juice.Shake(0.35f);
        Open(new Color(0.8f, 0.92f, 1f, 0.15f));
    }

    // ---------- Ouverture ----------

    void Open(Color light)
    {
        state = State.Gone;
        time = 0f;
        side = speed < 0f ? -1f : 1f;
        trail.emitting = false;
        hint.text = "";
        pack.localEulerAngles = Vector3.zero;
        Sfx.TearBig();
        Juice.Vibrate();
        Juice.BloomPulse(1.5f);
        Juice.Flash(light, 0.5f);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        time += dt;
        var studio = Pack3DStudio.I;
        studio.calm = Mathf.MoveTowards(studio.calm, state == State.Idle ? 0f : 1f, dt * (state == State.Idle ? 1.5f : 9f));   // le sachet se tient droit quand on le touche

        if (state == State.Gone) { Fall(); return; }
        if (mode != Mode.Finger && state != State.Heal) return;

        if (state == State.Drag || state == State.Run)
        {
            float want = state == State.Run ? 64f : Mathf.Min(46f, (xb - xa) * 0.2f);
            gap = Mathf.Lerp(gap, want, 1f - Mathf.Exp(-14f * dt));
            shake *= Mathf.Exp(-9f * dt);
            pack.localEulerAngles = new Vector3(0f, 0f, Random.Range(-1f, 1f) * shake);
        }
        if (state == State.Run)
        {
            for (int n = Mathf.CeilToInt(dt * 1900f); n > 0; n--)
            {
                if (xb < R) { xb++; height[xb + Mid] = height[xb + Mid - 1] + Random.Range(-0.35f, 0.35f); }
                if (xa > L) { xa--; height[xa + Mid] = height[xa + Mid + 1] + Random.Range(-0.35f, 0.35f); }
            }
            shake = 1.2f;
            Crack(new Vector2(speed < 0f ? xa : xb, height[(speed < 0f ? xa : xb) + Mid]), 1f);
            if (xa <= L && xb >= R)
            {
                xa = (int)L - 40; xb = (int)R + 40;
                for (int i = 0; i < N; i++) if (i < L + Mid) height[i] = height[(int)L + Mid]; else if (i > R + Mid) height[i] = height[(int)R + Mid];
                SetCut(Vector2.zero, Vector2.right, true);
                Upload();
                Juice.Burst(pack.TransformPoint(new Vector2(0f, height[Mid])), new Color(1f, 0.85f, 0.5f), 20, 500f, 0.9f, 26f, -300f);
                Open(new Color(1f, 0.85f, 0.5f, 0.15f));
                return;
            }
        }
        if (state == State.Heal)
        {
            float q = Ease.OutCubic(Mathf.Clamp01(time / 0.32f));
            int m = (healA + healB) / 2;
            gap = healGap * (1f - q);
            xa = Mathf.RoundToInt(Mathf.Lerp(healA, m, q)); xb = Mathf.RoundToInt(Mathf.Lerp(healB, m, q));
            pack.localEulerAngles = Vector3.zero;
            if (time > 0.33f) { gap = 0f; xa = xb = 0; state = State.Idle; }
        }
        if (state != State.Idle || time < 0.4f) Upload();
    }

    void Fall()
    {
        float t = time, q = Ease.OutCubic(Mathf.Clamp01((t - 0.25f) / 0.8f));
        if (mode == Mode.Finger)
        {
            float o = Ease.OutCubic(Mathf.Clamp01(t / 0.9f)), fall = Sq(Mathf.Max(0f, t - 0.12f)) * 2100f;
            var hinge = new Vector2(0f, height[Mid] + 40f);
            Place(top, new Vector2(side * o * 260f, o * 170f - t * t * 260f), -side * o * 60f, side * o * 50f, hinge, 1.6f - t * 1.5f);
            Place(bottom, new Vector2(0f, -fall), 0f, 0f, Vector2.zero, 3f - t * 4f);
            Place(inside, new Vector2(0f, -fall), 0f, 0f, Vector2.zero, 3f - t * 4f);
        }
        else
        {
            float o = Ease.OutCubic(Mathf.Clamp01(t / 0.55f)), fall = Sq(Mathf.Max(0f, t - 0.22f)) * 2600f;
            var n = new Vector2(-cutDir.y, cutDir.x);
            float turn = o * 6f + fall * 0.035f, tilt = Mathf.Min(45f, fall * 0.12f);
            Place(top, n * (o * 58f) + cutDir * (o * 16f) + Vector2.down * fall, turn, tilt, Vector2.zero, 3.4f - t * 4f);
            Place(bottom, -n * (o * 58f) - cutDir * (o * 16f) + Vector2.down * fall, -turn, -tilt, Vector2.zero, 3.4f - t * 4f);
            flash.canvasRenderer.SetAlpha(1f - Mathf.Clamp01(t / 0.16f));
            flash.rectTransform.localScale = new Vector3(1f, 1f - Mathf.Clamp01(t / 0.16f), 1f);
        }
        shadow.canvasRenderer.SetAlpha(1f - Mathf.Clamp01(t * 3f));
        ShowCards(q);
        if (t > 1.4f && hint.text == "") hint.text = "Touche pour recommencer";
    }

    static float Sq(float x) => x * x;

    // Déplace un morceau en le faisant tourner autour de pivot
    static void Place(RawImage r, Vector2 offset, float z, float y, Vector2 pivot, float alpha)
    {
        var rot = Quaternion.Euler(0f, y, z);
        r.rectTransform.localRotation = rot;
        r.rectTransform.anchoredPosition = offset + pivot + (Vector2)(rot * -pivot);
        r.canvasRenderer.SetAlpha(Mathf.Clamp01(alpha));
    }

    // Les cartes : dans l'ombre au fond du sachet (0), puis en pile au centre (1)
    void ShowCards(float q)
    {
        cards.anchoredPosition = new Vector2(0f, Mathf.Lerp(-20f, 0f, q));
        cards.localScale = Vector3.one * Mathf.Lerp(1f, 1.136f, q);
        int n = cards.childCount;
        for (int i = 0; i < n; i++)
        {
            float k = n - 1 - i;   // le dernier enfant est la carte du dessus
            var c = (RectTransform)cards.GetChild(i);
            c.anchoredPosition = new Vector2(k, -k) * Mathf.Lerp(2f, 7f, q);
            c.GetComponent<CanvasRenderer>().SetColor(Color.Lerp(new Color(0.7f, 0.7f, 0.7f), Color.white, q));
        }
    }

    static System.Func<float, float> Noise(float amp, float step)
    {
        var p = new float[Mathf.CeilToInt(N / step) + 3];
        for (int i = 0; i < p.Length; i++) p[i] = Random.Range(-1f, 1f);
        return x => { float f = x / step; int i = (int)f; return amp * Mathf.SmoothStep(p[i], p[i + 1], f - i); };
    }
}
