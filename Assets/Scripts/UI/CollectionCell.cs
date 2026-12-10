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
    [SerializeField] JuicyButton button;

    public RectTransform rt => (RectTransform)transform;

    public void Setup(CardDef card, CardView cardPrefab, System.Action onClick)
    {
        var d = Save.Data;
        int count = d.counts[card.id], prism = d.prismCounts[card.id];
        bool owned = count + prism > 0;

        silhouette.SetActive(!owned);
        countBadge.SetActive(count + prism > 1);
        if (owned)
        {
            var cv = CardView.Spawn(cardPrefab, cardSlot, card, prism > 0, true);
            cv.rt.localScale = Vector3.one * (W / CardView.W);
            countText.text = "x" + (count + prism);
        }
        else
        {
            Color rc = RarityInfo.GetColor(card.rarity);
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
