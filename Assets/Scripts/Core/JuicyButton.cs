using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

// Bouton qui s'écrase quand on appuie, rebondit au relâché, et frétille s'il est désactivé.
// L'action du bouton se règle dans l'Inspector (On Pressed), comme un bouton Unity classique.
public class JuicyButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IPointerExitHandler
{
    public UnityEvent onPressed = new UnityEvent();   // réglé dans l'Inspector
    public System.Action onClick;                      // ou par code (cartes de la collection)
    public bool interactable = true;
    public float baseScale = 1f;
    public Image bg, lip;
    public Text label;
    bool pressed;

    public RectTransform RT => (RectTransform)transform;

    public void OnPointerDown(PointerEventData e)
    {
        pressed = true;
        Tween.Scale(transform, baseScale * 0.9f, 0.08f, Ease.OutQuad);
    }

    public void OnPointerUp(PointerEventData e) => Release();
    public void OnPointerExit(PointerEventData e) => Release();

    void Release()
    {
        if (!pressed) return;
        pressed = false;
        Tween.Scale(transform, baseScale, 0.45f, Ease.OutElastic);
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (e.dragging) return;
        if (!interactable) { Wiggle(); return; }
        Sfx.Click();
        Juice.Burst(transform.position, bg != null ? bg.color : Color.white, 8, 500f, 0.4f, 26f, 0f);
        onClick?.Invoke();
        onPressed?.Invoke();
    }

    public void Wiggle()
    {
        Sfx.Error();
        Tween.Run(transform, Tween.ChRotate, 0.4f, Ease.Linear,
            k => transform.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(k * Mathf.PI * 6f) * 8f * (1f - k)));
    }

    public void SetColor(Color c)
    {
        if (bg != null) bg.color = c;
        if (lip != null) lip.color = Color.Lerp(c, Color.black, 0.45f);
        if (label != null) label.color = c.grayscale > 0.5f ? Gui.Ink : Gui.Ivory;   // toujours lisible sur le fond
    }
}
