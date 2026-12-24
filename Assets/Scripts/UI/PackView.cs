using UnityEngine;
using UnityEngine.UI;

// Le booster : un sachet 3D (filmé par Pack3DStudio) qu'on coupe en 2 d'un geste (PackSlash).
// La mise en page est dans le prefab Assets/Prefabs/Pack.prefab :
// - View3D (RawImage) : le sachet 3D ;
// - Top (RawImage)    : la bande du haut, filmée à part (même cadrage que View3D) ;
// - Body              : zone invisible qu'on touche ;
// - Coupe (PackSlash) : la trace du doigt et les 2 morceaux du sachet coupé.
public class PackView : MonoBehaviour
{
    public const float W = 480f, H = 680f;

    [SerializeField] RawImage view3D, top3D;
    [SerializeField] Image shine;     // ancien reflet 2D (optionnel)
    public PackSlash slash;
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

    void Update()
    {
        if (shine != null && shine.isActiveAndEnabled)
            shine.rectTransform.anchoredPosition = new Vector2(Mathf.Repeat(Time.time * 260f, 1400f) - 700f, 0f);
    }
}
