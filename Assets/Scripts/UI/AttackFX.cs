using UnityEngine;
using UnityEngine.UI;

// Les attaques du combat : un pouvoir par grand type de carte (rôle), qui va de l'attaquant à sa cible.
// Objet BattleScreen/Duel/Attaque de la scène. Noms, couleurs et images : réglés dans l'Inspector, dans l'ordre de l'enum Role.
public class AttackFX : MonoBehaviour
{
    public enum Motion { Rings, Comet, Spiral, Cloud, Rain, Constellation, Laser, Beam }

    [System.Serializable]
    public class Power
    {
        public string name;
        public Motion motion;
        public Sprite sprite;
        public Color color = Color.white, color2 = Color.white;
        public float size = 90f;
        public int count = 24;
    }

    [SerializeField] Power[] powers = new Power[9];     // un par rôle
    [SerializeField] Image template;                    // image copiée pour faire les traits, les nuages...
    [SerializeField] float fadeTime = 0.3f;             // l'attaque s'efface après l'impact

    Image[] dots;
    Vector2 from, to, bend;
    Power cur;
    float side;

    public Power Of(Role r) => powers[(int)r];

    void Awake()
    {
        int max = 0;
        foreach (var p in powers) max = Mathf.Max(max, p.count);
        dots = new Image[max];
        for (int i = 0; i < max; i++) { dots[i] = Instantiate(template, transform, false); dots[i].gameObject.SetActive(false); }
    }

    // Lance le pouvoir ; il touche la cible au bout de "time" secondes
    public void Play(Role role, Vector3 source, Vector3 target, float time, float speed)
    {
        cur = Of(role);
        from = transform.InverseTransformPoint(source);
        to = transform.InverseTransformPoint(target);
        side = Mathf.Sign(to.y - from.y);
        Vector2 d = to - from;
        bend = (from + to) / 2f + new Vector2(-d.y, d.x) * 0.45f;   // l'attaque fait une courbe
        for (int i = 0; i < dots.Length; i++)
        {
            bool on = i < cur.count;
            dots[i].gameObject.SetActive(on);
            if (!on) continue;
            dots[i].sprite = cur.sprite;
            dots[i].color = Color.Lerp(cur.color, cur.color2, Mathf.Repeat(i * 0.37f, 1f));
        }
        float fade = fadeTime / speed, total = time + fade;
        Tween.Run(this, Tween.ChOther, total, Ease.Linear, u =>
        {
            float t = u * total, k = Mathf.Min(1f, t / time), a = 1f - Mathf.Clamp01((t - time) / fade);
            for (int i = 0; i < cur.count; i++) Place(i, i / (float)cur.count, k, a);
        }, Stop);
    }

    public void Stop()
    {
        if (dots != null) foreach (var d in dots) d.gameObject.SetActive(false);
    }

    Vector2 Curve(float q) => Vector2.Lerp(Vector2.Lerp(from, bend, q), Vector2.Lerp(bend, to, q), q);

    // Position de l'image n° i : f = i / nombre, k = avancée (1 = impact), a = transparence générale
    void Place(int i, float f, float k, float a)
    {
        switch (cur.motion)
        {
            case Motion.Beam:            // jet de feu continu, qui ondule
            {
                float q = f * k;
                Vector2 wave = new Vector2(Mathf.Sin(q * 16f + Time.time * 16f), Mathf.Cos(q * 13f + Time.time * 14f)) * (22f * Mathf.Sin(q * Mathf.PI));
                Set(i, Curve(q) + wave, Vector2.one * (0.75f + 0.35f * Mathf.Sin(i * 1.7f + Time.time * 20f)), 0f, a * Mathf.Min(1f, k * 4f));
                break;
            }
            case Motion.Comet:           // une tête brillante et une longue queue
            {
                float q = k * k * 1.02f - f * 0.42f;
                Set(i, Curve(Mathf.Max(0f, q)) + Noise(i) * (f * 38f), Vector2.one * Mathf.Lerp(1.15f, 0.3f, f), 0f, q > 0f ? a * (1f - f) : 0f);
                break;
            }
            case Motion.Rings:           // anneaux qui tournent ; les suivants sont des traînées
            {
                float q = Mathf.SmoothStep(0f, 1f, k) - f * 0.25f;
                Set(i, Vector2.Lerp(from, to, Mathf.Max(0f, q)), new Vector2(1f, 0.3f) * (0.6f + 0.4f * k), Time.time * 500f, a * (1f - f) * Mathf.Min(1f, k * 5f));
                break;
            }
            case Motion.Spiral:          // galaxie qui tourne en avançant
            {
                float ang = i % 2 * Mathf.PI + f * 7f - Time.time * 9f, r = 25f + 190f * f;
                Set(i, Vector2.Lerp(from, to, k * k) + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.65f) * r, Vector2.one * Mathf.Lerp(1.3f, 0.45f, f), 0f, a * Mathf.Min(1f, k * 4f));
                break;
            }
            case Motion.Cloud:           // des nuages de gaz enveloppent la cible
            {
                float q = Mathf.Clamp01(k * 1.5f - f * 0.5f);
                Set(i, Curve(q * q * (3f - 2f * q)) + Noise(i) * (60f + 110f * q), Vector2.one * (0.4f + 0.9f * q), i * 47f + Time.time * 30f, a * q * 0.75f);
                break;
            }
            case Motion.Rain:            // des étoiles tombent sur la cible
            {
                float q = Mathf.Clamp01(k * 1.7f - f * 0.7f);
                Vector2 start = to + new Vector2(-260f + 120f * Noise(i + 9).x, 620f * side);
                Set(i, Vector2.Lerp(start, to + Noise(i) * 130f, q * q), new Vector2(2.6f, 0.45f), Angle(to - start), q > 0f && q < 1f ? a : 0f);
                break;
            }
            case Motion.Laser:           // trois tirs droits
            {
                float q = Mathf.Clamp01(k * 1.6f - f * 0.9f);
                Vector2 off = new Vector2((i - (cur.count - 1) / 2f) * 46f, 0f);
                Set(i, Vector2.Lerp(from, to, q) + off, new Vector2(3.4f, 0.3f), Angle(to - from), q > 0f && (q < 1f || k >= 1f) ? a : 0f);
                break;
            }
            case Motion.Constellation:   // des étoiles s'allument l'une après l'autre, reliées par un trait (une image sur deux)
            {
                int n = i / 2, last = (cur.count - 1) / 2;
                float on = Mathf.Clamp01(k * (last + 1) - n);
                if (i % 2 == 0) Set(i, Star(n, last), Vector2.one * (1f + (1f - on)), 0f, a * on);
                else
                {
                    Vector2 p = Star(n, last), next = Vector2.Lerp(p, Star(n + 1, last), on);
                    Set(i, (p + next) / 2f, new Vector2((next - p).magnitude / cur.size * 1.6f, 0.12f), Angle(next - p), a * on);
                }
                break;
            }
        }
    }

    Vector2 Star(int n, int last) => Vector2.Lerp(from, to, n / (float)last) + (n == 0 || n == last ? Vector2.zero : new Vector2(n % 2 == 0 ? 95f : -95f, 0f));
    static Vector2 Noise(int i) => new Vector2(Mathf.Sin(i * 12.9f), Mathf.Sin(i * 78.2f + 1f));
    static float Angle(Vector2 d) => Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;

    // Taille par l'échelle et transparence par le CanvasRenderer : la forme n'est pas reconstruite à chaque image
    void Set(int i, Vector2 pos, Vector2 scale, float angle, float alpha)
    {
        var r = dots[i].rectTransform;
        r.anchoredPosition = pos;
        r.localEulerAngles = new Vector3(0f, 0f, angle);
        r.localScale = (Vector3)(scale * cur.size / r.sizeDelta.x) + Vector3.forward;
        dots[i].canvasRenderer.SetAlpha(alpha);
    }
}
