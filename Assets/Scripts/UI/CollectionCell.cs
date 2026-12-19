using UnityEngine;
using UnityEngine.UI;

// Une case de l'album (prefab Assets/Prefabs/CollectionCell.prefab) :
// la carte si on la possède (avec le nombre d'exemplaires), sinon une silhouette "?" .
public class CollectionCell : MonoBehaviour
{
    public const float W = 264f, H = 370f;

    [SerializeField] RectTransform cardSlot;      // la carte possédée est créée ici
    [SerializeField] GameObject silhouette;       // carte pas encore découverte
    [SerializeField] Image silhouetteBorder;
    [SerializeField] Text silhouetteNumber;
    [SerializeField] Image[] silhouetteStars = new Image[5];
    [SerializeField] GameObject countBadge;
    [SerializeField] Text countText;
    [SerializeField] GameObject hyperBadge;       // petite étiquette « HYPER » : on possède la version Hyper de cette carte
    [SerializeField] JuicyButton button;

    public RectTransform rt => (RectTransform)transform;
    CardView cv;

    // hyperAlbum : album secret HYPER (seule la version Hyper compte)
    public void Setup(CardDef card, CardView cardPrefab, System.Action onClick, bool hyperAlbum = false)
    {
        var d = Save.Data;
        int count = d.counts[card.id], prism = d.prismCounts[card.id], hyper = d.hyperCounts[card.id];
        int total = hyperAlbum ? hyper : count + prism + hyper;
        bool owned = total > 0;
        // Toujours la meilleure version possédée : la Hyper si on l'a
        bool showHyper = hyper > 0;

        silhouette.SetActive(!owned);
        countBadge.SetActive(total > 1);
        hyperBadge.SetActive(owned && showHyper && !hyperAlbum);   // inutile dans le filtre HYPER : elles le sont toutes
        // Case réutilisée (réserve de CollectionScreen) : on garde sa carte et on la reconfigure au lieu d'en recréer une
        if (cv != null) cv.gameObject.SetActive(owned);
        if (owned)
        {
            if (cv == null) { cv = CardView.Spawn(cardPrefab, cardSlot, card, !showHyper && prism > 0, true, showHyper); cv.rt.localScale = Vector3.one * (W / CardView.W); }
            else { cv.Setup(card, !showHyper && prism > 0, true, showHyper); cv.name = "Card_" + card.name; }
            countText.text = "x" + total;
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
                silhouetteStars[k].rectTransform.anchoredPosition = new Vector2((k - r * 0.5f) * 30f, H * 0.5f - 40f);
            }
        }
        button.onClick = onClick;
    }
}
