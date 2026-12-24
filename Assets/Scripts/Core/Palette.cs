using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Couleurs de l'interface au choix (Réglages > Couleurs). La scène et les prefabs restent en or et ivoire :
// à chaque chargement, tout ce qui a ces couleurs prend celles de la palette choisie. Le code utilise Gui.Gold, Gui.Ivory et Gui.Ink.
public static class Palette
{
    public static readonly string[] Names = { "Or", "Blanc lune", "Vert comète", "Aurore", "Rose nébuleuse", "Or rose" };
    public static readonly Color[] Accents = { Hex(0xEFBB55), Hex(0xF2F5FA), Hex(0xC9EE4E), Hex(0x6FE3BF), Hex(0xFF86BE), Hex(0xE3AC98) };
    static readonly Color[] texts = { Hex(0xF4F0E6), Hex(0xDCE1EA), Hex(0xF2F4EC), Hex(0xEAF3F0), Hex(0xF8EEF3), Hex(0xF3EBE7) };
    static readonly Color[] inks = { Hex(0x1A1205), Hex(0x0D1017), Hex(0x141A04), Hex(0x04201A), Hex(0x2A0717), Hex(0x25110B) };
    const string Pref = "palette", GoldText = "#FFCD6E";   // GoldText : titres des crédits, écrits dans le texte

    public static int Current { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        Use(PlayerPrefs.GetInt(Pref, 0));
        SceneManager.sceneLoaded -= OnScene;
        SceneManager.sceneLoaded += OnScene;   // après les Awake (textes déjà traduits), avant les Start
    }

    static void OnScene(Scene scene, LoadSceneMode mode) { foreach (var root in scene.GetRootGameObjects()) Apply(root.transform); }

    static void Use(int i)
    {
        Current = i >= 0 && i < Names.Length ? i : 0;
        Gui.Gold = Accents[Current]; Gui.Ivory = texts[Current]; Gui.Ink = inks[Current];
    }

    // Change la palette : la scène est rechargée, comme pour la langue
    public static void Set(int i)
    {
        PlayerPrefs.SetInt(Pref, i);
        PlayerPrefs.Save();
        Use(i);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // À appeler aussi sur un prefab créé en cours de jeu
    public static T Apply<T>(T root) where T : Component
    {
        if (Current == 0) return root;
        foreach (var g in root.GetComponentsInChildren<Graphic>(true))
        {
            if (g.name == "MasterFrame") continue;   // le cadre doré d'une carte reste doré
            Color c = g.color;
            for (int k = 0; k < 3; k++)
            {
                var set = k == 0 ? Accents : k == 1 ? texts : inks;
                if (!Same(c, set[0])) continue;
                var n = set[Current]; n.a = c.a; g.color = n;
                break;
            }
            if (g is Text t && t.text.Contains(GoldText)) t.text = t.text.Replace(GoldText, Gui.GoldHex);
        }
        foreach (var o in root.GetComponentsInChildren<Shadow>(true))   // contours dorés
            if (Same(o.effectColor, Accents[0])) { var n = Gui.Gold; n.a = o.effectColor.a; o.effectColor = n; }
        return root;
    }

    static bool Same(Color a, Color b) => Mathf.Abs(a.r - b.r) < 0.02f && Mathf.Abs(a.g - b.g) < 0.02f && Mathf.Abs(a.b - b.b) < 0.02f;
    static Color Hex(int h) => new Color((h >> 16) / 255f, (h >> 8 & 255) / 255f, (h & 255) / 255f);
}
