using UnityEngine;

// Fait flotter l'objet doucement (haut/bas + légère rotation)
public class Bob : MonoBehaviour
{
    public float amp = 16f, speed = 1.3f, rot = 2.5f;
    Vector2 basePos;
    RectTransform rt;

    void Start() { rt = (RectTransform)transform; basePos = rt.anchoredPosition; }

    void Update()
    {
        float t = Time.time * speed;
        rt.anchoredPosition = basePos + new Vector2(0f, Mathf.Sin(t) * amp);
        rt.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 0.7f) * rot);
    }
}
