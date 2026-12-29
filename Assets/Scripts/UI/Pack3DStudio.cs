using System.Collections.Generic;
using UnityEngine;

// "Studio photo" du booster 3D (objet Pack3DStudio de la scène Main, placé loin de l'écran, x = -5000).
// Le modèle (Assets/Art/Pack3D/Pack3D.fbx, fait dans Blender : Tools/Pack3D) a 2 morceaux :
// - PackBody (calque PackBody) : le sachet, filmé par BodyCamera ;
// - PackTop  (calque PackTop)  : la bande du haut qu'on arrache, filmée à part par TopCamera,
//   pour que l'interface puisse la faire s'envoler quand on déchire le booster.
// Les deux images sont affichées par PackView (RawImage). Le studio ne tourne que si un PackView est affiché.
public class Pack3DStudio : MonoBehaviour
{
    static Pack3DStudio instance;
    public static Pack3DStudio I
    {
        get
        {
            if (instance == null) instance = FindAnyObjectByType<Pack3DStudio>(FindObjectsInactive.Include);
            return instance;
        }
    }

    [Header("Caméras (même position : l'une filme le sachet, l'autre la bande du haut)")]
    [SerializeField] Camera bodyCamera;
    [SerializeField] Camera topCamera;
    [SerializeField] Vector2Int resolution = new Vector2Int(560, 780);   // même taille que l'image de PackView (560 x 780) : plus grand ne se voyait pas sur téléphone
    [SerializeField] int antiAliasing = 4;

    [Header("Balancement du sachet")]
    [SerializeField] Transform pivot;
    [SerializeField] float swayYaw = 14f;       // degrés, gauche / droite
    [SerializeField] float swayPitch = 4f;      // degrés, haut / bas
    [SerializeField] float swaySpeed = 0.55f;

    [Header("Reflet qui passe sur le métal")]
    [SerializeField] Transform sweepLight;
    [SerializeField] float sweepRadius = 1.6f;
    [SerializeField] float sweepSpeed = 0.7f;

    [System.Serializable]
    class PackLook { public string set; public Material front; }

    [Header("Un recto par album, plus « rare » et « event » (même sachet, seul le matériau change)")]
    [SerializeField] Renderer[] parts;            // PackBody et PackTop
    [SerializeField] Material defaultFront;       // tous les albums
    [SerializeField] PackLook[] looks;
    Material front;

    // set : nom de l'album (CardDatabase.Sets), « rare » ou « event » (Booster.SpecialLook) ; null, "" ou album sans booster à lui = « Tous les albums »
    public void SetAlbum(string set)
    {
        if (front == null) front = defaultFront;
        var look = System.Array.Find(looks, l => l.set == set);
        var next = InLanguage(look != null ? look.front : defaultFront);
        foreach (var part in parts)
        {
            var mats = part.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) if (mats[i] == front) mats[i] = next;
            part.sharedMaterials = mats;
        }
        front = next;
    }

    // Hors du français : même matériau, avec le nom de l'album traduit sur l'image et sur la lueur
    Material spoken;
    Material InLanguage(Material french)
    {
        if (Lang.Code == "fr") return french;
        if (spoken == null) spoken = new Material(french);
        spoken.CopyPropertiesFromMaterial(french);
        string album = french.name.Replace("Pack_", "");
        spoken.SetTexture("_BaseMap", PackText.Write("front", french.GetTexture("_BaseMap"), PackText.OnFront, album));
        spoken.SetTexture("_EmissionMap", PackText.Write("glow", french.GetTexture("_EmissionMap"), PackText.OnFront, album, 0.16f));
        return spoken;
    }

    [HideInInspector] public float calm;   // 1 = sachet bien droit, comme les images du carrousel (PackCarousel)

    RenderTexture bodyRT, topRT;
    int users;

    public Texture BodyTexture => bodyRT;
    public Texture TopTexture => topRT;
    public bool Filming => users > 0;   // compteur de FPS (cheat mode)

    void Awake()
    {
        instance = this;
        if (users == 0) SetOn(false);
    }

    // PackView.OnEnable / OnDisable : le studio filme tant qu'au moins un booster est affiché
    public void AddUser()
    {
        users++;
        if (users == 1) SetOn(true);
    }

    public void RemoveUser()
    {
        users = Mathf.Max(0, users - 1);
        if (users == 0) SetOn(false);
    }

    void SetOn(bool on)
    {
        if (on)
        {
            if (bodyRT == null) bodyRT = NewRT("PackBody");
            if (topRT == null) topRT = NewRT("PackTop");
            bodyRT.Create();
            topRT.Create();
            bodyCamera.targetTexture = bodyRT;
            topCamera.targetTexture = topRT;
        }
        else
        {
            if (bodyRT != null) bodyRT.Release();   // libérées au repos, recréées au prochain affichage
            if (topRT != null) topRT.Release();
        }
        bodyCamera.enabled = on;
        topCamera.enabled = on;
    }

    RenderTexture NewRT(string name)
    {
        // HDR : l'étoile du recto brille assez pour le bloom de l'écran ; transparence autour du sachet
        var rt = new RenderTexture(resolution.x, resolution.y, 24, RenderTextureFormat.ARGBHalf)
        {
            name = name,
            antiAliasing = antiAliasing,
        };
        return rt;
    }

    void Update()
    {
        if (users == 0) return;
        float t = Time.time * swaySpeed;
        pivot.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.8f) * swayPitch * (1f - calm), 180f + Mathf.Sin(t) * swayYaw * (1f - calm), 0f);
        if (sweepLight != null)
        {
            float a = Time.time * sweepSpeed;
            sweepLight.localPosition = new Vector3(Mathf.Cos(a) * sweepRadius, Mathf.Sin(a * 0.7f) * sweepRadius * 0.6f, -1.2f);
        }
    }
}
