using UnityEngine;
using UnityEngine.UI;

// Petite carte de Conquête (prefab Assets/Prefabs/ConquestTile.prefab) : photo, nom, force (doré) et prix (bleu, dans la main).
public class ConquestTile : MonoBehaviour
{
    [SerializeField] Image border;
    [SerializeField] RawImage photo;
    [SerializeField] Text nameText, powerText, costText;
    [SerializeField] GameObject costBadge;
    [SerializeField] Image powerBadge;
    [SerializeField] GameObject shade;   // carte trop chère : assombrie
    [SerializeField] Color bonusColor = new Color(0.48f, 0.85f, 0.64f);   // force augmentée par le lieu
    public JuicyButton button;

    public RectTransform rt => (RectTransform)transform;
    public ConquestCard Card { get; private set; }

    // power = force à afficher (avec le bonus du lieu) ; inHand = montre le prix
    public void Show(ConquestCard c, int power, bool inHand, bool playable)
    {
        gameObject.SetActive(c != null);
        if (c == null) { Card = null; return; }
        var def = c.card.card;
        if (Card != c) { Proc.RequestArt(def, photo); nameText.text = def.name; border.color = c.card.Color; }
        Card = c;
        Crop(def.ratio, def.kind == 7 ? 0.72f : 0.5f);   // astronautes : garder le visage
        powerText.text = power.ToString();
        powerBadge.color = power > c.Power ? bonusColor : Gui.Gold;
        costBadge.SetActive(inHand);
        costText.text = c.Cost.ToString();
        shade.SetActive(!playable);
    }

    // Remplit la case sans déformer la photo
    void Crop(float ratio, float y)
    {
        var r = photo.rectTransform.rect;
        float a = ratio / Mathf.Max(0.01f, r.width / Mathf.Max(1f, r.height));
        photo.uvRect = a > 1f ? new Rect((1f - 1f / a) / 2f, 0f, 1f / a, 1f) : new Rect(0f, (1f - a) * y, 1f, a);
    }
}
