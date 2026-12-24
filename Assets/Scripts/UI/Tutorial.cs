using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Tuto des nouveaux joueurs : l'écran s'assombrit sauf un « trou » autour de la chose à toucher, avec une bulle d'explication.
// Mise en page et textes : objet Canvas/World/SafeArea/Tuto de la scène (liste « Steps » dans l'Inspector).
// Une étape attend que son écran soit affiché et que sa cible soit visible : pendant ce temps, le joueur joue normalement.
// SaveData.tutorial est un numéro d'étape : si on ajoute des étapes au milieu, corriger les « resume », CombatStep et ConquestStep, et changer Version et Renumber.
public class Tutorial : MonoBehaviour
{
    [System.Serializable]
    class Step
    {
        public string title;
        [TextArea(2, 6)] public string text;
        public GameScreen screen;
        [Tooltip("Ce qui reste éclairé (vide = rien, bulle au milieu)")]
        public RectTransform target;
        [Tooltip("Il faut toucher la cible (un JuicyButton) pour continuer ; sinon un bouton « Suivant »")]
        public bool tap;
        [Tooltip("Seulement pour l'ouverture du booster : la bulle s'affiche pendant ce moment et part dès que le joueur a fait le geste (Busy = ne sert pas)")]
        public OpeningScreen.State during;
        public string button = "Suivant";
        [Tooltip("Étape où reprendre si le jeu est fermé pendant celle-ci")]
        public int resume;
        public UnityEvent onShow;
    }

    public const int CombatStep = 13;     // début de la 2e partie : attend que le combat soit débloqué
    public const int ConquestStep = 17;   // tuto de l'essai Conquête, à part : lancé seulement par la commande /combat
    public const int Done = 99;
    public const int Version = 4;      // 1 (23/12/2026) : 3 étapes dans le premier booster, 1 sur le rangement des cartes ; 2 : tuto du nouveau combat ; 3 : retour du tuto de l'ancien ; 4 (24/12/2026) : combat « Face à face », tuto rejoué dans l'APK ami

    // Anciens numéros enregistrés (3 : collection, 8 : objectif, 9 : combat) → nouveaux ; le tuto du combat est inutile à qui s'est déjà battu
    public static int Renumber(int old, SaveData d)
    {
        int n = old == 3 ? 6 : old == 8 ? 12 : old == 9 ? CombatStep : old;
        if (SkyMap.NewCombat && n == Done) return ConquestStep;   // le combat a beaucoup changé
        return n == CombatStep && Fought(d) ? Done : n;
    }
    static bool Fought(SaveData d) => d.battlesWon + d.battlesLost > 0;

    [SerializeField] Step[] steps;
    [SerializeField] GameObject view;
    [Tooltip("Bandes sombres autour du trou : haut, bas, gauche, droite")]
    [SerializeField] RectTransform[] shades;
    [SerializeField] GameObject holeBlocker;     // empêche de toucher la cible quand elle est seulement montrée
    [SerializeField] RectTransform frame, bubble, here;
    [SerializeField] Text title, body;
    [SerializeField] JuicyButton nextBtn;
    [SerializeField] float padding = 14f, gap = 40f, hereSpace = 110f, readyDelay = 0.45f;

    int step, shown = -1;
    float readyAt = -1f;
    JuicyButton tapped;
    readonly Vector3[] corners = new Vector3[4];
    RectTransform RT => (RectTransform)transform;

    // Étape de départ d'une partie d'avant le tuto (tutorial = -1) : seul un nouveau joueur voit le début
    public static int FirstStep(SaveData d) => d.packsOpened == 0 ? 0 : Fought(d) ? Done : CombatStep;

    void Start() { view.SetActive(false); step = Save.Data.tutorial; }

    void Update()
    {
        if (Save.Data.tutorial != ResumeOf(step)) { Hide(); step = Save.Data.tutorial; }   // partie effacée ou remplacée
        if (SkyMap.NewCombat && step >= CombatStep && step < ConquestStep) GoTo(ConquestStep);   // pas d'ancien combat dans les APK ami et publique
        if (step >= steps.Length) return;
        var s = steps[step];
        if (shown == step)
        {
            if (s.during != OpeningScreen.State.Busy && Phase(s) != s.during) Next();   // le geste est fait
            else Layout();
            return;
        }
        if (s.during != OpeningScreen.State.Busy && GameManager.I.Current == s.screen && Phase(s) == OpeningScreen.State.Summary) { Next(); return; }   // trop tard : tout est déjà retourné
        if (!Ready(s)) { readyAt = -1f; return; }
        if (readyAt < 0f) readyAt = Time.unscaledTime + (s.during > OpeningScreen.State.Tear ? 0f : readyDelay);   // laisse finir le changement d'écran ; carte à toucher : tout de suite, avant que le joueur touche
        else if (Time.unscaledTime >= readyAt) Open();
    }

    static OpeningScreen.State Phase(Step s) => ((OpeningScreen)s.screen).Phase;

    int ResumeOf(int i) => i < steps.Length ? steps[i].resume : Done;

    bool Ready(Step s) => GameManager.I.Current == s.screen && !NewsPanel.IsOpen && !StatsPanel.IsOpen
        && (!s.tap || s.target.gameObject.activeInHierarchy)
        && (s.during == OpeningScreen.State.Busy || Phase(s) == s.during)
        && (step < CombatStep || (step < ConquestStep ? SkyMap.Unlocked && !SkyMap.ConquestOpen : SkyMap.ConquestOpen))
        && !(s.screen is ConquestScreen c && c.Busy);   // l'adversaire montre ses cartes

    void Open()
    {
        var s = steps[step];
        if (s.tap)
        {
            tapped = s.target.GetComponent<JuicyButton>();
            if (!tapped.interactable) { tapped = null; Next(); return; }   // rien à toucher (cadeau déjà pris...) : étape suivante
            tapped.onPressed.AddListener(Next);
        }
        shown = step;
        Stats.Log("tuto_etape", ("etape", step));
        s.onShow.Invoke();
        title.text = Lang.T(s.title);
        body.text = Lang.F(s.text, SkyMap.CardsToUnlock);
        bool gesture = s.during != OpeningScreen.State.Busy;   // le joueur agit dans le trou
        nextBtn.gameObject.SetActive(!s.tap && !gesture);
        nextBtn.label.text = Lang.T(s.button);
        holeBlocker.SetActive(!s.tap && !gesture);
        view.SetActive(true);
        bubble.sizeDelta = new Vector2(bubble.sizeDelta.x, body.preferredHeight + 275f);   // 275 : titre + boutons + marges
        Layout();
        bubble.localScale = Vector3.one * 0.85f;
        Tween.Scale(bubble, 1f, 0.3f, Ease.OutBack);
        Sfx.Whoosh(1.2f);
    }

    // Place le trou sur la cible (elle peut bouger ou grandir), et la bulle du côté où il y a de la place
    void Layout()
    {
        var s = steps[step];
        var area = RT.rect;
        bool hole = s.target != null && s.target.gameObject.activeInHierarchy;
        var r = new Rect(0f, area.yMin - 2000f, 0f, 0f);   // pas de cible : trou hors de l'écran
        if (hole) r = Around(s.target);
        float far = 3000f;
        Set(shades[0], -far, r.yMax, far, far);
        Set(shades[1], -far, -far, far, r.yMin);
        Set(shades[2], -far, r.yMin, r.xMin, r.yMax);
        Set(shades[3], r.xMax, r.yMin, far, r.yMax);
        Set(frame, r.xMin, r.yMin, r.xMax, r.yMax);
        frame.gameObject.SetActive(hole);

        float h = bubble.rect.height, y = 0f;
        bool above = r.center.y < area.center.y;
        float space = s.tap ? hereSpace : gap;
        if (hole) y = above ? r.yMax + space + h / 2f : r.yMin - space - h / 2f;
        y = Mathf.Clamp(y, area.yMin + h / 2f + 20f, area.yMax - h / 2f - 20f);
        bubble.anchoredPosition = new Vector2(0f, y);

        here.gameObject.SetActive(hole && s.tap);
        float bob = 8f * Mathf.Sin(Time.unscaledTime * 6f);
        here.anchoredPosition = new Vector2(Mathf.Clamp(r.center.x, area.xMin + 150f, area.xMax - 150f), above ? r.yMax + 55f + bob : r.yMin - 55f - bob);
    }

    Rect Around(RectTransform t)
    {
        t.GetWorldCorners(corners);
        Vector2 min = RT.InverseTransformPoint(corners[0]), max = RT.InverseTransformPoint(corners[2]);
        var area = RT.rect;
        return Rect.MinMaxRect(Mathf.Max(min.x - padding, area.xMin + 6f), min.y - padding, Mathf.Min(max.x + padding, area.xMax - 6f), max.y + padding);
    }

    static void Set(RectTransform t, float x0, float y0, float x1, float y1)
    {
        t.anchoredPosition = new Vector2((x0 + x1) / 2f, (y0 + y1) / 2f);
        t.sizeDelta = new Vector2(x1 - x0, y1 - y0);
    }

    // Bouton « Suivant », ou cible touchée
    public void Next() { Hide(); GoTo(step + 1 == ConquestStep ? Done : step + 1); }

    // Bouton « Passer » : saute la partie en cours (débuts, ou combat)
    public void Skip() { Stats.Log("tuto_passe", ("etape", step)); Hide(); GoTo(step < CombatStep ? CombatStep : Done); }

    void Hide()
    {
        if (tapped != null) tapped.onPressed.RemoveListener(Next);
        tapped = null;
        shown = -1;
        view.SetActive(false);
    }

    void GoTo(int i)
    {
        step = i < steps.Length ? i : Done;
        readyAt = -1f;
        if (Save.Data.tutorial == ResumeOf(step)) return;   // rien à enregistrer (écrire fait sauter des images)
        Save.Data.tutorial = ResumeOf(step);
        Save.Write();
    }
}
