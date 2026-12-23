using UnityEngine;
using UnityEngine.UI;

// Barre de menu en bas : Collection, Combat, Boosters (au milieu, sur la bosse dorée), Quiz, Missions.
// Mise en page : objet Canvas/World/SafeArea/NavBar de la scène. Chaque onglet appelle Go(n°) (On Pressed).
// Visible seulement sur les écrans des onglets ; cachée ailleurs (ouverture, équipe, combat...).
public class NavBar : MonoBehaviour
{
    [System.Serializable]
    class Tab { public JuicyButton button; public Graphic icon; public Text label; public GameObject dot; public GameScreen screen; }

    const int Boosters = 0, Collection = 1, Combat = 2, Missions = 4;

    [SerializeField] Tab[] tabs;            // Missions n'a pas d'écran : c'est une fenêtre de l'accueil
    [SerializeField] HomeScreen home;
    [SerializeField] Color on = Gui.Gold, off = new Color(0.70f, 0.71f, 0.75f), locked = new Color(0.38f, 0.39f, 0.44f);

    [Header("Boosters : bosse dorée au milieu")]
    [SerializeField] Image hump;
    [SerializeField] Color ink = new Color(0.10f, 0.07f, 0.02f);   // icône et nom, sur le doré
    [Header("Combat fermé : bulle « Work in progress »")]
    [SerializeField] RectTransform wipBubble;
    [SerializeField] float wipTime = 3f;

    GameScreen current;
    float wipUntil;
    float nextRefresh;

    // Appelé par GameManager à chaque changement d'écran
    public void OnScreen(GameScreen screen)
    {
        current = screen;
        wipBubble.gameObject.SetActive(false);
        gameObject.SetActive(System.Array.Exists(tabs, t => t.screen == screen));
        Refresh();
    }

    public void Refresh()
    {
        nextRefresh = Time.unscaledTime + 0.5f;
        for (int i = 0; i < tabs.Length; i++)
        {
            var c = i == Boosters ? ink : tabs[i].screen == current ? on : i == Combat && !SkyMap.Unlocked && !SkyMap.ConquestOpen ? locked : off;
            tabs[i].icon.color = tabs[i].label.color = c;
        }
        hump.color = current == home ? Color.white : new Color(0.8f, 0.8f, 0.8f);
        tabs[Collection].dot.SetActive(AlbumRewards.FirstPending >= 0);   // un cadeau d'album attend
        tabs[Missions].dot.SetActive(Daily.Waiting > 0);
    }

    void Update()
    {
        if (Time.unscaledTime >= nextRefresh) Refresh();
        if (wipBubble.gameObject.activeSelf && Time.unscaledTime >= wipUntil) wipBubble.gameObject.SetActive(false);
    }

    public void Go(int i)
    {
        if (i == Missions)
        {
            if (current != home) GameManager.I.Show(home);
            home.ToggleMissions();
            return;
        }
        if (i == Combat && SkyMap.ConquestOpen && Save.UniqueOwned >= Conquest.DeckSize) { GameManager.I.Show<ConquestScreen>(); return; }
        if (i == Combat && SkyMap.InProgress)
        {
            tabs[i].button.Wiggle();
            wipUntil = Time.unscaledTime + wipTime;
            wipBubble.gameObject.SetActive(true);
            wipBubble.localScale = Vector3.one * 0.7f;
            Tween.Scale(wipBubble, 1f, 0.3f, Ease.OutBack);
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
