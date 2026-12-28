using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Affiche la carte 3D (filmée par Card3DStudio) dans l'interface (toutes les cartes, CardDef.Is3D).
// Objet Canvas/World/Card3DDisplay de la scène (désactivé au repos). Pour l'utiliser, un écran l'accroche
// sur une carte 2D avec AttachTo(carte) : il prend sa place exacte (même position, même taille, mêmes animations),
// puis Detach() le remet à sa place d'origine.
// Doigt : glisser = tourner la carte ; toucher = onTap (ou retourner la carte si tapToFlip).
[RequireComponent(typeof(RawImage))]
public class Card3DDisplay : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IPointerClickHandler
{
    [SerializeField] Card3DStudio studio;

    [Header("Mouvement")]
    [SerializeField] float dragSpeed = 0.1f;      // degrés par pixel (sensibilité du doigt)
    [SerializeField] float maxTilt = 40f;
    [SerializeField] float returnSpeed = 7f;      // vitesse du retour en place
    [SerializeField] float idleSway = 4f;         // petit balancement quand on ne touche pas
    [SerializeField] float bobHeight = 0.04f;     // petite flottaison

    [Tooltip("Carte dans l'ombre (shader CielProfond/UI Card Shade)")]
    [SerializeField] Material shadeMaterial;

    [HideInInspector] public bool tapToFlip;
    [HideInInspector] public bool still;         // bien droite, sans balancement (création de carte)
    float swayK = 1f;
    public System.Action onTap;

    RawImage image;
    Transform home;
    Vector2 drag, dragVel;
    float flipAngle, flipFrom, flipTo, flipT = 1f, flipTime;
    System.Action flipMid, flipDone;
    bool pressing, midDone;

    public RectTransform rt => (RectTransform)transform;
    public Card3DStudio Studio => studio;
    public bool FaceUp => Mathf.Abs(Mathf.DeltaAngle(flipAngle, 0f)) < 90f;

    // Prend la place de la carte 2D "target" (la carte 2D est cachée, mais reste là pour les animations)
    public void AttachTo(CardView target, bool faceUp)
    {
        if (image == null) image = GetComponent<RawImage>();
        if (home == null) home = transform.parent;
        transform.SetParent(target.transform, false);
        transform.SetSiblingIndex(target.newBadge.transform.GetSiblingIndex()); // le badge NOUVEAU reste par-dessus
        rt.anchoredPosition = Vector2.zero;
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        target.flipper.gameObject.SetActive(false);

        image.texture = studio.Output;
        SetShade(0f);
        studio.Show(target.card, target.prismatic, target.hyper);
        drag = dragVel = Vector2.zero;
        pressing = false;
        flipAngle = flipTo = faceUp ? 0f : 180f;
        flipT = 1f;
        flipMid = flipDone = null;
        onTap = null;
        tapToFlip = still = false;
        gameObject.SetActive(true);
        UpdatePose();
    }

    // k = part de la carte encore dans l'ombre (1 = toute, 0 = aucune) ; un trait de lumière suit le bord.
    // Fait dans l'image de la carte : l'ombre a toujours sa forme exacte, même quand elle tourne.
    Material shade;   // copie : l'asset ne change pas
    public void SetShade(float k)
    {
        if (k <= 0f) { image.material = null; return; }
        if (shade == null) shade = new Material(shadeMaterial);
        shade.SetFloat("_Shade", k);
        image.material = shade;
    }

    // Matériau spécial pour l'image de la carte (null = normal)
    public void SetMaterial(Material m) => image.material = m;

    // Recto tout de suite, sans retournement
    public void ShowFront() { flipAngle = flipTo = 0f; flipT = 1f; flipMid = flipDone = null; UpdatePose(); }

    // Rend la place à la carte 2D (affichée du côté où était la carte 3D)
    public void Detach()
    {
        if (home == null) return; // jamais utilisé
        var cv = GetComponentInParent<CardView>();
        if (cv != null && cv.transform == transform.parent)
        {
            cv.flipper.gameObject.SetActive(true);
            cv.SetFace(FaceUp);
        }
        studio.Hide();
        onTap = null;
        gameObject.SetActive(false);
        transform.SetParent(home, false);
    }

    // Retournement en 3D ; onMid est appelé quand la carte est de profil (comme CardView.Flip)
    public void Flip(float duration, System.Action onMid = null, System.Action onDone = null)
    {
        Sfx.Flip();
        studio.Burst();
        flipFrom = flipAngle;
        flipTo = Mathf.Round(flipAngle / 180f) * 180f + 180f;
        flipT = 0f;
        flipTime = duration;
        flipMid = onMid;
        flipDone = onDone;
        midDone = false;
    }

    // La carte fait un tour complet sur elle-même (sans changer de face ni lancer les étincelles)
    public void Spin(float duration, System.Action onDone = null)
    {
        flipFrom = flipAngle;
        flipTo = Mathf.Round(flipAngle / 180f) * 180f + 360f;
        flipT = 0f;
        flipTime = duration;
        flipMid = null;
        flipDone = onDone;
        midDone = true;
    }

    // ---------- Doigt ----------
    public void OnPointerDown(PointerEventData e) { pressing = true; }
    public void OnPointerUp(PointerEventData e) { pressing = false; }
    public void OnDrag(PointerEventData e)
    {
        if (still) return;
        drag += new Vector2(-e.delta.x, e.delta.y) * dragSpeed;    // la carte regarde là où va le doigt (droite = regarde à droite, bas = regarde en bas)
        drag = Vector2.ClampMagnitude(drag, maxTilt);
    }
    public void OnPointerClick(PointerEventData e)
    {
        if (e.dragging) return;
        if (onTap != null) onTap();
        else if (tapToFlip && flipT >= 1f) Flip(0.5f);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (!pressing)
        {
            dragVel += (-drag * returnSpeed * returnSpeed - dragVel * returnSpeed * 0.9f) * dt;  // ressort
            drag += dragVel * dt;
        }
        else dragVel = Vector2.zero;

        if (flipT < 1f)
        {
            flipT = Mathf.Min(1f, flipT + dt / flipTime);
            flipAngle = Mathf.LerpUnclamped(flipFrom, flipTo, Ease.OutBack(flipT));
            if (!midDone && Mathf.Abs(flipAngle - flipFrom) >= 90f) { midDone = true; var m = flipMid; flipMid = null; m?.Invoke(); }
            if (flipT >= 1f)
            {
                flipAngle = flipTo;
                if (!midDone) { midDone = true; flipMid?.Invoke(); }
                var d = flipDone; flipDone = null; d?.Invoke();
            }
        }
        UpdatePose();
    }

    void UpdatePose()
    {
        float t = Time.time;
        swayK = Mathf.MoveTowards(swayK, still ? 0f : 1f, Time.deltaTime * 2.5f);
        Vector2 sway = pressing ? Vector2.zero : new Vector2(Mathf.Sin(t * 0.7f), Mathf.Sin(t * 0.9f + 1f)) * (idleSway * swayK);
        studio.SetPose(drag + sway, flipAngle, Mathf.Sin(t * 1.1f) * bobHeight * swayK);
    }
}
