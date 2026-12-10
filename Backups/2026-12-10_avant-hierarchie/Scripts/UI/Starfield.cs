using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Fond animé : dégradé, nuages de nébuleuse et étoiles qui scintillent et défilent (avec parallaxe)
public class Starfield : MonoBehaviour
{
    class StarDot { public RectTransform rt; public Image img; public Vector2 pos; public float speed, phase, freq, baseA, depth; }

    const float AW = 1500f, AH = 2500f;
    readonly List<StarDot> stars = new List<StarDot>();
    readonly List<RectTransform> clouds = new List<RectTransform>();
    readonly List<Vector2> cloudBase = new List<Vector2>();

    public void Build()
    {
        var rt = (RectTransform)transform;
        var grad = Gui.Raw("Gradient", rt, Proc.BgGradient, Color.white);
        grad.rectTransform.Stretch();

        Color[] cc = { new Color(0.45f, 0.2f, 0.9f, 0.22f), new Color(0.1f, 0.4f, 0.9f, 0.16f), new Color(0.9f, 0.25f, 0.6f, 0.12f) };
        Vector2[] cp = { new Vector2(-300f, 500f), new Vector2(350f, -300f), new Vector2(-200f, -800f) };
        for (int i = 0; i < cc.Length; i++)
        {
            var g = Gui.Img("Cloud", rt, Proc.Glow, cc[i]);
            g.rectTransform.Place(cp[i].x, cp[i].y, 1500f, 1500f);
            clouds.Add(g.rectTransform);
            cloudBase.Add(cp[i]);
        }

        for (int i = 0; i < 160; i++)
        {
            float depth = Random.value; depth *= depth;
            bool big = depth > 0.75f;
            float size = Mathf.Lerp(3f, 11f, depth) * (big ? 3.2f : 1f);
            var img = Gui.Img("Star", rt, big ? Proc.Sparkle : Proc.Circle, Color.white);
            img.rectTransform.sizeDelta = Vector2.one * size;
            if (big) img.material = Proc.Hdr(2f); // les grosses étoiles scintillent avec le bloom
            img.color = Color.Lerp(Color.white, Random.value < 0.5f ? new Color(0.6f, 0.75f, 1f) : new Color(1f, 0.85f, 0.7f), Random.value * 0.6f);
            stars.Add(new StarDot
            {
                rt = img.rectTransform, img = img, depth = depth,
                pos = new Vector2(Random.Range(-0.5f, 0.5f) * AW, Random.Range(-0.5f, 0.5f) * AH),
                speed = Mathf.Lerp(6f, 45f, depth), phase = Random.value * 10f, freq = Random.Range(0.8f, 3f),
                baseA = Mathf.Lerp(0.35f, 1f, depth)
            });
        }
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime, t = Time.unscaledTime;
        Vector2 tilt = TiltInput.Value;
        foreach (var s in stars)
        {
            s.pos.y -= s.speed * dt;
            if (s.pos.y < -AH * 0.5f) { s.pos.y += AH; s.pos.x = Random.Range(-0.5f, 0.5f) * AW; }
            s.rt.anchoredPosition = s.pos - tilt * (40f * s.depth);
            var c = s.img.color;
            c.a = s.baseA * (0.55f + 0.45f * Mathf.Sin(t * s.freq + s.phase));
            s.img.color = c;
        }
        for (int i = 0; i < clouds.Count; i++)
            clouds[i].anchoredPosition = cloudBase[i] + new Vector2(Mathf.Sin(t * 0.07f + i * 2f) * 120f, Mathf.Cos(t * 0.05f + i) * 90f) - tilt * 20f;
    }
}
