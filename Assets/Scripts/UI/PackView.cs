using UnityEngine;
using UnityEngine.UI;

// Le booster : un sachet 3D (filmé par Pack3DStudio) avec une bande en haut qu'on arrache.
// La mise en page est dans le prefab Assets/Prefabs/Pack.prefab :
// - View3D (RawImage) : le sachet 3D ;
// - Top (RawImage)    : la bande du haut, filmée à part (même cadrage que View3D, pivot au milieu de la bande) ;
//   OpeningScreen la fait s'envoler quand on déchire ;
// - Body              : zone du sachet sous la bande (sert à placer la ligne de déchirure TearLine).
public class PackView : MonoBehaviour
{
    public const float W = 480f, H = 680f;

    public RectTransform body, top, bottom;
    [SerializeField] RawImage view3D, top3D;
    [SerializeField] Image tearLine, shine;     // shine : ancien reflet 2D (optionnel)
    float tear;
    bool registered;

    public RectTransform rt => (RectTransform)transform;
    public Color Tint { set { view3D.color = value; top3D.color = value; } }   // assombri sur les côtés du carrousel

    void OnEnable()
    {
        var studio = Pack3DStudio.I;
        if (studio == null) return;
        studio.AddUser();
        registered = true;
        view3D.texture = studio.BodyTexture;
        top3D.texture = studio.TopTexture;
    }

    void OnDisable()
    {
        if (!registered) return;
        registered = false;
        if (Pack3DStudio.I != null) Pack3DStudio.I.RemoveUser();
    }

    // t de 0 à 1 : avancée de la déchirure
    public void SetTear(float t)
    {
        tear = t;
        tearLine.rectTransform.sizeDelta = new Vector2(W * t, 10f);
    }

    // Position (monde) du bout de la déchirure, pour y faire jaillir des étincelles
    public Vector3 TearPoint => body.TransformPoint(new Vector3(-W * 0.5f + W * tear, body.rect.height * 0.5f, 0f));

    void Update()
    {
        if (shine != null && shine.isActiveAndEnabled)
            shine.rectTransform.anchoredPosition = new Vector2(Mathf.Repeat(Time.time * 260f, 1400f) - 700f, 0f);
    }
}
