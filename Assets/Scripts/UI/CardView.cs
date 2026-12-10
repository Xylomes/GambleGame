using UnityEngine;
using UnityEngine.UI;

// Affichage d'une carte (recto + verso), avec retournement, holo et reflet qui suivent l'inclinaison
public class CardView : MonoBehaviour
{
    public const float W = 500f, H = 700f;

    public CardDef card;
    public bool prismatic, faceUp;
    public RectTransform rt, flipper, front, back;
    public GameObject newBadge;
    public Vector2 extraTilt;          // inclinaison ajoutée à la main (drag dans la vue détail)
    public bool useInputTilt = true;   // suit l'inclinaison du téléphone

    Image glow, frame, backTint, emblem;
    RawImage holo;
    Image shine;
    float ambientGlow, seed;

    public static CardView Create(Transform parent, CardDef card, bool prismatic, bool faceUp)
    {
        var rt = Gui.Rect("Card_" + card.name, parent);
        rt.sizeDelta = new Vector2(W, H);
        var cv = rt.gameObject.AddComponent<CardView>();
        cv.rt = rt; cv.card = card; cv.prismatic = prismatic; cv.seed = Random.value * 10f;
        cv.Build();
        cv.SetFace(faceUp);
        return cv;
    }

    void Build()
    {
        int r = (int)card.rarity;
        Color rc = RarityInfo.GetColor(card.rarity);

        // Halo derrière la carte
        glow = Gui.Img("Glow", rt, Proc.Glow, new Color(rc.r, rc.g, rc.b, 0f));
        glow.rectTransform.Place(0f, 0f, W * 1.6f, H * 1.45f);
        glow.material = Proc.Hdr(2.2f); // halo qui déclenche le bloom
        ambientGlow = r >= 2 ? new[] { 0.2f, 0.35f, 0.55f }[r - 2] : 0f;
        if (prismatic) ambientGlow = Mathf.Max(ambientGlow, 0.4f);

        flipper = Gui.Rect("Flipper", rt).Stretch();
        var shadow = Gui.Img("Shadow", flipper, Proc.Rounded, new Color(0f, 0f, 0f, 0.45f));
        shadow.rectTransform.Stretch(-4f, -22f, -4f, 10f);

        // ---------- RECTO ----------
        frame = Gui.Img("Front", flipper, Proc.Rounded, prismatic ? Color.white : rc);
        front = frame.rectTransform; front.Stretch();
        if (r >= (int)Rarity.Supernova || prismatic) frame.material = Proc.Hdr(1.45f); // le cadre lui-même brille
        front.gameObject.AddComponent<Mask>().showMaskGraphic = true;

        var inner = Gui.Img("Inner", front, Proc.Rounded, Color.Lerp(new Color(0.03f, 0.03f, 0.08f), rc, 0.12f));
        inner.rectTransform.Stretch(14f, 14f, 14f, 14f);

        var artBorder = Gui.Img("ArtBorder", front, null, Color.Lerp(rc, Color.black, 0.45f));
        artBorder.rectTransform.Top(30f, 410f, 30f);
        var art = Gui.Raw("Art", artBorder.transform, null, Color.white);
        art.rectTransform.Stretch(5f, 5f, 5f, 5f);
        Proc.RequestArt(card, art); // générée tout de suite si possible, sinon dans les frames suivantes

        var nameTxt = Gui.Txt("Name", front, card.name, 42, Color.white);
        nameTxt.rectTransform.Top(448f, 60f, 24f);
        nameTxt.resizeTextForBestFit = true; nameTxt.resizeTextMinSize = 24; nameTxt.resizeTextMaxSize = 42;
        nameTxt.horizontalOverflow = HorizontalWrapMode.Wrap; nameTxt.verticalOverflow = VerticalWrapMode.Truncate;
        nameTxt.Shadowed(3f, 0.7f);

        var row = Gui.Rect("RarityStars", front).Top(510f, 40f, 0f);
        for (int k = 0; k <= r; k++)
        {
            var st = Gui.Img("Star", row, Proc.Sparkle, rc);
            st.rectTransform.Place((k - r * 0.5f) * 40f, 0f, 44f, 44f);
            if (r >= (int)Rarity.Stellaire) st.material = Proc.Hdr(1.5f + 0.4f * r);
        }

        var rarityTxt = Gui.Txt("Rarity", front, RarityInfo.Name(card.rarity).ToUpper() + (prismatic ? "  ·  PRISMATIQUE" : ""), 24, rc);
        rarityTxt.rectTransform.Top(550f, 34f, 0f);

        var flavor = Gui.Txt("Flavor", front, card.flavor, 21, new Color(0.8f, 0.82f, 0.95f, 0.85f), TextAnchor.UpperCenter, FontStyle.Italic);
        flavor.rectTransform.Top(586f, 68f, 40f);

        var setTxt = Gui.Txt("Set", front, CardDatabase.SetName, 17, new Color(1f, 1f, 1f, 0.45f), TextAnchor.MiddleLeft);
        var sr = setTxt.rectTransform; sr.anchorMin = Vector2.zero; sr.anchorMax = new Vector2(1f, 0f); sr.pivot = new Vector2(0.5f, 0f);
        sr.offsetMin = new Vector2(34f, 16f); sr.offsetMax = new Vector2(-34f, 40f);
        var numTxt = Gui.Txt("Number", front, card.Number.ToString("00") + "/" + CardDatabase.Count, 17, new Color(1f, 1f, 1f, 0.45f), TextAnchor.MiddleRight);
        var nr = numTxt.rectTransform; nr.anchorMin = Vector2.zero; nr.anchorMax = new Vector2(1f, 0f); nr.pivot = new Vector2(0.5f, 0f);
        nr.offsetMin = new Vector2(34f, 16f); nr.offsetMax = new Vector2(-34f, 40f);

        // Holo (Nébuleuse, Supernova, Prismatique) et reflet (Stellaire et plus)
        holo = Gui.Raw("Holo", front, Proc.Holo, new Color(1f, 1f, 1f, prismatic ? 0.3f : 0.18f));
        holo.rectTransform.Stretch();
        holo.enabled = r >= (int)Rarity.Nebuleuse || prismatic;

        shine = Gui.Img("Shine", front, Proc.Shine, new Color(1f, 1f, 1f, prismatic ? 0.5f : 0.15f + 0.1f * r));
        shine.rectTransform.Place(0f, 0f, 170f, 1300f);
        shine.rectTransform.localEulerAngles = new Vector3(0f, 0f, 22f);
        shine.material = Proc.Hdr(1.6f + 0.3f * r); // le reflet scintille
        shine.enabled = r >= (int)Rarity.Stellaire || prismatic;

        // ---------- VERSO ----------
        var backImg = Gui.Img("Back", flipper, Proc.Rounded, new Color(0.55f, 0.6f, 0.95f));
        back = backImg.rectTransform; back.Stretch();
        back.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        var pattern = Gui.Raw("Pattern", back, Proc.CardBack, Color.white);
        pattern.rectTransform.Stretch(12f, 12f, 12f, 12f);
        var emGlow = Gui.Img("EmblemGlow", back, Proc.Glow, new Color(0.7f, 0.6f, 1f, 0.45f));
        emGlow.rectTransform.Place(0f, 20f, 420f, 420f);
        emblem = Gui.Img("Emblem", back, Proc.Sparkle, new Color(1f, 1f, 1f, 0.9f));
        emblem.rectTransform.Place(0f, 20f, 260f, 260f);
        var logo = Gui.Txt("Logo", back, CardDatabase.SetName, 34, new Color(1f, 1f, 1f, 0.85f));
        logo.rectTransform.Place(0f, -240f, W, 60f);
        backTint = Gui.Img("Tint", back, Proc.Rounded, new Color(1f, 1f, 1f, 0f));
        backTint.rectTransform.Stretch();

        // ---------- Badge NOUVEAU (ne se retourne pas avec la carte) ----------
        var badge = Gui.Img("NewBadge", rt, Proc.Rounded, new Color(1f, 0.85f, 0.2f));
        badge.pixelsPerUnitMultiplier = 1.2f;
        badge.rectTransform.Place(W * 0.5f - 70f, H * 0.5f - 10f, 230f, 72f);
        badge.rectTransform.localEulerAngles = new Vector3(0f, 0f, -12f);
        var bt = Gui.Txt("Text", badge.transform, "NOUVEAU", 34, new Color(0.3f, 0.12f, 0.05f));
        bt.rectTransform.Stretch();
        newBadge = badge.gameObject;
        newBadge.SetActive(false);
    }

    public void SetFace(bool up)
    {
        faceUp = up;
        front.gameObject.SetActive(up);
        back.gameObject.SetActive(!up);
        if (!up) SetGlow(0f);
    }

    // Retournement : la carte s'écrase horizontalement, change de face, puis revient avec un rebond
    public void Flip(float duration, System.Action onMid = null, System.Action onDone = null)
    {
        Sfx.Flip();
        Tween.Run(flipper, Tween.ChScale, duration * 0.5f, Ease.InQuad,
            k => flipper.localScale = new Vector3(1f - k, 1f + k * 0.08f, 1f),
            () =>
            {
                SetFace(!faceUp);
                onMid?.Invoke();
                Tween.Run(flipper, Tween.ChScale, duration * 0.5f, Ease.OutBack,
                    k => flipper.localScale = new Vector3(k, 1.08f - 0.08f * k, 1f), onDone);
            });
    }

    public void SetGlow(float a) { var c = glow.color; c.a = a; glow.color = c; }

    public void SetBackTint(Color c, float a) { c.a = a; backTint.color = c; }

    void Update()
    {
        float t = Time.time + seed;
        if (faceUp)
        {
            Vector2 tilt = extraTilt + (useInputTilt ? TiltInput.Value : Vector2.zero);
            if (holo.enabled) holo.uvRect = new Rect(tilt.x * 0.5f + t * 0.03f, tilt.y * 0.5f, 1.3f, 1.3f);
            if (shine.enabled) shine.rectTransform.anchoredPosition = new Vector2(tilt.x * 420f + Mathf.Sin(t * 0.6f) * 50f, tilt.y * 100f);
            if (prismatic) frame.color = Color.HSVToRGB(Mathf.Repeat(t * 0.12f, 1f), 0.4f, 1f);
            if (ambientGlow > 0f) SetGlow(ambientGlow * (0.75f + 0.25f * Mathf.Sin(t * 2.5f)));
        }
        else
        {
            emblem.rectTransform.localEulerAngles = new Vector3(0f, 0f, t * 15f);
        }
    }
}
