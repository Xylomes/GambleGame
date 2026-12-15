using UnityEngine;

// Garde l'UI dans la zone visible du téléphone (encoche, coins arrondis)
public class SafeArea : MonoBehaviour
{
    Rect last;
    Vector2Int lastScreen;

    void Update()
    {
        var sa = Screen.safeArea;
        var screen = new Vector2Int(Screen.width, Screen.height);
        if (screen.x == 0 || screen.y == 0 || (sa == last && screen == lastScreen)) return;
        last = sa;
        lastScreen = screen;
        // Bornée à l'écran : dans l'éditeur, safeArea peut être plus grande que l'écran (ex. 1080×2160 pour une Game view de 321×531),
        // ce qui envoyait toute l'interface hors de l'écran.
        var rt = (RectTransform)transform;
        rt.anchorMin = new Vector2(Mathf.Clamp01(sa.xMin / screen.x), Mathf.Clamp01(sa.yMin / screen.y));
        rt.anchorMax = new Vector2(Mathf.Clamp01(sa.xMax / screen.x), Mathf.Clamp01(sa.yMax / screen.y));
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
