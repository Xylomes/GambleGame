using UnityEngine;
using UnityEngine.UI;

// Le booster : un sachet avec un bord dentelé en haut qu'on déchire
public class PackView : MonoBehaviour
{
    public const float W = 480f, H = 680f;
    const float BodyH = H - 110f;

    public RectTransform rt, body, top, bottom;
    Image tearLine, shine;
    float tear;

    public static PackView Create(Transform parent)
    {
        var rt = Gui.Rect("Pack", parent);
        rt.sizeDelta = new Vector2(W, H);
        var pv = rt.gameObject.AddComponent<PackView>();
        pv.rt = rt;
        pv.Build();
        return pv;
    }

    void Build()
    {
        var shadow = Gui.Img("Shadow", rt, Proc.Rounded, new Color(0f, 0f, 0f, 0.4f));
        shadow.rectTransform.Place(12f, -30f, W, H - 60f);

        var bodyImg = Gui.Img("Body", rt, Proc.Rounded, Color.white, true);
        body = bodyImg.rectTransform;
        body.Place(0f, 0f, W, BodyH);
        body.gameObject.AddComponent<Mask>().showMaskGraphic = true;

        var art = Gui.Raw("Art", body, Proc.PackArt, Color.white);
        art.rectTransform.Stretch();
        var emGlow = Gui.Img("EmblemGlow", body, Proc.Glow, new Color(1f, 0.8f, 1f, 0.55f));
        emGlow.rectTransform.Place(0f, -30f, 420f, 420f);
        var em = Gui.Img("Emblem", body, Proc.Sparkle, Color.white);
        em.rectTransform.Place(0f, -30f, 230f, 230f);
        em.gameObject.AddComponent<Spinner>().speed = 25f;
        em.material = Proc.Hdr(2.2f);

        var title = Gui.Txt("Title", body, "CIEL\nPROFOND", 72, Color.white);
        title.rectTransform.Place(0f, 150f, W, 200f);
        title.lineSpacing = 0.85f;
        title.Shadowed(4f, 0.6f);
        var sub = Gui.Txt("Sub", body, "BOOSTER  ·  5 CARTES", 26, new Color(1f, 1f, 1f, 0.85f));
        sub.rectTransform.Place(0f, -230f, W, 40f);

        shine = Gui.Img("Shine", body, Proc.Shine, new Color(1f, 1f, 1f, 0.35f));
        shine.rectTransform.Place(0f, 0f, 140f, 1100f);
        shine.rectTransform.localEulerAngles = new Vector3(0f, 0f, -25f);
        shine.material = Proc.Hdr(1.8f);

        top = Crimp("Top", H * 0.5f - 30f);
        bottom = Crimp("Bottom", -H * 0.5f + 30f);

        tearLine = Gui.Img("TearLine", body, null, new Color(1f, 1f, 0.85f));
        tearLine.material = Proc.Hdr(3f); // la déchirure brille
        var tl = tearLine.rectTransform;
        tl.anchorMin = tl.anchorMax = new Vector2(0f, 1f);
        tl.pivot = new Vector2(0f, 1f);
        tl.anchoredPosition = Vector2.zero;
        tl.sizeDelta = new Vector2(0f, 10f);
    }

    RectTransform Crimp(string n, float y)
    {
        var raw = Gui.Raw(n, rt, Proc.Crimp, new Color(0.85f, 0.8f, 1f));
        raw.uvRect = new Rect(0f, 0f, 14f, 1f);
        return raw.rectTransform.Place(0f, y, W - 10f, 60f);
    }

    // t de 0 à 1 : avancée de la déchirure
    public void SetTear(float t)
    {
        tear = t;
        tearLine.rectTransform.sizeDelta = new Vector2(W * t, 10f);
    }

    // Position (monde) du bout de la déchirure, pour y faire jaillir des étincelles
    public Vector3 TearPoint => body.TransformPoint(new Vector3(-W * 0.5f + W * tear, BodyH * 0.5f, 0f));

    void Update()
    {
        shine.rectTransform.anchoredPosition = new Vector2(Mathf.Repeat(Time.time * 260f, 1400f) - 700f, 0f);
    }
}
