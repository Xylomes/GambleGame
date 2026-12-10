using UnityEngine;
using UnityEngine.InputSystem;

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
