using UnityEngine;
using UnityEngine.UI;

// Compteur de FPS + indices de performance, visible seulement en cheat mode (Réglages).
// Objet Canvas/FX/FpsCounter de la scène (par-dessus tout) : fond sombre + texte enfant.
// Ligne 1 : images par seconde (moyenne sur 0,5 s), le pire moment des 10 dernières secondes, la pire image.
// Ligne 2 : particules de Juice, caméras de la carte 3D, booster 3D, vitesse du jeu (ralenti / hit-stop).
// Ligne 3 : mémoire C#, temps du processeur et de la puce graphique, taille de l'écran, état thermique (Android).
// Sert à trouver pourquoi le jeu ralentit (ex. après la dernière carte d'un booster).
public class FpsCounter : MonoBehaviour
{
    [SerializeField] Text label;
    [SerializeField] Image background;
    [SerializeField] Card3DStudio card3D;
    [SerializeField] float refresh = 0.5f;          // secondes entre deux mises à jour du texte

    const int History = 20;                         // 20 × 0,5 s = les 10 dernières secondes
    readonly float[] history = new float[History];
    int historyCount, historyNext;

    bool shown;
    float nextCheatCheck, windowTime, worstFrame;
    int windowFrames;
    int thermal = -1;
    float nextThermal;
    string lastText;
    readonly FrameTiming[] timing = new FrameTiming[1];

    void Start() => Show(SettingsScreen.CheatMode);

    void Update()
    {
        float now = Time.unscaledTime;
        if (now >= nextCheatCheck)
        {
            nextCheatCheck = now + 1f;   // pas de lecture de PlayerPrefs à chaque image
            bool cheat = SettingsScreen.CheatMode;
            if (cheat != shown) Show(cheat);
        }
        if (!shown) return;

        float dt = Time.unscaledDeltaTime;
        windowTime += dt;
        windowFrames++;
        if (dt > worstFrame) worstFrame = dt;
        if (windowTime < refresh) return;

        float fps = windowFrames / windowTime;
        history[historyNext] = fps;
        historyNext = (historyNext + 1) % History;
        historyCount = Mathf.Min(historyCount + 1, History);
        float minFps = fps;
        for (int i = 0; i < historyCount; i++) minFps = Mathf.Min(minFps, history[i]);

        if (now >= nextThermal) { nextThermal = now + 2f; ReadThermal(); }

        string cam = card3D != null && card3D.CamerasOn ? "ON (" + card3D.CamerasRendering + " cam.)" : "off";
        string pack = Pack3DStudio.I != null && Pack3DStudio.I.Filming ? "ON" : "off";
        // Temps de calcul du processeur et de la puce graphique : au-dessus de 16 ms, on ne peut pas tenir 60 FPS
        FrameTimingManager.CaptureFrameTimings();
        string times = FrameTimingManager.GetLatestTimings(1, timing) > 0
            ? "CPU " + timing[0].cpuMainThreadFrameTime.ToString("0") + " ms  ·  GPU " + timing[0].gpuFrameTime.ToString("0") + " ms" : "CPU ? GPU ?";

        string text =
            "<b>" + Mathf.RoundToInt(fps) + " FPS</b>   mini 10 s : " + Mathf.RoundToInt(minFps) +
            "   pire image : " + Mathf.RoundToInt(worstFrame * 1000f) + " ms\n" +
            "Particules " + Juice.ParticleCount + "  ·  carte 3D " + cam + "  ·  booster 3D " + pack +
            "  ·  vitesse ×" + Time.timeScale.ToString("0.00") + "\n" +
            "Mémoire C# " + (System.GC.GetTotalMemory(false) >> 20) + " Mo  ·  " + times + "  ·  " + Screen.width + "×" + Screen.height +
            (thermal >= 0 ? "  ·  chauffe " + ThermalName(thermal) : "");
        if (text != lastText) { label.text = text; lastText = text; }   // le texte n'est refait que s'il change

        // Les particules de Juice sont créées dans FX après le compteur : on le remet par-dessus
        var parent = transform.parent;
        if (parent != null && transform.GetSiblingIndex() != parent.childCount - 1) transform.SetAsLastSibling();

        windowTime = 0f;
        windowFrames = 0;
        worstFrame = 0f;
    }

    void Show(bool on)
    {
        shown = on;
        label.enabled = on;
        if (background != null) background.enabled = on;
        windowTime = worstFrame = 0f;
        windowFrames = 0;
        historyCount = historyNext = 0;
        lastText = null;
        if (on) { label.text = "…"; nextThermal = 0f; }
    }

    static string ThermalName(int s)
    {
        switch (s)
        {
            case 0: return "aucune";
            case 1: return "légère";
            case 2: return "moyenne";
            case 3: return "FORTE";
            case 4: return "SÉVÈRE";
            default: return "CRITIQUE";
        }
    }

    // Android 10+ : état thermique (PowerManager.getThermalStatus)
    void ReadThermal()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var power = activity.Call<AndroidJavaObject>("getSystemService", "power"))
                thermal = power.Call<int>("getThermalStatus");
        }
        catch (System.Exception) { thermal = -1; }
#endif
    }
}
