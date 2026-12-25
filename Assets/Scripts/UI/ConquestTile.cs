using UnityEngine;
using UnityEngine.UI;

// Petite carte de Conquête (prefab Assets/Prefabs/ConquestTile.prefab) : photo, nom, points (doré), prix (bleu, dans la main) et icône de son type.
// L'icône est toujours à gauche, sous le premier rond : elle reste visible quand les cartes se chevauchent.
public class ConquestTile : MonoBehaviour
{
    [SerializeField] Image border;
    [SerializeField] RawImage photo;
    [SerializeField] Text nameText, powerText, costText;
    [SerializeField] GameObject costBadge;
    [SerializeField] Image powerBadge, costImage, typeIcon;
    [SerializeField] Sprite[] typeIcons;   // dans l'ordre de CardDatabase.Kinds (0 = vide)
    [SerializeField] GameObject shade;     // carte trop chère : assombrie
    [SerializeField] GameObject explodedMark;
    [SerializeField] Color bonusColor = new Color(0.48f, 0.85f, 0.64f), malusColor = new Color(1f, 0.48f, 0.38f);   // points augmentés ou baissés
    [SerializeField] Color costColor = new Color(0.18f, 0.48f, 0.88f);
    [Header("Hyper Supernova : contour blanc à flammes bleues et étiquette (sinon on la confond avec une Lunaire, bleu ciel)")]
    [SerializeField] GameObject hyperMark;
    [SerializeField] Image hyperHalo;
    public JuicyButton button;

    public RectTransform rt => (RectTransform)transform;
    public ConquestCard Card { get; private set; }
    bool hidden;
    public Sprite IconOf(int kind) => typeIcons[kind];

    // power = points à afficher ; cost = prix (-1 = carte posée, pas de prix) ; hide = carte du boss cachée par le brouillard : un « ? »
    public void Show(ConquestCard c, int power, int cost = -1, bool playable = true, bool selected = false, bool hide = false)
    {
        gameObject.SetActive(c != null);
        if (c == null) { Card = null; return; }
        var def = c.card.card;
        if (Card != c || hidden != hide)
        {
            if (hide) { Proc.ForgetArt(photo); Proc.Preload(def); photo.texture = null; photo.color = new Color(0.1f, 0.1f, 0.16f); }
            else Proc.RequestArt(def, photo);
            nameText.text = hide ? "?" : def.name;
            typeIcon.sprite = typeIcons[def.kind];
            typeIcon.transform.parent.gameObject.SetActive(!hide);
            if (Card == c) Tween.Punch(rt, 0.25f, 0.4f);   // elle se dévoile
            hidden = hide;
        }
        Card = c;
        hyperMark.SetActive(c.card.hyper && !hide);   // cachée par le brouillard : ne rien trahir
        border.color = selected ? Color.white : hide ? Gui.Mute : c.card.Color;
        Crop(def.ratio, 0.5f);
        bool inHand = cost >= 0;
        var p = powerBadge.rectTransform;   // à droite dans la main (le prix est à gauche), à gauche sur un lieu
        p.anchorMin = p.anchorMax = new Vector2(inHand ? 1f : 0f, 1f);
        p.anchoredPosition = new Vector2(inHand ? -Mathf.Abs(p.anchoredPosition.x) : Mathf.Abs(p.anchoredPosition.x), p.anchoredPosition.y);
        powerText.text = hide ? "?" : power.ToString();
        powerBadge.color = hide ? Gui.Mute : power > c.Base ? bonusColor : power < c.Base ? malusColor : Gui.Gold;
        costBadge.SetActive(inHand);
        costText.text = cost.ToString();
        costImage.color = cost < c.Cost ? bonusColor : costColor;   // moins chère grâce au Berceau
        explodedMark.SetActive(c.exploded);
        shade.SetActive(!playable);
    }

    void Update()
    {
        if (hyperMark.activeSelf) hyperHalo.canvasRenderer.SetAlpha(0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 4f));   // les flammes respirent
    }

    // Remplit la case sans déformer la photo
    void Crop(float ratio, float y)
    {
        var r = photo.rectTransform.rect;
        float a = ratio / Mathf.Max(0.01f, r.width / Mathf.Max(1f, r.height));
        photo.uvRect = a > 1f ? new Rect((1f - 1f / a) / 2f, 0f, 1f / a, 1f) : new Rect(0f, (1f - a) * y, 1f, a);
    }
}
