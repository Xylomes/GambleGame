using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

// Point d'entrée : gère le passage d'un écran à l'autre.
// Toute l'interface (Canvas, fond, écrans, boutons...) est construite dans la scène Main : voir la Hierarchy.
public class GameManager : MonoBehaviour
{
    public static GameManager I;

    public Canvas canvas;
    [Tooltip("Les écrans du jeu (enfants de Canvas/World/SafeArea/Screens)")]
    public GameScreen[] screens;
    [Tooltip("L'écran affiché au lancement")]
    public GameScreen firstScreen;
    [Tooltip("La barre de menu du bas")]
    public NavBar nav;

    GameScreen current;
    public GameScreen Current => current;

    void Awake()
    {
        I = this;
        Application.targetFrameRate = 60;
        Save.Load();

        // Le module d'entrée UI doit avoir ses actions (souris / doigt)
        var module = FindAnyObjectByType<InputSystemUIInputModule>();
        if (module != null && module.actionsAsset == null) module.AssignDefaultActions();

        foreach (var s in screens) s.gameObject.SetActive(false);
    }

    void Start()
    {
        Show(firstScreen);
        StartCoroutine(PrewarmArt());
        PackNotifications.Init();
    }

    // Jeu en arrière-plan : programme la notification « 10 boosters prêts » ; retour : l'annule
    void OnApplicationPause(bool paused) => PackNotifications.OnPause(paused);

    // Change d'écran (animation « Voyage » : on avance dans l'espace, on recule en revenant à l'accueil)
    public void Show<T>() where T : GameScreen
    {
        foreach (var s in screens) if (s is T) { Show(s); return; }
        Debug.LogError("Écran introuvable dans GameManager.screens : " + typeof(T).Name);
    }

    public void Show(GameScreen next)
    {
        if (next == null) return;
        bool back = next == firstScreen;
        if (current != null && current != next) { current.Exit(back); Starfield.Warp(back ? -1f : 1f); }
        current = next;
        next.Enter(back);
        nav.OnScreen(next);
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

// Base des écrans. Chaque écran est un objet de la scène (désactivé quand il n'est pas affiché),
// avec un CanvasGroup pour le fondu.
[RequireComponent(typeof(CanvasGroup))]
public abstract class GameScreen : MonoBehaviour
{
    public RectTransform rt => (RectTransform)transform;
    public CanvasGroup cg => GetComponent<CanvasGroup>();

    // Remet l'écran dans son état de départ, à chaque fois qu'il s'affiche
    protected abstract void OnShow();

    // back = on recule : l'écran arrive de devant au lieu d'arriver du fond
    public void Enter(bool back)
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        cg.blocksRaycasts = true;
        OnShow();
        cg.alpha = 0f;
        rt.localScale = Vector3.one * (back ? 1.5f : 0.6f);
        Tween.Fade(cg, 1f, 0.3f, null, 0.1f);
        Tween.Scale(rt, 1f, 0.55f, Ease.OutCubic);
    }

    public void Exit(bool back)
    {
        cg.blocksRaycasts = false;
        Tween.Scale(rt, back ? 0.6f : 1.8f, 0.3f, Ease.InQuad);
        Tween.Fade(cg, 0f, 0.25f, null, 0f, () => gameObject.SetActive(false));
    }
}
