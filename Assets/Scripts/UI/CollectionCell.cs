using UnityEngine;
using UnityEngine.UI;

// Une case de l'album (prefab Assets/Prefabs/CollectionCell.prefab) :
// la carte si on la possède (avec le nombre d'exemplaires), sinon une silhouette "?" ;
// en dessous, un bandeau de la couleur de sa rareté (caché sur les étagères, déjà rangées par rareté).
public class CollectionCell : MonoBehaviour
{
    public const float W = 264f, StripH = 50f, H = CardH + StripH;   // carte + bandeau de rareté
    const float CardH = 370f;

    [SerializeField] RectTransform cardSlot;      // la carte possédée est créée ici
    [SerializeField] GameObject silhouette;       // carte pas encore découverte
    [SerializeField] Image silhouetteBorder;
    [SerializeField] Text silhouetteNumber;
    [SerializeField] Image[] silhouetteStars = new Image[5];
    [SerializeField] GameObject countBadge;
    [SerializeField] Text countText;
    [SerializeField] GameObject hyperBadge;       // petite étiquette « HYPER » : on possède la version Hyper de cette carte
    [SerializeField] GameObject masterFrame;      // cadre doré : Save.MasterCount exemplaires ou plus
    [SerializeField] Image rarityStrip;           // bandeau sous la carte : plein si on a la carte, sombre sinon
    [SerializeField] Text rarityText;
    [SerializeField] JuicyButton button;

    public RectTransform rt => (RectTransform)transform;
    CardView cv;

    // hyperAlbum : album secret HYPER (seule la version Hyper compte) ; normalOnly : filtre Supernova (la Hyper ne compte pas : « ? » si on n'a qu'elle)
    public void Setup(CardDef card, CardView cardPrefab, System.Action onClick, bool hyperAlbum = false, bool strip = true, bool normalOnly = false)
    {
        var d = Save.Data;
        int count = d.counts[card.id], prism = d.prismCounts[card.id], hyper = d.hyperCounts[card.id];
        int total = hyperAlbum ? hyper : normalOnly ? count + prism : count + prism + hyper;
        bool owned = total > 0;
        // La meilleure version possédée (la Hyper si on l'a), sauf dans le filtre Supernova
        bool showHyper = hyper > 0 && !normalOnly;
        int copies = hyperAlbum ? hyper : count + prism;   // pastille « x2 » : les Hyper ne sont comptées que dans le filtre HYPER

        rarityStrip.gameObject.SetActive(strip);
        bool hyperStrip = hyperAlbum || showHyper;
        Color stripColor = hyperStrip ? RarityInfo.HyperColor : RarityInfo.GetColor(card.rarity);
        rarityStrip.color = owned ? stripColor : Gui.Grey;
        rarityText.color = owned ? Gui.Ink : stripColor;
        rarityText.text = hyperStrip ? "HYPER SUPERNOVA" : RarityInfo.Name(card.rarity).ToUpper();

        silhouette.SetActive(!owned);
        countBadge.SetActive(copies > 1);
        masterFrame.SetActive(owned && Save.Mastered(card.id));
        hyperBadge.SetActive(owned && showHyper && !hyperAlbum);   // inutile dans le filtre HYPER : elles le sont toutes
        // Case réutilisée (réserve de CollectionScreen) : on garde sa carte et on la reconfigure au lieu d'en recréer une
        if (cv != null) cv.gameObject.SetActive(owned);
        if (owned)
        {
            if (cv == null) { cv = CardView.Spawn(cardPrefab, cardSlot, card, !showHyper && prism > 0, true, showHyper); cv.rt.localScale = Vector3.one * (W / CardView.W); }
            else { cv.Setup(card, !showHyper && prism > 0, true, showHyper); cv.name = "Card_" + card.name; }
            countText.text = "x" + copies;
        }
        else
        {
            Color rc = hyperAlbum ? RarityInfo.HyperColor : RarityInfo.GetColor(card.rarity);
            silhouetteBorder.color = new Color(rc.r, rc.g, rc.b, 0.3f);
            silhouetteNumber.text = "#" + card.setNumber.ToString("00");
            int r = (int)card.rarity;
            for (int k = 0; k < silhouetteStars.Length; k++)
            {
                bool on = k <= r;
                silhouetteStars[k].gameObject.SetActive(on);
                if (!on) continue;
                silhouetteStars[k].color = new Color(rc.r, rc.g, rc.b, 0.5f);
                silhouetteStars[k].rectTransform.anchoredPosition = new Vector2((k - r * 0.5f) * 30f, CardH * 0.5f - 40f);
            }
        }
        button.onClick = onClick;
    }
}
