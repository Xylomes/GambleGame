using UnityEngine;
using UnityEngine.InputSystem;

// TEST : une carte en vraie 3D (scène Assets/Scenes/Test3DCard.unity).
// Le recto et le verso sont les vraies faces du prefab Card, filmées en direct par deux petites caméras
// (rendu dans CardFront / CardBack .renderTexture) puis collées sur un modèle 3D de carte avec une tranche dorée.
// Souris / doigt : glisser = tourner la carte ; clic court = la retourner ; N / P = carte suivante / précédente.
public class Card3DTest : MonoBehaviour
{
    [Header("Carte affichée")]
    [SerializeField] string cardKey = "planet:mars";
    [SerializeField] bool prismatic;
    [Tooltip("Cache le faux reflet blanc de la carte 2D : en 3D, ce sont les vraies lumières qui font les reflets")]
    [SerializeField] bool hideFlatShine = true;

    [Header("Faces (prefab Card dans les deux Canvas de rendu)")]
    [SerializeField] CardView frontView;
    [SerializeField] CardView backView;

    [Header("Tranche de la carte")]
    [SerializeField] MeshRenderer cardRenderer;      // matériau n°2 = la tranche
    [Tooltip("La tranche prend la couleur de la rareté (sinon : or)")]
    [SerializeField] bool edgeRarityColor = true;
    [SerializeField] float edgeGlow = 0.45f;          // la tranche brille un peu de sa couleur (bloom)
    MaterialPropertyBlock edgeBlock;

    [Header("Mouvement")]
    [SerializeField] Transform card;              // le modèle 3D
    [SerializeField] float dragSpeed = 0.1f;      // degrés par pixel (sensibilité de la souris / du doigt)
    [SerializeField] float maxTilt = 40f;         // inclinaison max quand on glisse
    [SerializeField] float returnSpeed = 7f;      // vitesse du retour en place
    [SerializeField] float idleSway = 5f;         // petit balancement quand on ne touche pas
    [SerializeField] float flipTime = 0.5f;

    public CardDef Current { get; private set; }
    public event System.Action Flipped;   // à chaque retournement (pour les effets)
    public event System.Action CardChanged;

    Vector2 drag;            // inclinaison donnée au doigt (x = gauche/droite, y = haut/bas)
    Vector2 dragVel;
    float flipAngle, flipFrom, flipTo, flipT = 1f;
    bool pressing, moved;
    Vector2 pressPos, lastPos;
    int index;

    void Start()
    {
        var c = CardDatabase.ByKey(cardKey) ?? CardDatabase.All[0];
        index = c.id;
        ShowCard(c);
    }

    public void ShowCard(CardDef c)
    {
        cardKey = c.key;
        Current = c;
        frontView.useInputTilt = false;
        backView.useInputTilt = false;
        frontView.Setup(c, prismatic, true);
        backView.Setup(c, prismatic, false);
        SetEdgeColor(RarityInfo.GetColor(c.rarity));
        if (hideFlatShine)
        {
            var shine = frontView.transform.Find("Flipper/Front/Shine");
            if (shine != null) shine.gameObject.SetActive(false);
        }
        CardChanged?.Invoke();
    }

    void Update()
    {
        float dt = Time.deltaTime;

        // ---------- Entrées ----------
        var p = Pointer.current;
        if (p != null)
        {
            Vector2 pos = p.position.ReadValue();
            if (p.press.wasPressedThisFrame) { pressing = true; moved = false; pressPos = lastPos = pos; }
            if (pressing && p.press.isPressed)
            {
                Vector2 d = pos - lastPos;
                lastPos = pos;
                if ((pos - pressPos).sqrMagnitude > 15f * 15f) moved = true;
                drag += new Vector2(-d.x, d.y) * dragSpeed;   // la carte regarde là où va le doigt (droite = regarde à droite, bas = regarde en bas)
                drag = Vector2.ClampMagnitude(drag, maxTilt);
            }
            if (pressing && p.press.wasReleasedThisFrame)
            {
                pressing = false;
                if (!moved) Flip();
            }
        }
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.nKey.wasPressedThisFrame) { index = (index + 1) % CardDatabase.Count; ShowCard(CardDatabase.All[index]); }
            if (kb.pKey.wasPressedThisFrame) { index = (index - 1 + CardDatabase.Count) % CardDatabase.Count; ShowCard(CardDatabase.All[index]); }
            if (kb.spaceKey.wasPressedThisFrame) Flip();
        }

        // ---------- Retour en place (ressort) quand on lâche ----------
        if (!pressing)
        {
            dragVel += (-drag * returnSpeed * returnSpeed - dragVel * returnSpeed * 0.9f) * dt;
            drag += dragVel * dt;
        }
        else dragVel = Vector2.zero;

        // ---------- Retournement ----------
        if (flipT < 1f)
        {
            flipT = Mathf.Min(1f, flipT + dt / flipTime);
            flipAngle = Mathf.LerpUnclamped(flipFrom, flipTo, Ease.OutBack(flipT));
        }

        // ---------- Rotation finale ----------
        float t = Time.time;
        Vector2 sway = pressing ? Vector2.zero : new Vector2(Mathf.Sin(t * 0.7f), Mathf.Sin(t * 0.9f + 1f)) * idleSway;
        Vector2 tilt = drag + sway;
        card.localRotation = Quaternion.Euler(tilt.y, flipAngle + tilt.x, 0f);
        card.localPosition = new Vector3(0f, Mathf.Sin(t * 1.1f) * 0.05f, 0f);

        // Le holo et le reflet de la carte suivent l'inclinaison
        // Prismatique : la tranche change de couleur comme le bord arc-en-ciel
        if (prismatic && edgeRarityColor) SetEdgeColor(Color.HSVToRGB(Mathf.Repeat(t * 0.12f, 1f), 0.5f, 1f));

        Vector2 holoTilt = new Vector2(-tilt.x, tilt.y) / maxTilt;
        frontView.extraTilt = holoTilt;
        backView.extraTilt = holoTilt;
    }

    // Couleur de la tranche (seulement le matériau n°2, sans créer de copie du matériau)
    void SetEdgeColor(Color c)
    {
        if (cardRenderer == null) return;
        if (edgeBlock == null) edgeBlock = new MaterialPropertyBlock();
        cardRenderer.GetPropertyBlock(edgeBlock, 2);
        if (edgeRarityColor)
        {
            edgeBlock.SetColor("_BaseColor", c);
            edgeBlock.SetColor("_EmissionColor", c * edgeGlow);
        }
        else edgeBlock.Clear();
        cardRenderer.SetPropertyBlock(edgeBlock, 2);
    }

    // Fait tourner la carte sur elle-même (n tours complets), sans changer de face ni lancer les étincelles
    public void Spin(int turns)
    {
        flipFrom = flipAngle;
        flipTo = Mathf.Round(flipAngle / 180f) * 180f + 360f * turns;
        flipT = 0f;
    }

    public bool FaceUp => Mathf.RoundToInt(flipTo / 180f) % 2 == 0;

    public void Flip()
    {
        flipFrom = flipAngle;
        flipTo = Mathf.Round(flipAngle / 180f) * 180f + 180f;
        flipT = 0f;
        Flipped?.Invoke();
    }
}
