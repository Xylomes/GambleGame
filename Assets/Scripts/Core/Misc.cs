using UnityEngine;
using UnityEngine.InputSystem;

// Fait tourner l'objet en continu
public class Spinner : MonoBehaviour
{
    public float speed = 20f;
    void Update() => transform.Rotate(0f, 0f, speed * Time.deltaTime);
}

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

// Garde l'UI dans la zone visible du téléphone (encoche, coins arrondis)
public class SafeArea : MonoBehaviour
{
    Rect last;
    void Update()
    {
        var sa = Screen.safeArea;
        if (sa == last || Screen.width == 0 || Screen.height == 0) return;
        last = sa;
        var rt = (RectTransform)transform;
        rt.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
        rt.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}

// Inclinaison du téléphone (accéléromètre) ; dans l'éditeur, la souris la simule.
// Renvoie un Vector2 entre -1 et 1.
public static class TiltInput
{
    static Vector2 smooth;
    static int frame = -1;

    public static Vector2 Value
    {
        get
        {
            if (frame == Time.frameCount) return smooth;
            frame = Time.frameCount;
            Vector2 target = Vector2.zero;
            var acc = Accelerometer.current;
            if (acc != null)
            {
                if (!acc.enabled) InputSystem.EnableDevice(acc);
                Vector3 a = acc.acceleration.ReadValue();
                target = new Vector2(Mathf.Clamp(a.x * 2f, -1f, 1f), Mathf.Clamp((a.y + 0.6f) * 2f, -1f, 1f));
            }
            else if (Mouse.current != null && Screen.width > 0)
            {
                Vector2 m = Mouse.current.position.ReadValue();
                target = new Vector2(Mathf.Clamp(m.x / Screen.width * 2f - 1f, -1f, 1f), Mathf.Clamp(m.y / Screen.height * 2f - 1f, -1f, 1f));
            }
            smooth = Vector2.Lerp(smooth, target, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
            return smooth;
        }
    }
}
