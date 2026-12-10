using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Point d'entrée : construit le Canvas, le fond, les effets, et gère le passage d'un écran à l'autre.
// Il suffit de mettre ce script sur un GameObject vide dans la scène.
public class GameManager : MonoBehaviour
{
    public static GameManager I;

    [HideInInspector] public Canvas canvas;
    [HideInInspector] public RectTransform screens;
    GameScreen current;

    void Awake()
    {
        I = this;
        Application.targetFrameRate = 60;
        Save.Load();
        BuildCanvas();
        Show<HomeScreen>();
        StartCoroutine(PrewarmArt());
    }

    void BuildCanvas()
    {
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        var go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.layer = 5;
        canvas = go.GetComponent<Canvas>();
        // Mode caméra : permet les captures d'écran et, plus tard, des post-effets (bloom...)
        if (Camera.main != null)
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = Camera.main;
            canvas.planeDistance = 5f;
        }
        else canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        var root = (RectTransform)go.transform;
        var world = Gui.Rect("World", root).Stretch();          // tout ce qui tremble avec le screen shake

        var bg = Gui.Rect("Background", world).Stretch(-150f, -150f, -150f, -150f);
        bg.gameObject.AddComponent<Canvas>();                    // canvas séparé : le fond animé ne redessine pas le reste
        bg.gameObject.AddComponent<Starfield>().Build();

        var safe = Gui.Rect("SafeArea", world).Stretch();
        safe.gameObject.AddComponent<SafeArea>();
        screens = Gui.Rect("Screens", safe).Stretch();

        var fx = Gui.Rect("FX", root).Stretch();                 // particules + flash par-dessus tout
        fx.gameObject.AddComponent<Canvas>();
        Juice.Init(gameObject, world, fx);
        Juice.SetupPostFX(Camera.main);

        // Son : il faut un AudioListener (les "oreilles") dans la scène
        if (FindAnyObjectByType<AudioListener>() == null)
            (Camera.main != null ? Camera.main.gameObject : gameObject).AddComponent<AudioListener>();
        Sfx.Init(gameObject);
    }

    // Change d'écran avec un fondu
    public void Show<T>() where T : GameScreen
    {
        if (current != null) current.Exit();
        var rt = Gui.Rect(typeof(T).Name, screens).Stretch();
        var cg = rt.gameObject.AddComponent<CanvasGroup>();
        var s = rt.gameObject.AddComponent<T>();
        s.rt = rt; s.cg = cg;
        s.Init();
        s.Enter();
        current = s;
    }

    // Génère en avance les illustrations des 30 cartes de base (les autres sont générées à la demande)
    IEnumerator PrewarmArt()
    {
        yield return null;
        for (int i = 0; i < 30 && i < CardDatabase.Count; i++)
        {
            Proc.Art(CardDatabase.All[i]);
            yield return null;
        }
    }
}

public abstract class GameScreen : MonoBehaviour
{
    [HideInInspector] public RectTransform rt;
    [HideInInspector] public CanvasGroup cg;

    public abstract void Init();

    public void Enter()
    {
        cg.alpha = 0f;
        rt.localScale = Vector3.one * 1.06f;
        Tween.Fade(cg, 1f, 0.3f);
        Tween.Scale(rt, 1f, 0.45f, Ease.OutCubic);
    }

    public void Exit()
    {
        cg.blocksRaycasts = false;
        Tween.Scale(rt, 0.94f, 0.2f);
        Tween.Fade(cg, 0f, 0.2f, null, 0f, () => Destroy(gameObject));
    }
}
