using UnityEngine;
using UnityEngine.UI;

// Le booster : un sachet avec un bord dentelé en haut qu'on déchire.
// La mise en page est dans le prefab Assets/Prefabs/Pack.prefab.
public class PackView : MonoBehaviour
{
    public const float W = 480f, H = 680f;
    const float BodyH = H - 110f;

    public RectTransform body, top, bottom;
    [SerializeField] Image tearLine, shine;
    float tear;

    public RectTransform rt => (RectTransform)transform;

    // t de 0 à 1 : avancée de la déchirure
    public void SetTear(float t)
    {
        tear = t;
        tearLine.rectTransform.sizeDelta = new Vector2(W * t, 10f);
    }

    // Position (monde) du bout de la déchirure, pour y faire jaillir des étincelles
    public Vector3 TearPoint => body.TransformPoint(new Vector3(-W * 0.5f + W * tear, BodyH * 0.5f, 0f));

    void Update()
    {
        shine.rectTransform.anchoredPosition = new Vector2(Mathf.Repeat(Time.time * 260f, 1400f) - 700f, 0f);
    }
}
