using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Vitrine : une carte en grand, qui éclaire l'écran de la couleur de sa rareté. On peut la faire pivoter au doigt,
// passer aux cartes voisines (flèches ou petites photos du bas), et créer les cartes manquantes avec la poussière.
// Mise en page : objet CollectionScreen/CardDetail de la scène (désactivé tant qu'il n'est pas ouvert).
[RequireComponent(typeof(CanvasGroup))]
public class CardDetailPopup : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField] Image dim;
    [SerializeField] RectTransform pop, tiltRoot;
    [SerializeField] Text info, rarityText, flavorText, dustText;
    [SerializeField] JuicyButton craftBtn, showcaseBtn;   // au même endroit : CRÉER si on n'a pas la carte, VITRINE sinon
    [SerializeField] CardView cardPrefab;
    [SerializeField] Card3DDisplay card3D;   // Supernova : la carte s'affiche en vraie 3D

    [SerializeField] CardCreation creation;  // animation de création (poussière, naissance d'étoile)

    [Header("Couleur de la rareté")]
    [SerializeField] Image halo;             // grande lueur derrière la carte
    [SerializeField] Image[] stars;          // une étoile par niveau de rareté
    [SerializeField] float starSpacing = 62f, cardScale = 1.2f;
    [Header("Fond : une photo par album (images de Tools/UI/fiche/make.py)")]
    [SerializeField] RawImage albumBack;
    [SerializeField] AlbumBack[] albumBacks;
    [Header("Cartes voisines")]
    [SerializeField] JuicyButton prevBtn, nextBtn;
    [SerializeField] Thumb[] thumbs;         // celle du milieu = la carte montrée (On Pressed → Step)

    [System.Serializable]
    class Thumb { public JuicyButton button; public Image frame; public RawImage photo; public AspectRatioFitter fitter; public GameObject missing; }

    [System.Serializable]
    class AlbumBack { public string set; public Texture image; }

    List<CardDef> cards;
    int index;
    bool hyperAlbum;
    CardDef card;
    bool is3D;
    System.Action onClosed;
    bool busy, dragging, closing;
    CanvasGroup cg;
    CardView cv;
    Vector2 tilt;

    // list : les cartes parmi lesquelles on peut passer ; hyper : ouverte depuis le filtre HYPER de la collection (montre la version Hyper, ne se fabrique pas) ; normal : depuis le filtre Supernova (jamais la version Hyper)
    public void Open(List<CardDef> list, int at, System.Action onClosedCallback, bool hyper = false, bool normal = false)
    {
        cards = list; index = at; onClosed = onClosedCallback; hyperAlbum = hyper; normalOnly = normal;
        busy = closing = false;
        gameObject.SetActive(true);
        GameManager.I.nav.gameObject.SetActive(false);   // la carte prend tout l'écran
        transform.SetAsLastSibling();
        cg = GetComponent<CanvasGroup>();
        cg.blocksRaycasts = true;
        cg.alpha = 0f;
        Tween.Fade(cg, 1f, 0.2f);
        Show(0);
    }

    // Flèches (-1, 1) et petites photos (-3 à 3)
    public void Step(int by)
    {
        if (by == 0 || busy || closing) return;
        if (index + by < 0 || index + by >= cards.Count) { Sfx.Error(); return; }
        index += by;
        Sfx.Whoosh(1.4f);
        Show(by > 0 ? 1 : -1);
    }

    // dir = 0 : ouverture (la carte se retourne) ; sinon le côté d'où elle arrive
    void Show(int dir)
    {
        card = cards[index];
        dragging = false;
        tilt = Vector2.zero;
        var d = Save.Data;
        bool owned = Has(card.id);
        // Version montrée : la meilleure qu'on possède (la Hyper si on l'a), toujours la Hyper dans le filtre HYPER, jamais dans le filtre Supernova
        bool hyper = d.hyperCounts[card.id] > 0 && !normalOnly;
        showHyper = hyper || hyperAlbum;
        if (card3D != null) card3D.Detach();   // avant de détruire l'ancienne carte
        if (cv != null) Destroy(cv.gameObject);
        cv = CardView.Spawn(cardPrefab, tiltRoot, card, !hyper && d.prismCounts[card.id] > 0, owned && dir != 0, hyper || hyperAlbum);
        tiltRoot.localScale = Vector3.one;
        tiltRoot.localEulerAngles = Vector3.zero;
        is3D = card.Is3D && card3D != null;
        if (is3D)
        {
            card3D.AttachTo(cv, owned && dir != 0);   // à l'ouverture : face cachée, se retourne juste après si on la possède
            card3D.tapToFlip = owned && dir != 0;
            card3D.Studio.SetSupernovaBack(true);   // Supernova : l'étoile explose derrière la gravure du dos
        }

        craftBtn.gameObject.SetActive(!owned && !hyperAlbum);   // une Hyper ne se fabrique pas
        if (!owned)
        {
            int cost = RarityInfo.CraftCost[(int)card.rarity];
            craftBtn.label.text = Lang.F("Créer  ·  {0} poussière", cost);
            craftBtn.SetColor(d.dust < cost ? Gui.Grey : Gui.Gold);
            craftBtn.RT.localScale = Vector3.one;
        }
        if (!owned && !hyperAlbum && is3D && d.dust >= RarityInfo.CraftCost[(int)card.rarity]) creation.Prepare(card.rarity);
        else creation.Release();
        UpdateInfo();

        UpdateLook();

        // Entrée : la carte grossit avec un rebond puis se retourne si on la possède ; d'une carte à l'autre, elle glisse
        if (place == null) place = pop.anchoredPosition;
        pop.localScale = Vector3.one * (dir == 0 ? 0.3f : cardScale * 0.8f);
        Tween.Scale(pop, cardScale, dir == 0 ? 0.5f : 0.3f, dir == 0 ? (System.Func<float, float>)Ease.OutBack : Ease.OutCubic);
        pop.anchoredPosition = place.Value + new Vector2(dir * 420f, 0f);
        Tween.Move(pop, place.Value, 0.3f, Ease.OutCubic);
        if (owned && dir == 0)
        {
            var view = cv;
            System.Action burst = () => Juice.Burst(view.rt.position, RarityInfo.GetColor(card.rarity), 14, 600f, 0.5f, 28f, -300f);
            if (is3D) Tween.Delay(view, 0.12f, () => card3D.Flip(0.6f, burst, () => card3D.tapToFlip = true));
            else Tween.Delay(view, 0.12f, () => view.Flip(0.35f, burst));
        }
    }

    bool showHyper;   // la carte montrée est la version Hyper
    bool normalOnly;  // ouverte depuis le filtre Supernova
    bool Has(int id) => hyperAlbum ? Save.OwnsHyper(id) : normalOnly ? Save.OwnsNormal(id) : Save.Owned(id) > 0;
    Vector2? place;   // place de la carte dans la scène

    // Couleur et étoiles de la rareté, phrase, cartes voisines
    void UpdateLook()
    {
        Color rc = showHyper ? RarityInfo.HyperColor : RarityInfo.GetColor(card.rarity);
        halo.color = new Color(rc.r, rc.g, rc.b, card.rarity == Rarity.Supernova ? 0.08f : 0.1f + 0.04f * (int)card.rarity);   // légère : elle ternissait le fond de l'album
        var back = System.Array.Find(albumBacks, b => b.set == card.set);
        albumBack.gameObject.SetActive(back != null);   // album sans fond : reste noir
        if (back != null && albumBack.texture != back.image)
        {
            albumBack.texture = back.image;
            Tween.Run(albumBack, Tween.ChOther, 0.3f, Ease.OutQuad, k => albumBack.canvasRenderer.SetAlpha(k));
        }
        rarityText.text = showHyper ? "Hyper Supernova" : RarityInfo.Name(card.rarity);
        rarityText.color = rc;
        int n = (int)card.rarity + 1;
        for (int i = 0; i < stars.Length; i++)
        {
            stars[i].gameObject.SetActive(i < n);
            stars[i].color = rc;
            stars[i].rectTransform.anchoredPosition = new Vector2((i - (n - 1) * 0.5f) * starSpacing, stars[i].rectTransform.anchoredPosition.y);
        }
        prevBtn.gameObject.SetActive(index > 0);
        nextBtn.gameObject.SetActive(index < cards.Count - 1);
        for (int i = 0; i < thumbs.Length; i++)
        {
            int k = index + i - thumbs.Length / 2;
            var t = thumbs[i];
            t.button.gameObject.SetActive(k >= 0 && k < cards.Count);
            if (k < 0 || k >= cards.Count) continue;
            var c = cards[k];
            bool has = Has(c.id);
            Color tc = hyperAlbum ? RarityInfo.HyperColor : RarityInfo.GetColor(c.rarity);
            t.frame.color = has ? tc : Color.Lerp(Color.black, tc, 0.35f);
            t.photo.gameObject.SetActive(has);
            t.missing.SetActive(!has);
            if (has) { Proc.RequestArt(c, t.photo); t.fitter.aspectRatio = c.ratio; }
        }
    }

    void UpdateInfo()
    {
        var d = Save.Data;
        string head = CardDatabase.SetTitle(card.set) + "   ·   " + Lang.F("n° {0} / {1}", card.setNumber, card.SetCount);
        bool known = normalOnly ? Save.OwnsNormal(card.id) : Save.Owned(card.id) > 0;
        flavorText.text = known ? card.flavor : "";
        if (showHyper && d.hyperCounts[card.id] == 0)
            info.text = head + "\n" + Lang.T("Pas encore découverte  ·  seulement dans les boosters");
        else if (known)
        {
            // toutes les versions possédées (la Hyper en bleu)
            string s = d.counts[card.id] > 0 || d.prismCounts[card.id] > 0 || d.hyperCounts[card.id] == 0 ? Lang.F("Exemplaires : {0}", d.counts[card.id]) : "";
            if (d.prismCounts[card.id] > 0) s += "   ·   " + Lang.F("Prismatiques : {0}", d.prismCounts[card.id]);
            if (d.hyperCounts[card.id] > 0) s += (s.Length > 0 ? "   ·   " : "") + "<color=#8CD1FF>" + Lang.F("Hyper : {0}", d.hyperCounts[card.id]) + "</color>";
            s += Save.Mastered(card.id) ? "\n<color=#FFD24D>" + Lang.T("★ Cadre doré ★") + "</color>" : "\n" + Lang.F("Cadre doré : {0} / {1} exemplaires", Save.Owned(card.id), Save.MasterCount);
            info.text = head + "\n" + s;
        }
        else info.text = head + "\n" + Lang.T("Carte pas encore découverte");
        dustText.text = d.dust.ToString();
        showcaseBtn.gameObject.SetActive(known);
        bool shown = d.showcase.Contains(card.key);
        showcaseBtn.label.text = Lang.T(shown ? "Retirer de l'accueil" : "Montrer sur l'accueil");
        showcaseBtn.SetColor(shown ? Gui.Grey : Gui.Surface);
    }

    // Bouton « Montrer sur l'accueil » : ajoute ou retire la carte de l'accueil
    public void ToggleShowcase()
    {
        var s = Save.Data.showcase;
        if (!s.Remove(card.key))
        {
            if (s.Count >= Save.ShowcaseSize)
            {
                showcaseBtn.Wiggle();
                info.text = Lang.F("<color=#FF6A6A>Accueil plein ({0} cartes)</color>\nRetire d'abord une carte de l'accueil", Save.ShowcaseSize);
                return;
            }
            s.Add(card.key);
            Juice.Burst(showcaseBtn.RT.position, Gui.Gold, 24, 800f, 0.6f, 30f, -400f);
        }
        Save.Write();
        UpdateInfo();
    }

    // Bouton CRÉER (réglé dans l'Inspector)
    public void Craft()
    {
        if (busy) return;
        int cost = RarityInfo.CraftCost[(int)card.rarity];
        int before = Save.Data.dust;
        if (!Save.Craft(card))
        {
            craftBtn.Wiggle();
            Juice.Shake(0.15f);
            info.text = "<color=#FF6A6A>" + Lang.T("Pas assez de poussière d'étoile !") + "</color>\n" + Save.Data.dust + " / " + cost;
            Tween.Punch(info.rectTransform, 0.15f, 0.3f);
            Tween.Delay(this, 1.6f, UpdateInfo);
            return;
        }

        busy = true;
        bool video = is3D && creation.Ready;
        if (!video) dustText.text = Save.Data.dust.ToString();
        Tween.Scale(craftBtn.RT, 0f, 0.25f, Ease.InBack);
        Tween.Delay(this, 0.25f, () => craftBtn.gameObject.SetActive(false)); // à part : un appui sur le bouton ne peut pas l'annuler

        if (video)
        {
            int shown = -1;
            creation.Play(card, pop, card3D, (RectTransform)dustText.transform.parent, k =>
            {
                int left = Mathf.RoundToInt(Mathf.Lerp(before, before - cost, k) / 5f) * 5;   // de 5 en 5 : le texte ne se refait pas à chaque image
                if (k >= 1f) left = before - cost;
                if (left != shown) { shown = left; dustText.text = left.ToString(); }
            },
            () => { Juice.RevealFX(cv.rt, card.rarity, false, card.rarity == Rarity.Supernova); ShowNewBadge(); },
            () => { busy = false; card3D.tapToFlip = true; UpdateInfo(); UpdateLook(); });
            return;
        }

        // Vidéo illisible sur ce téléphone : même anticipation que dans un booster, puis révélation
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
                ShowNewBadge();
            };
            if (is3D) card3D.Flip(0.6f, reveal, () => { busy = false; card3D.tapToFlip = true; UpdateInfo(); UpdateLook(); });
            else cv.Flip(0.34f, reveal, () => { busy = false; UpdateInfo(); UpdateLook(); });
        });
    }

    void ShowNewBadge()
    {
        cv.newBadge.SetActive(true);
        cv.newBadge.transform.localScale = Vector3.zero;
        Tween.Scale(cv.newBadge.transform, 1f, 0.6f, Ease.OutElastic, 0.1f);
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
            onClosed?.Invoke();
            creation.Release();
            if (card3D != null) card3D.Detach();   // avant de détruire la carte
            if (cv != null) { Destroy(cv.gameObject); cv = null; }
            gameObject.SetActive(false);
            GameManager.I.nav.gameObject.SetActive(true);
        });
    }
}
