using UnityEngine;

// "Studio photo" de la carte 3D (objet Card3DStudio de la scène Main, placé loin de l'écran).
// - FrontCamera / BackCamera filment le vrai prefab Card (recto / verso) dans CardFront / CardBack.renderTexture ;
// - ces deux images sont collées sur le modèle 3D (Card3D.asset), éclairé par les lumières du studio ;
// - ViewCamera filme la carte 3D dans Card3DView.renderTexture, affichée dans l'interface par Card3DDisplay.
// Les caméras ne tournent que pendant qu'une carte 3D est affichée.
public class Card3DStudio : MonoBehaviour
{
    [Header("Faces (prefab Card filmé)")]
    [SerializeField] CardView frontView;
    [SerializeField] CardView backView;

    [Header("Caméras")]
    [SerializeField] Camera frontCamera;
    [SerializeField] Camera backCamera;
    [SerializeField] Camera viewCamera;

    [Header("Carte 3D")]
    [SerializeField] Transform card;
    [SerializeField] MeshRenderer cardRenderer;       // matériau n°2 = la tranche
    [SerializeField] float edgeGlow = 0.45f;          // la tranche brille un peu de sa couleur (bloom)
    [Tooltip("Cache le faux reflet blanc de la carte 2D : en 3D, ce sont les vraies lumières qui font les reflets")]

    [Header("Effets Supernova (couronne, braises…)")]
    [SerializeField] SupernovaFX fx;

    MaterialPropertyBlock edgeBlock;
    bool prismatic, shownHyper;
    CardDef shownCard;

    public Texture Output => viewCamera.targetTexture;

    void Awake() => SetCameras(false);

    public void Show(CardDef c, bool prism, bool hyper = false)
    {
        prismatic = prism;
        shownCard = c;
        shownHyper = hyper;
        frontView.useInputTilt = false;
        backView.useInputTilt = false;
        frontView.Setup(c, prism, true, hyper);
        backView.Setup(c, prism, false, hyper);
        frontView.transform.Find("Flipper/Front/Shine").gameObject.SetActive(false);   // la carte 3D a ses vraies lumières : pas de reflet plat
        SetEdgeColor(RarityInfo.GetColor(c.rarity));
        if (fx != null) fx.SetCard(c, prism, hyper);
        SetCameras(true);
    }

    // Éclairs orange sur le dos d'une Supernova (vue détaillée, révélation épique ; Show les enlève)
    public void SetSupernovaCracks(bool on, float progress = 1.05f, float light = 1f) => backView.SetSupernovaCracks(on, progress, light);

    // Couronne, braises… éteintes pendant l'anticipation de la révélation épique, rallumées à l'impact
    public void SetFxEnabled(bool on)
    {
        if (fx == null) return;
        if (on) fx.SetCard(shownCard, prismatic, shownHyper);
        else fx.SetCard(null, false);
    }

    public void Hide()
    {
        if (fx != null) fx.SetCard(null, false);
        SetCameras(false);
    }

    // ---------- Transformation Supernova → Hyper (ouverture d'un booster) ----------
    // blend : 0 = Supernova, 1 = Hyper (couronne, tranche, plasma de la bordure, filets, éclairs) ;
    // charge : la couronne gonfle et les éclairs s'accélèrent.
    public void SetHyperBlend(float blend, float charge)
    {
        frontView.hyperBlend = blend;
        if (fx != null) { fx.hyperBlend = blend; fx.charge = charge; }
    }

    // Explosion : tout le reste passe en Hyper d'un coup (cadre, étoiles, photo, dos, braises) ; l'anneau part de 0
    public void BecomeHyper()
    {
        frontView.SetHyper(true);
        backView.SetHyper(true);
        if (fx != null)
        {
            fx.SetHyperLook(true);
            fx.hyperBlend = 1f;
            fx.charge = 0f;
            fx.ringGrow = 0f;
            fx.BigBurst(250);
        }
    }

    public void SetRingGrow(float k) { if (fx != null) fx.ringGrow = k; }

    // Étincelles au retournement (Supernova)
    public void Burst()
    {
        if (fx != null) fx.Burst();
    }

    // Position de la carte : inclinaison (degrés) + angle de retournement (0 = recto, 180 = verso)
    public void SetPose(Vector2 tilt, float flipAngle, float bob)
    {
        card.localRotation = Quaternion.Euler(tilt.y, flipAngle + tilt.x, 0f);
        card.localPosition = new Vector3(0f, bob, 0f);
        Vector2 holo = new Vector2(-tilt.x, tilt.y) / 40f;   // le holo suit l'inclinaison
        frontView.extraTilt = holo;
        backView.extraTilt = holo;
        if (prismatic) SetEdgeColor(Color.HSVToRGB(Mathf.Repeat(Time.time * 0.12f, 1f), 0.5f, 1f));

        // Ne filmer que la face qu'on voit (les deux près de la tranche) : 2 caméras 1000×1400 → 1 la plupart du temps
        if (!camerasOn) return;
        float facing = Mathf.Cos((flipAngle + tilt.x) * Mathf.Deg2Rad) * Mathf.Cos(tilt.y * Mathf.Deg2Rad);   // 1 = recto face à la caméra, -1 = verso
        frontCamera.enabled = facing > -0.3f;   // marge : la perspective montre un peu une face au-delà de 90°
        backCamera.enabled = facing < 0.3f;
    }

    // Au repos : caméras éteintes, cartes filmées figées (sinon leur Canvas est reconstruit à chaque image pour rien)
    // et images de rendu libérées (~70 Mo) ; elles sont recréées au prochain affichage.
    bool camerasOn;
    public bool CamerasOn => camerasOn;   // compteur de FPS (cheat mode)
    public int CamerasRendering => (frontCamera.enabled ? 1 : 0) + (backCamera.enabled ? 1 : 0) + (viewCamera.enabled ? 1 : 0);
    void SetCameras(bool on)
    {
        camerasOn = on;
        frontCamera.enabled = on;
        backCamera.enabled = on;
        viewCamera.enabled = on;
        frontView.enabled = on;
        backView.enabled = on;
        frontView.GetComponentInParent<Canvas>().enabled = on;
        backView.GetComponentInParent<Canvas>().enabled = on;
        foreach (var c in new[] { frontCamera, backCamera, viewCamera })
        {
            if (on) c.targetTexture.Create();
            else c.targetTexture.Release();
        }
    }

    // Couleur de la tranche = couleur de la rareté (seulement le matériau n°2, sans copier le matériau)
    void SetEdgeColor(Color c)
    {
        if (edgeBlock == null) edgeBlock = new MaterialPropertyBlock();
        cardRenderer.GetPropertyBlock(edgeBlock, 2);
        edgeBlock.SetColor("_BaseColor", c);
        edgeBlock.SetColor("_EmissionColor", c * edgeGlow);
        cardRenderer.SetPropertyBlock(edgeBlock, 2);
    }
}
