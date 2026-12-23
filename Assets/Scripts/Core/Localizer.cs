using UnityEngine;
using UnityEngine.UI;

// Traduit au lancement les textes fixes de cet objet et de ses enfants (écrits en français dans la scène ou le prefab).
[DefaultExecutionOrder(-1000)]
public class Localizer : MonoBehaviour
{
    void Awake()
    {
        if (Lang.Code == "fr") return;
        foreach (var t in GetComponentsInChildren<Text>(true)) t.text = Lang.T(t.text);
    }
}
