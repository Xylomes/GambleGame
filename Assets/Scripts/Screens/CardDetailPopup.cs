using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Vue d'une carte en grand : on peut la faire pivoter au doigt, et créer les cartes manquantes avec la poussière.
// Mise en page : objet CollectionScreen/CardDetail de la scène (désactivé tant qu'il n'est pas ouvert).
[RequireComponent(typeof(CanvasGroup))]
public class CardDetailPopup : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField] Image dim;
    [SerializeField] RectTransform pop, tiltRoot;
    [SerializeField] Text info, dustText;
    [SerializeField] JuicyButton craftBtn;
    [SerializeField] CardView cardPrefab;
    [SerializeField] Card3DDisplay card3D;   // Supernova : la carte s'affiche en vraie 3D

    CardDef card;
    bool is3D;
    System.Action onChanged;
    bool changed, busy, dragging, closing;
    CanvasGroup cg;
    CardView cv;
    Vector2 tilt;

    // hyperAlbum : ouverte depuis le filtre HYPER de la collection (montre la version Hyper, ne se fabrique pas)
    public void Open(CardDef c, System.Action onChangedCallback, bool hyperAlbum = false)
    {
        card = c; onChanged = onChangedCallback;
        changed = busy = dragging = closing = false;
        tilt = Vector2.zero;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        cg = GetComponent<CanvasGroup>();
        cg.blocksRaycasts = true;

        var d = Save.Data;
        bool owned = hyperAlbum ? Save.OwnsHyper(card.id) : Save.Owned(card.id) > 0;
        // Version montrée : la meilleure qu'on possède (la Hyper si on l'a), et toujours la Hyper dans le filtre HYPER
        bool hyper = d.hyperCounts[card.id] > 0;
        showHyper = hyper || hyperAlbum;
        if (card3D != null) card3D.Detach();   // avant de détruire l'ancienne carte
        if (cv != null) Destroy(cv.gameObject);
        cv = CardView.Spawn(cardPrefab, tiltRoot, card, !hyper && d.prismCounts[card.id] > 0, false, hyper || hyperAlbum);
        tiltRoot.localScale = Vector3.one;
        tiltRoot.localEulerAngles = Vector3.zero;
        is3D = card.Is3D && card3D != null;
        if (is3D)
        {
            card3D.AttachTo(cv, false);   // face cachée ; se retourne juste après si on la possède
            card3D.Studio.SetSupernovaCracks(true);   // Supernova : éclairs orange sur le dos
        }

        craftBtn.gameObject.SetActive(!owned && !hyperAlbum);   // une Hyper ne se fabrique pas
        if (!owned)
        {
            int cost = RarityInfo.CraftCost[(int)card.rarity];
            craftBtn.label.text = "CRÉER  ·  " + cost + " poussière";
            craftBtn.SetColor(d.dust < cost ? Gui.Grey : Gui.Gold);
            craftBtn.RT.localScale = Vector3.one;
        }
        UpdateInfo();

        // Entrée : la carte grossit avec un rebond puis se retourne si on la possède
        cg.alpha = 0f;
        Tween.Fade(cg, 1f, 0.2f);
        pop.localScale = Vector3.one * 0.3f;
        Tween.Scale(pop, 1.25f, 0.5f, Ease.OutBack);
        if (owned)
        {
            var view = cv;
            System.Action burst = () => Juice.Burst(view.rt.position, RarityInfo.GetColor(card.rarity), 14, 600f, 0.5f, 28f, -300f);
            if (is3D) Tween.Delay(view, 0.12f, () => card3D.Flip(0.6f, burst, () => card3D.tapToFlip = true));
            else Tween.Delay(view, 0.12f, () => view.Flip(0.35f, burst));
        }
    }

    bool showHyper;   // la carte montrée est la version Hyper

    void UpdateInfo()
    {
        var d = Save.Data;
        string hex = ColorUtility.ToHtmlStringRGB(showHyper ? RarityInfo.HyperColor : RarityInfo.GetColor(card.rarity));
        string head = "<color=#" + hex + ">" + (showHyper ? "HYPER SUPERNOVA" : RarityInfo.Name(card.rarity).ToUpper()) + "</color>   ·   #"
                    + card.setNumber.ToString("00") + "/" + card.SetCount;
        if (showHyper && d.hyperCounts[card.id] == 0)
            info.text = head + "\nPas encore découverte  ·  seulement dans les boosters";
        else if (Save.Owned(card.id) > 0)
        {
            // toutes les versions possédées (la Hyper en bleu)
            string s = d.counts[card.id] > 0 || d.prismCounts[card.id] > 0 || d.hyperCounts[card.id] == 0 ? "Exemplaires : " + d.counts[card.id] : "";
            if (d.prismCounts[card.id] > 0) s += "   ·   Prismatiques : " + d.prismCounts[card.id];
            if (d.hyperCounts[card.id] > 0) s += (s.Length > 0 ? "   ·   " : "") + "<color=#8CD1FF>Hyper : " + d.hyperCounts[card.id] + "</color>";
            info.text = head + "\n" + s;
        }
        else info.text = head + "\nCarte pas encore découverte";
        dustText.text = d.dust.ToString();
    }

    // Bouton CRÉER (réglé dans l'Inspector)
    public void Craft()
    {
        if (busy) return;
        int cost = RarityInfo.CraftCost[(int)card.rarity];
        if (!Save.Craft(card))
        {
            craftBtn.Wiggle();
            Juice.Shake(0.15f);
            info.text = "<color=#FF6A6A>Pas assez de poussière d'étoile !</color>\n" + Save.Data.dust + " / " + cost;
            Tween.Punch(info.rectTransform, 0.15f, 0.3f);
            Tween.Delay(this, 1.6f, UpdateInfo);
            return;
        }

        busy = true;
        changed = true;
        dustText.text = Save.Data.dust.ToString();
        Tween.Scale(craftBtn.RT, 0f, 0.25f, Ease.InBack);
        Tween.Delay(this, 0.25f, () => craftBtn.gameObject.SetActive(false)); // à part : un appui sur le bouton ne peut pas l'annuler

        // Même anticipation que dans un booster, puis révélation
        int r = (int)card.rarity;
        Color rc = RarityInfo.GetColor(card.rarity);
        float antic = 0.5f + r * 0.2f;
        Sfx.Dust();
        Sfx.StartRiser(antic, 0.3f + 0.1f * r);
        Juice.Implode(cv.rt.position, rc, 14 + r * 8, 700f, antic);
        Tween.Run(cv, Tween.ChOther, antic, Ease.Linear, k =>
        {
            cv.rt.anchoredPosition = Random.insideUnitCircle * (k * k * (2 + r) * 4f);
            cv.SetGlow(k * 0.6f);
            cv.SetBackTint(rc, k * 0.5f);
            Juice.Shake(Time.deltaTime * k * 0.6f);
        }, () =>
        {
            cv.rt.anchoredPosition = Vector2.zero;
            System.Action reveal = () =>
            {
                cv.SetBackTint(rc, 0f);
                Sfx.StopRiser();
                Juice.RevealFX(cv.rt, card.rarity, false);
                cv.newBadge.SetActive(true);
                cv.newBadge.transform.localScale = Vector3.zero;
                Tween.Scale(cv.newBadge.transform, 1f, 0.6f, Ease.OutElastic, 0.1f);
            };
            if (is3D) card3D.Flip(0.6f, reveal, () => { busy = false; card3D.tapToFlip = true; UpdateInfo(); });
            else cv.Flip(0.34f, reveal, () => { busy = false; UpdateInfo(); });
        });
    }

    // ---------- Faire pivoter la carte au doigt ----------
    public void OnBeginDrag(PointerEventData e) { dragging = true; }
    public void OnDrag(PointerEventData e)
    {
        tilt += e.delta / GameManager.I.canvas.scaleFactor / 350f;
        tilt = Vector2.ClampMagnitude(tilt, 1f);
    }
    public void OnEndDrag(PointerEventData e) { dragging = false; }

    // Bouton FERMER (réglé dans l'Inspector)
    public void CloseButton() => Close();

    public void OnPointerClick(PointerEventData e)
    {
        if (e.dragging || busy) return;
        if (e.pointerCurrentRaycast.gameObject == dim.gameObject) Close();
    }

    void Update()
    {
        if (cv == null || is3D) return;   // la carte 3D gère elle-même sa rotation au doigt
        if (!dragging) tilt = Vector2.Lerp(tilt, Vector2.zero, 1f - Mathf.Exp(-5f * Time.deltaTime));
        cv.extraTilt = tilt * 0.3f;   // reflets qui suivent la carte (à 1,5 ils glissaient bien plus que la carte 2D ne tourne)
        // Faux effet 3D : on écrase la carte horizontalement selon l'angle
        tiltRoot.localScale = new Vector3(Mathf.Max(0.15f, Mathf.Cos(tilt.x * 1.2f)), 1f - Mathf.Abs(tilt.y) * 0.06f, 1f);
        tiltRoot.localEulerAngles = new Vector3(0f, 0f, -tilt.x * 6f);
    }

    void Close()
    {
        if (closing || busy) return;
        closing = true;
        cg.blocksRaycasts = false;
        Tween.Scale(pop, 0.3f, 0.2f, Ease.InBack);
        Tween.Fade(cg, 0f, 0.2f, null, 0f, () =>
        {
            if (changed) onChanged?.Invoke();
            if (card3D != null) card3D.Detach();   // avant de détruire la carte
            if (cv != null) { Destroy(cv.gameObject); cv = null; }
            gameObject.SetActive(false);
        });
    }
}
