using UnityEngine;

// Effets spéciaux autour d'une carte Supernova en 3D (Card3DStudio/Stage3D/SupernovaFX dans la scène Main).
// - couronne solaire : 2 couches de rayons qui tournent en sens inverse et "respirent" ;
// - halo derrière la carte ;
// - braises qui montent derrière la carte ;
// - lumière qui tourne autour de la carte (les reflets glissent sur la surface et la tranche) ;
// - tranche qui pulse ;
// - explosion d'étincelles à chaque retournement.
// Tout est éteint pour les autres raretés. Piloté par Card3DStudio (jeu) ou Card3DTest (scène de test).
public class SupernovaFX : MonoBehaviour
{
    [Tooltip("Scène de test seulement (vide dans le jeu : c'est Card3DStudio qui appelle SetCard / Burst)")]
    [SerializeField] Card3DTest cardTest;

    [Header("Couronne et halo (derrière la carte)")]
    [SerializeField] Transform coronaA;
    [SerializeField] Transform coronaB;
    [SerializeField] Renderer coronaARenderer, coronaBRenderer, haloRenderer;
    [SerializeField] float coronaSpeedA = 8f, coronaSpeedB = -5f;   // degrés / seconde
    [SerializeField] float breathe = 0.06f;                          // amplitude du "souffle"
    [SerializeField] float coronaIntensity = 1.6f;                   // > 1 = brille avec le bloom
    [SerializeField] Color coronaColorA = new Color(1f, 0.28f, 0.05f);   // rayons du fond : orange-rouge
    [SerializeField] Color coronaColorB = new Color(1f, 0.5f, 0.1f);     // rayons du dessus : orange
    [SerializeField] Color haloColor = new Color(0.9f, 0.22f, 0.04f);

    [Header("Particules")]
    [SerializeField] ParticleSystem embers;
    [SerializeField] ParticleSystem flipBurst;

    [Header("Lumière qui tourne")]
    [SerializeField] Light sweepLight;
    [SerializeField] float sweepRadius = 5f, sweepSpeed = 0.6f;

    [Header("Tranche qui pulse")]
    [SerializeField] MeshRenderer cardRenderer;
    [SerializeField] float edgePulseMin = 0.4f, edgePulseMax = 2.2f, edgePulseSpeed = 2.2f;

    MaterialPropertyBlock block;
    bool active, pulseEdge;
    Color rarityColor = Color.white;

    void Awake()
    {
        // Effets dessinés avant la carte (opaque, file 2000) : la carte les recouvre toujours, même quand elle tourne.
        // Réglé ici car URP remet la file des matériaux transparents à 3000 dans l'asset.
        foreach (var r in GetComponentsInChildren<Renderer>(true)) r.material.renderQueue = 1990;
    }

    void OnEnable()
    {
        if (cardTest == null) return;
        cardTest.CardChanged += Refresh;
        cardTest.Flipped += Burst;
    }

    void OnDisable()
    {
        if (cardTest == null) return;
        cardTest.CardChanged -= Refresh;
        cardTest.Flipped -= Burst;
    }

    void Start()
    {
        if (cardTest != null) Refresh();
        else SetCard(null, false);   // éteint au départ dans le jeu
    }

    void Refresh() => SetCard(cardTest.Current, false);

    // Allume les effets si la carte est une Supernova (null = tout éteindre).
    // Prismatique : la tranche arc-en-ciel de Card3DStudio est gardée (pas de pulsation).
    public void SetCard(CardDef c, bool prismatic)
    {
        active = c != null && c.rarity == Rarity.Supernova;
        pulseEdge = active && !prismatic;
        if (c != null) rarityColor = RarityInfo.GetColor(c.rarity);
        coronaA.gameObject.SetActive(active);
        coronaB.gameObject.SetActive(active);
        haloRenderer.gameObject.SetActive(active);
        sweepLight.enabled = active;
        if (active) { if (!embers.isPlaying) embers.Play(); }
        else
        {
            embers.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            flipBurst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    // Étincelles du retournement
    public void Burst()
    {
        if (active) flipBurst.Play();
    }

    void Update()
    {
        if (!active) return;
        float t = Time.time;
        float b = 1f + Mathf.Sin(t * 1.3f) * breathe;
        float b2 = 1f + Mathf.Sin(t * 1.7f + 1.5f) * breathe;
        coronaA.localRotation = Quaternion.Euler(0f, 0f, t * coronaSpeedA);
        coronaB.localRotation = Quaternion.Euler(0f, 0f, t * coronaSpeedB);
        coronaA.localScale = Vector3.one * 13f * b;
        coronaB.localScale = Vector3.one * 11f * b2;

        // Couleurs HDR (le bloom les fait briller)
        SetColor(coronaARenderer, coronaColorA * coronaIntensity * (0.55f + 0.15f * Mathf.Sin(t * 2.1f)));
        SetColor(coronaBRenderer, coronaColorB * coronaIntensity * (0.45f + 0.15f * Mathf.Sin(t * 1.6f + 2f)));
        SetColor(haloRenderer, haloColor * (0.9f + 0.25f * Mathf.Sin(t * 1.3f)));

        // Lumière qui tourne devant la carte
        float a = t * sweepSpeed;
        sweepLight.transform.localPosition = new Vector3(Mathf.Cos(a) * sweepRadius, Mathf.Sin(a * 1.3f) * sweepRadius * 0.8f, -3f);

        // Tranche qui pulse (couleur de la rareté)
        if (pulseEdge && cardRenderer != null)
        {
            if (block == null) block = new MaterialPropertyBlock();
            float k = Mathf.Lerp(edgePulseMin, edgePulseMax, 0.5f + 0.5f * Mathf.Sin(t * edgePulseSpeed));
            cardRenderer.GetPropertyBlock(block, 2);
            block.SetColor("_BaseColor", rarityColor);
            block.SetColor("_EmissionColor", rarityColor * k);
            cardRenderer.SetPropertyBlock(block, 2);
        }
    }

    void SetColor(Renderer r, Color c)
    {
        if (block == null) block = new MaterialPropertyBlock();
        r.GetPropertyBlock(block);
        block.SetColor("_BaseColor", c);
        r.SetPropertyBlock(block);
    }
}
