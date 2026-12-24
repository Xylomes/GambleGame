using UnityEngine;
using UnityEngine.UI;

// Petits raccourcis pour construire l'interface par code
public static class Gui
{
    // Gold, Ivory et Ink changent avec la palette choisie dans les Réglages (Palette)
    public static Color Gold = new Color(0.937f, 0.733f, 0.333f);              // action principale, sélection
    public static string GoldHex => "#" + ColorUtility.ToHtmlStringRGB(Gold);   // pour <color=...>
    public static readonly Color Surface = new Color(0.165f, 0.175f, 0.225f);   // boutons secondaires
    public static readonly Color Grey = new Color(0.095f, 0.10f, 0.135f);       // boutons neutres ou inactifs
    public static Color Ivory = new Color(0.957f, 0.941f, 0.902f), Ink = new Color(0.10f, 0.07f, 0.02f);   // texte clair / texte sur fond clair
    public static readonly Color Mute = new Color(0.70f, 0.71f, 0.75f);          // texte secondaire

    static Font font;
    public static Font Font { get { if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); return font; } }

    // Photo coupée au carré, sans déformation (pastilles rondes)
    public static void CropSquare(this RawImage img, Texture t)
    {
        img.texture = t;
        if (t == null) return;
        float a = t.width / (float)t.height;
        img.uvRect = a > 1f ? new Rect((1f - 1f / a) / 2f, 0f, 1f / a, 1f) : new Rect(0f, (1f - a) / 2f, 1f, a);
    }

    public static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5; // UI
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    // Étire le rect sur tout son parent, avec des marges (négatives = plus grand)
    public static RectTransform Stretch(this RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom); rt.offsetMax = new Vector2(-right, -top);
        return rt;
    }

    // Place le rect à une position / taille, par rapport à une ancre (0.5,0.5 = centre du parent)
    public static RectTransform Place(this RectTransform rt, float x, float y, float w, float h, float ax = 0.5f, float ay = 0.5f)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(ax, ay); rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    // Bande horizontale collée en haut du parent
    public static RectTransform Top(this RectTransform rt, float top, float height, float side)
    {
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(side, -(top + height)); rt.offsetMax = new Vector2(-side, -top);
        return rt;
    }

    public static Image Img(string name, Transform parent, Sprite sprite, Color color, bool raycast = false)
    {
        var img = Rect(name, parent).gameObject.AddComponent<Image>();
        img.sprite = sprite; img.color = color; img.raycastTarget = raycast;
        if (sprite != null && sprite.border.sqrMagnitude > 0f) img.type = Image.Type.Sliced;
        return img;
    }

    public static RawImage Raw(string name, Transform parent, Texture tex, Color color)
    {
        var raw = Rect(name, parent).gameObject.AddComponent<RawImage>();
        raw.texture = tex; raw.color = color; raw.raycastTarget = false;
        return raw;
    }

    public static Text Txt(string name, Transform parent, string s, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
    {
        var t = Rect(name, parent).gameObject.AddComponent<Text>();
        t.font = Font; t.text = s; t.fontSize = size; t.color = color; t.alignment = anchor; t.fontStyle = style;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    public static T Shadowed<T>(this T g, float dist = 4f, float alpha = 0.6f) where T : Graphic
    {
        var s = g.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0f, 0f, alpha);
        s.effectDistance = new Vector2(dist, -dist);
        return g;
    }

    // Gros bouton arrondi avec une "lèvre" en dessous et un reflet
    public static JuicyButton Button(Transform parent, string text, Color color, float w, float h, int fontSize = 52)
    {
        var rt = Rect("Btn_" + text, parent);
        rt.sizeDelta = new Vector2(w, h);
        var lip = Img("Lip", rt, Proc.Rounded, Color.Lerp(color, Color.black, 0.45f));
        lip.rectTransform.Stretch(0, -12, 0, 12);
        var bg = Img("Bg", rt, Proc.Rounded, color, true);
        bg.rectTransform.Stretch();
        var hl = Img("Highlight", bg.transform, Proc.Rounded, new Color(1f, 1f, 1f, 0.18f));
        hl.pixelsPerUnitMultiplier = 1.6f;
        var hr = hl.rectTransform;
        hr.anchorMin = new Vector2(0f, 0.5f); hr.anchorMax = Vector2.one;
        hr.offsetMin = new Vector2(10f, 0f); hr.offsetMax = new Vector2(-10f, -8f);
        var label = Txt("Label", rt, text, fontSize, Color.white);
        label.rectTransform.Stretch();
        label.Shadowed(3f, 0.5f);
        var b = rt.gameObject.AddComponent<JuicyButton>();
        b.bg = bg; b.lip = lip; b.label = label;
        return b;
    }

    // Compteur de poussière d'étoile en haut à droite
    public static Text DustCounter(RectTransform parent)
    {
        var pill = Img("Dust", parent, Proc.Rounded, new Color(0f, 0f, 0f, 0.45f));
        pill.pixelsPerUnitMultiplier = 1.1f;
        pill.rectTransform.Place(-150f, -70f, 250f, 80f, 1f, 1f);
        var icon = Img("Icon", pill.transform, Proc.Sparkle, new Color(1f, 0.85f, 0.4f));
        icon.rectTransform.Place(-85f, 0f, 70f, 70f);
        icon.gameObject.AddComponent<Spinner>().speed = 40f;
        var t = Txt("Value", pill.transform, "0", 40, Color.white, TextAnchor.MiddleRight);
        t.rectTransform.Stretch(60f, 0f, 25f, 0f);
        return t;
    }
}
