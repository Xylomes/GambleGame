using UnityEngine;
using UnityEngine.UI;

// Barre de menu en bas : Boosters, Collection, Combat, Quiz, Missions.
// Mise en page : objet Canvas/World/SafeArea/NavBar de la scène. Chaque onglet appelle Go(n°) (On Pressed).
// Visible seulement sur les écrans des onglets ; cachée ailleurs (ouverture, équipe, combat...).
public class NavBar : MonoBehaviour
{
    [System.Serializable]
    class Tab { public JuicyButton button; public Graphic icon; public Text label; public GameObject dot; public GameScreen screen; }

    const int Collection = 1, Combat = 2, Missions = 4;

    [SerializeField] Tab[] tabs;            // Missions n'a pas d'écran : c'est une fenêtre de l'accueil
    [SerializeField] HomeScreen home;
    [SerializeField] Color on = Gui.Gold, off = new Color(0.70f, 0.71f, 0.75f), locked = new Color(0.38f, 0.39f, 0.44f);

    GameScreen current;
    float nextRefresh;

    // Appelé par GameManager à chaque changement d'écran
    public void OnScreen(GameScreen screen)
    {
        current = screen;
        gameObject.SetActive(System.Array.Exists(tabs, t => t.screen == screen));
        Refresh();
    }

    public void Refresh()
    {
        nextRefresh = Time.unscaledTime + 0.5f;
        for (int i = 0; i < tabs.Length; i++)
        {
            var c = tabs[i].screen == current ? on : i == Combat && !SkyMap.Unlocked ? locked : off;
            tabs[i].icon.color = tabs[i].label.color = c;
        }
        tabs[Collection].dot.SetActive(AlbumRewards.FirstPending >= 0);   // un cadeau d'album attend
        tabs[Missions].dot.SetActive(Daily.Waiting > 0);
    }

    void Update() { if (Time.unscaledTime >= nextRefresh) Refresh(); }

    public void Go(int i)
    {
        if (i == Missions)
        {
            if (current != home) GameManager.I.Show(home);
            home.ToggleMissions();
            return;
        }
        if (i == Combat && !SkyMap.Unlocked)
        {
            tabs[i].button.Wiggle();
            if (current != home) GameManager.I.Show(home);
            home.ExplainCombatLock();
            return;
        }
        if (tabs[i].screen != current) GameManager.I.Show(tabs[i].screen);
        else if (current == home) home.CloseMissions();
    }
}
