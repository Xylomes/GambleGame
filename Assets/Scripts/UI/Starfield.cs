using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Fond animé : dégradé et nuages de nébuleuse (placés dans la scène),
// + étoiles qui scintillent et défilent (avec parallaxe), créées au lancement à des positions au hasard.
public class Starfield : MonoBehaviour
{
    [SerializeField] RectTransform starsRoot;        // les étoiles sont créées ici
    [SerializeField] RectTransform[] cloudRects;      // nuages de la scène (bougent doucement)
    [SerializeField] int starCount = 160;
    [SerializeField] Material bigStarMaterial;        // matériau HDR des grosses étoiles (bloom)

    class StarDot { public RectTransform rt; public Image img; public Vector2 pos; public float speed, phase, freq, baseA, depth; }

    const float AW = 1500f, AH = 2500f;
    readonly List<StarDot> stars = new List<StarDot>();
    readonly List<RectTransform> clouds = new List<RectTransform>();
    readonly List<Vector2> cloudBase = new List<Vector2>();

    void Awake()
    {
        foreach (var c in cloudRects) { clouds.Add(c); cloudBase.Add(c.anchoredPosition); }
        var rt = starsRoot != null ? starsRoot : (RectTransform)transform;
        for (int i = 0; i < starCount; i++)
        {
            float depth = Random.value; depth *= depth;
            bool big = depth > 0.75f;
            float size = Mathf.Lerp(3f, 11f, depth) * (big ? 3.2f : 1f);
            var img = Gui.Img("Star", rt, big ? Proc.Sparkle : Proc.Circle, Color.white);
            img.rectTransform.sizeDelta = Vector2.one * size;
            if (big) img.material = bigStarMaterial != null ? bigStarMaterial : Proc.Hdr(2f); // les grosses étoiles scintillent avec le bloom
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
            // Scintillement via l'alpha du CanvasRenderer : ne reconstruit pas la forme (changer .color la reconstruirait à chaque image)
            s.img.canvasRenderer.SetAlpha(s.baseA * (0.55f + 0.45f * Mathf.Sin(t * s.freq + s.phase)));
        }
        for (int i = 0; i < clouds.Count; i++)
            clouds[i].anchoredPosition = cloudBase[i] + new Vector2(Mathf.Sin(t * 0.07f + i * 2f) * 120f, Mathf.Cos(t * 0.05f + i) * 90f) - tilt * 20f;
    }
}
