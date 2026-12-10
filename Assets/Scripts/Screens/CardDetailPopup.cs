using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Vue d'une carte en grand : on peut la faire pivoter au doigt, et créer les cartes manquantes avec la poussière
public class CardDetailPopup : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    CardDef card;
    System.Action onChanged;
    bool changed, busy, dragging, closing;
    RectTransform rt, pop, tiltRoot;
    CanvasGroup cg;
    Image dim;
    CardView cv;
    Text info, dustText;
    JuicyButton craftBtn;
    Vector2 tilt;

    public static void Open(CardDef card, System.Action onChanged)
    {
        var rt = Gui.Rect("CardDetail", GameManager.I.screens).Stretch();
        var p = rt.gameObject.AddComponent<CardDetailPopup>();
        p.rt = rt; p.card = card; p.onChanged = onChanged;
        p.Build();
    }

    void Build()
    {
        cg = gameObject.AddComponent<CanvasGroup>();
        dim = Gui.Img("Dim", rt, null, new Color(0.01f, 0.01f, 0.05f, 0.88f), true);
        dim.rectTransform.Stretch(-100f, -100f, -100f, -100f);

        pop = Gui.Rect("Pop", rt).Place(0f, 170f, CardView.W, CardView.H);
        tiltRoot = Gui.Rect("Tilt", pop).Stretch();
        var cardHit = tiltRoot.gameObject.AddComponent<Image>();
        cardHit.color = new Color(0f, 0f, 0f, 0f); // toucher la carte ne ferme pas la vue

        var d = Save.Data;
        bool owned = Save.Owned(card.id) > 0;
        cv = CardView.Create(tiltRoot, card, d.prismCounts[card.id] > 0, false);

        info = Gui.Txt("Info", rt, "", 36, Color.white);
        info.rectTransform.Place(0f, -400f, 1000f, 140f);
        info.Shadowed(3f, 0.5f);
        dustText = Gui.DustCounter(rt);
        ((RectTransform)dustText.transform.parent).anchoredPosition = new Vector2(-150f, -55f);

        var close = Gui.Button(rt, "FERMER", Gui.Purple, 460f, 130f, 46);
        close.RT.Place(0f, 110f, 460f, 130f, 0.5f, 0f);
        close.onClick = Close;

        if (!owned)
        {
            int cost = RarityInfo.CraftCost[(int)card.rarity];
            craftBtn = Gui.Button(rt, "CRÉER  ·  " + cost + " poussière", Gui.Gold, 680f, 150f, 44);
            craftBtn.RT.Place(0f, -560f, 680f, 150f);
            craftBtn.onClick = Craft;
            if (d.dust < cost) craftBtn.SetColor(Gui.Grey);
        }
        UpdateInfo();

        // Entrée : la carte grossit avec un rebond puis se retourne si on la possède
        cg.alpha = 0f;
        Tween.Fade(cg, 1f, 0.2f);
        pop.localScale = Vector3.one * 0.3f;
        Tween.Scale(pop, 1.25f, 0.5f, Ease.OutBack);
        if (owned)
            Tween.Delay(this, 0.12f, () => cv.Flip(0.35f,
                () => Juice.Burst(cv.rt.position, RarityInfo.GetColor(card.rarity), 14, 600f, 0.5f, 28f, -300f)));
    }

    void UpdateInfo()
    {
        var d = Save.Data;
        string hex = ColorUtility.ToHtmlStringRGB(RarityInfo.GetColor(card.rarity));
        string head = "<color=#" + hex + ">" + RarityInfo.Name(card.rarity).ToUpper() + "</color>   ·   #"
                    + card.Number.ToString("00") + "/" + CardDatabase.Count;
        if (Save.Owned(card.id) > 0)
        {
            string s = "Exemplaires : " + d.counts[card.id];
            if (d.prismCounts[card.id] > 0) s += "   ·   Prismatiques : " + d.prismCounts[card.id];
            info.text = head + "\n" + s;
        }
        else info.text = head + "\nCarte pas encore découverte";
        dustText.text = d.dust.ToString();
    }

    void Craft()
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
        Tween.Scale(craftBtn.RT, 0f, 0.25f, Ease.InBack, 0f, () => craftBtn.gameObject.SetActive(false));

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
            cv.Flip(0.34f, () =>
            {
                cv.SetBackTint(rc, 0f);
                Sfx.StopRiser();
                Juice.RevealFX(cv.rt, card.rarity, false);
                cv.newBadge.SetActive(true);
                cv.newBadge.transform.localScale = Vector3.zero;
                Tween.Scale(cv.newBadge.transform, 1f, 0.6f, Ease.OutElastic, 0.1f);
            }, () => { busy = false; UpdateInfo(); });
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

    public void OnPointerClick(PointerEventData e)
    {
        if (e.dragging || busy) return;
        if (e.pointerCurrentRaycast.gameObject == dim.gameObject) Close();
    }

    void Update()
    {
        if (!dragging) tilt = Vector2.Lerp(tilt, Vector2.zero, 1f - Mathf.Exp(-5f * Time.deltaTime));
        cv.extraTilt = tilt * 1.5f;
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
            Destroy(gameObject);
        });
    }
}
