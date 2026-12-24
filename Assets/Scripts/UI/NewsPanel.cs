using UnityEngine;
using UnityEngine.UI;

// Fenêtre « Quoi de neuf ? » : s'ouvre une fois sur l'accueil après une mise à jour, avec tout ce qui a changé depuis la dernière version vue.
// Mise en page et textes : objet Canvas/World/SafeArea/News de la scène (liste « Releases » dans l'Inspector, la plus récente en premier).
// À chaque nouvel APK : changer Player Settings > Version, ajouter une entrée ici, et ses traductions dans Tools/Lang/interface.txt.
public class NewsPanel : MonoBehaviour
{
    [System.Serializable]
    class Item { public string title; [TextArea(1, 4)] public string text; }
    [System.Serializable]
    class Release { public string version; [Tooltip("Seulement dans les APK ami et publique (nouveau combat)")] public bool friendOnly; public Item[] items; }

    const string SeenKey = "news_seen";   // dernière version dont les nouveautés ont été vues

    public static bool IsOpen { get; private set; }   // le tuto attend que la fenêtre soit fermée

    [SerializeField] Release[] releases;
    [SerializeField] GameObject view;
    [SerializeField] RectTransform window;
    [SerializeField] Text versionText, body;
    [SerializeField] ScrollRect scroll;

    void Awake()
    {
        view.SetActive(false);
        IsOpen = false;
        if (releases[0].version != Application.version) Debug.LogError("[NewsPanel] Pas de nouveautés écrites pour la version " + Application.version);
    }

    void Start()
    {
        if (PlayerPrefs.GetString(SeenKey, "") == Application.version) return;
        if (Save.Data.packsOpened == 0) { MarkSeen(); return; }   // nouveau joueur : tout est nouveau, le tuto suffit
        string news = Since(PlayerPrefs.GetString(SeenKey, ""));
        if (news == "") MarkSeen(); else Open(news);   // rien pour cette version du jeu (nouveautés réservées aux amis)
    }

    void Open(string news)
    {
        IsOpen = true;
        versionText.text = Lang.F("Version {0}", Application.version);
        body.text = news;
        view.SetActive(true);
        // aussi haute que le texte, sans dépasser de l'écran (370 : titre + bouton + marges) ; au-delà, on fait défiler
        window.sizeDelta = new Vector2(window.sizeDelta.x, Mathf.Min(body.preferredHeight + 370f, ((RectTransform)transform).rect.height - 80f));
        scroll.verticalNormalizedPosition = 1f;
        window.localScale = Vector3.one * 0.85f;
        Tween.Scale(window, 1f, 0.3f, Ease.OutBack);
    }

    // Nouveautés de toutes les versions sorties après « seen » (inconnue : version d'avant cette fenêtre, donc toute la liste)
    string Since(string seen)
    {
        int count = System.Array.FindIndex(releases, r => r.version == seen);
        if (count < 0) count = releases.Length;
        var s = new System.Text.StringBuilder();
        for (int i = 0; i < count; i++)
            if (!releases[i].friendOnly || SkyMap.NewCombat) foreach (var item in releases[i].items)
                s.Append(s.Length > 0 ? "\n\n" : "").Append("<color=" + Gui.GoldHex + "><b>").Append(Lang.T(item.title)).Append("</b></color>\n").Append(Lang.T(item.text));
        return s.ToString();
    }

    // Bouton « C'est parti ! » (réglé dans l'Inspector)
    public void Close()
    {
        MarkSeen();
        IsOpen = false;
        view.SetActive(false);
    }

    static void MarkSeen()
    {
        PlayerPrefs.SetString(SeenKey, Application.version);
        PlayerPrefs.Save();
    }
}
