using UnityEngine;
using UnityEngine.UI;

// Affichage d'une carte (recto + verso), avec retournement, holo et reflet qui suivent l'inclinaison.
// La mise en page est dans le prefab Assets/Prefabs/Card.prefab ; Setup() y met les infos de la carte.
public class CardView : MonoBehaviour
{
    public const float W = 500f, H = 700f;

    [HideInInspector] public CardDef card;
    [HideInInspector] public bool prismatic, faceUp;
    [HideInInspector] public Vector2 extraTilt;  // inclinaison ajoutée à la main (drag dans la vue détail)
    public bool useInputTilt = true;             // suit l'inclinaison du téléphone

    [Header("Structure")]
    public RectTransform flipper;
    public RectTransform front, back;
    public GameObject newBadge;

    [Header("Recto")]
    [SerializeField] Image glow;
    [SerializeField] Image frame, inner, artBorder;
    [SerializeField] RawImage art;
    [SerializeField] Text nameText, rarityText, flavorText, setText, numberText;
    [SerializeField] Image[] stars = new Image[5];   // une étoile par niveau de rareté
    [SerializeField] RawImage holo;
    [SerializeField] Image shine;

    [Header("Verso")]
    [SerializeField] Text logoText;
    [SerializeField] Image emblem, backTint;

    float ambientGlow, seed;

    public RectTransform rt => (RectTransform)transform;

    // Crée une carte à partir du prefab
    public static CardView Spawn(CardView prefab, Transform parent, CardDef card, bool prismatic, bool faceUp)
    {
        var cv = Instantiate(prefab, parent, false);
        cv.name = "Card_" + card.name;
        cv.Setup(card, prismatic, faceUp);
        return cv;
    }

    public void Setup(CardDef c, bool prism, bool up)
    {
        card = c; prismatic = prism; seed = Random.value * 10f;
        int r = (int)card.rarity;
        Color rc = RarityInfo.GetColor(card.rarity);

        glow.color = new Color(rc.r, rc.g, rc.b, 0f);
        ambientGlow = r >= 2 ? new[] { 0.2f, 0.35f, 0.55f }[r - 2] : 0f;
        if (prismatic) ambientGlow = Mathf.Max(ambientGlow, 0.4f);

        // ---------- Recto ----------
        frame.color = prismatic ? Color.white : rc;
        frame.material = (r >= (int)Rarity.Supernova || prismatic) ? Proc.Hdr(1.45f) : null; // le cadre lui-même brille
        inner.color = Color.Lerp(new Color(0.03f, 0.03f, 0.08f), rc, 0.12f);
        artBorder.color = Color.Lerp(rc, Color.black, 0.45f);
        Proc.RequestArt(card, art); // générée tout de suite si possible, sinon dans les frames suivantes

        nameText.text = card.name;
        for (int k = 0; k < stars.Length; k++)
        {
            bool on = k <= r;
            stars[k].gameObject.SetActive(on);
            if (!on) continue;
            stars[k].color = rc;
            stars[k].rectTransform.anchoredPosition = new Vector2((k - r * 0.5f) * 40f, 0f);
            stars[k].material = r >= (int)Rarity.Stellaire ? Proc.Hdr(1.5f + 0.4f * r) : null;
        }
        rarityText.text = RarityInfo.Name(card.rarity).ToUpper() + (prismatic ? "  ·  PRISMATIQUE" : "");
        rarityText.color = rc;
        flavorText.text = card.flavor;
        setText.text = CardDatabase.SetName;
        numberText.text = card.Number.ToString("00") + "/" + CardDatabase.Count;

        // Holo (Nébuleuse, Supernova, Prismatique) et reflet (Stellaire et plus)
        holo.color = new Color(1f, 1f, 1f, prismatic ? 0.3f : 0.18f);
        holo.enabled = r >= (int)Rarity.Nebuleuse || prismatic;
        shine.color = new Color(1f, 1f, 1f, prismatic ? 0.5f : 0.15f + 0.1f * r);
        shine.material = Proc.Hdr(1.6f + 0.3f * r); // le reflet scintille
        shine.enabled = r >= (int)Rarity.Stellaire || prismatic;

        // ---------- Verso ----------
        logoText.text = CardDatabase.SetName;
        SetBackTint(Color.white, 0f);

        newBadge.SetActive(false);
        SetFace(up);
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
        if (card == null) return;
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
