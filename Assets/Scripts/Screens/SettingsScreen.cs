using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Écran Réglages (idée 6) : volume de la musique, volume des effets sonores,
// et en dessous l'invite de commandes de debug (ex. « /give hyper », voir DebugCommands).
// Mise en page : objet Canvas/World/SafeArea/Screens/SettingsScreen de la scène.
// Les curseurs, le champ et les boutons appellent les méthodes publiques ci-dessous (réglées dans l'Inspector).
public class SettingsScreen : GameScreen
{
    [Header("Volumes")]
    [SerializeField] Slider musicSlider;
    [SerializeField] Slider sfxSlider;
    [SerializeField] Text musicValue, sfxValue;

    [Header("Notification quand les 10 boosters sont prêts (PackNotifications)")]
    [SerializeField] Toggle notifToggle;

    [Header("Statistiques (Stats) : cocher ouvre la fenêtre qui demande l'accord")]
    [SerializeField] Toggle statsToggle;
    [SerializeField] StatsPanel statsPanel;

    [Header("Cheat mode : boutons de triche sur l'accueil")]
    [SerializeField] Toggle cheatToggle;

    static readonly bool noCheat = SkyMap.FriendBuild || SkyMap.PublicBuild;

    // Enregistré à part, comme les volumes (pas dans la partie)
    public static bool CheatMode
    {
        get => !noCheat && PlayerPrefs.GetInt("cheat_mode", 0) == 1;
        set { PlayerPrefs.SetInt("cheat_mode", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    [Header("Ma partie : code de sauvegarde à garder ailleurs (Save.ToCode)")]
    [SerializeField] GameObject savePanel;
    [SerializeField] RectTransform saveWindow;
    [SerializeField] Text saveTitle, saveBody;
    [SerializeField] JuicyButton saveConfirm, saveClose;
    string foundSave;   // partie lue dans le presse-papiers, en attente de confirmation

    [Header("Langue du jeu (Lang) : un bouton par langue, dans l'ordre de Lang.Codes")]
    [SerializeField] JuicyButton langBtn;
    [SerializeField] GameObject langPanel;
    [SerializeField] RectTransform langWindow;
    [SerializeField] JuicyButton[] langChoices;
    [SerializeField] Image langFlag;       // drapeau de la langue actuelle, sur langBtn
    [SerializeField] Sprite[] langFlags;   // dans l'ordre de Lang.Codes (Tools/Lang/make_flags.py)

    [Header("Couleurs de l'interface (Palette) : un bouton par palette, dans l'ordre de Palette.Names")]
    [SerializeField] JuicyButton colorBtn;
    [SerializeField] GameObject colorPanel;
    [SerializeField] RectTransform colorWindow;
    [SerializeField] JuicyButton[] colorChoices;
    [SerializeField] GameObject[] colorChecks;   // coche de la palette actuelle

    [Header("Commandes de debug")]
    [Tooltip("Objets de la console (titre, champ, OK, COMMANDES, réponses) : visibles seulement en cheat mode")]
    [SerializeField] GameObject[] consoleObjects;
    [SerializeField] InputField commandField;
    [SerializeField] Text output;              // dernières réponses (la plus récente en bas)
    [SerializeField] int maxLines = 16;

    [Header("Liste des commandes (bouton COMMANDES)")]
    [SerializeField] GameObject helpPanel;
    [SerializeField] RectTransform helpWindow;
    [SerializeField] RectTransform helpList;           // les lignes sont créées ici à partir du modèle
    [SerializeField] JuicyButton helpRowTemplate;      // modèle d'une ligne (désactivé) : enfants "Syntax" et "Desc"

    [Header("Crédits (bouton CRÉDITS) : le texte du jeu est dans CreditsPanel/.../Content/Intro, les photos sont ajoutées par code")]
    [SerializeField] GameObject creditsPanel;
    [SerializeField] RectTransform creditsWindow;
    [SerializeField] ScrollRect creditsScroll;
    [SerializeField] Text creditsSectionTemplate;   // modèle d'un titre d'album (désactivé)
    [SerializeField] Text creditsBodyTemplate;      // modèle d'un bloc de lignes (désactivé)
    [SerializeField] int creditsLinesPerBlock = 40; // un Text ne peut pas contenir trop de lettres : on coupe en blocs

    readonly List<string> lines = new List<string>();
    bool creditsBuilt;
    float lastSfxTest;

    protected override void OnShow()
    {
        musicSlider.SetValueWithoutNotify(Sfx.MusicVolume);
        sfxSlider.SetValueWithoutNotify(Sfx.Volume);
        UpdateValues();
        cheatToggle.SetIsOnWithoutNotify(CheatMode);
        statsToggle.SetIsOnWithoutNotify(Stats.On);
        if (noCheat)   // pas de case « Cheat mode » : les deux autres se mettent au milieu du cadre
        {
            cheatToggle.gameObject.SetActive(false);
            ((RectTransform)notifToggle.transform).anchoredPosition = new Vector2(0f, -735f);
            ((RectTransform)statsToggle.transform).anchoredPosition = new Vector2(0f, -829f);
        }
        ShowConsole(CheatMode);
        notifToggle.SetIsOnWithoutNotify(PackNotifications.Enabled);
        commandField.SetTextWithoutNotify("");
        helpPanel.SetActive(false);
        creditsPanel.SetActive(false);
        savePanel.SetActive(false);
        langPanel.SetActive(false);
        colorPanel.SetActive(false);
        colorBtn.label.text = Lang.F("Couleurs : {0}", Lang.T(Palette.Names[Palette.Current]));
        langBtn.label.text = Lang.F("Langue : {0}", Lang.Name);
        langFlag.sprite = langFlags[System.Array.IndexOf(Lang.Codes, Lang.Code)];
        if (lines.Count == 0) Print("Tape une commande puis Entrée, ou touche COMMANDES pour les voir toutes.");
    }

    void UpdateValues()
    {
        musicValue.text = Mathf.RoundToInt(Sfx.MusicVolume * 100f) + " %";
        sfxValue.text = Mathf.RoundToInt(Sfx.Volume * 100f) + " %";
    }

    // ---------- Actions (réglées dans l'Inspector) ----------

    public void SetMusicVolume(float v)
    {
        Sfx.MusicVolume = v;
        UpdateValues();
    }

    public void SetCheatMode(bool on) { CheatMode = on; ShowConsole(on); Sfx.Click(); }

    void ShowConsole(bool on) { foreach (var o in consoleObjects) o.SetActive(on); }

    public void SetStats(bool on)
    {
        Sfx.Click();
        if (on) statsPanel.Open(() => statsToggle.SetIsOnWithoutNotify(Stats.On));
        else Stats.Set(false);
    }

    public void SetNotifications(bool on) { PackNotifications.Enabled = on; Sfx.Click(); }

    public void SetSfxVolume(float v)
    {
        Sfx.SetVolume(v);
        UpdateValues();
        if (Time.unscaledTime - lastSfxTest > 0.12f) { lastSfxTest = Time.unscaledTime; Sfx.Click(); }   // pour entendre le volume choisi
    }

    // ---------- Langue ----------

    public void ShowLanguages()
    {
        for (int i = 0; i < langChoices.Length; i++)
        {
            langChoices[i].label.text = Lang.Names[i];
            langChoices[i].SetColor(Lang.Codes[i] == Lang.Code ? Gui.Gold : Gui.Grey);
        }
        langPanel.SetActive(true);
        langPanel.transform.SetAsLastSibling();
        langWindow.localScale = Vector3.one * 0.8f;
        Tween.Scale(langWindow, 1f, 0.35f, Ease.OutBack);
    }

    public void HideLanguages() => langPanel.SetActive(false);

    public void PickLanguage(int i)
    {
        if (Lang.Codes[i] == Lang.Code) HideLanguages();
        else
        {
            Stats.Log("reglage", ("reglage", "langue"), ("valeur", Lang.Codes[i]));
            Lang.Set(Lang.Codes[i]);
        }
    }

    // ---------- Couleurs ----------

    public void ShowColors()
    {
        for (int i = 0; i < colorChoices.Length; i++)
        {
            colorChoices[i].label.text = Lang.T(Palette.Names[i]);
            colorChoices[i].SetColor(Palette.Accents[i]);   // chaque bouton montre sa couleur
            colorChecks[i].SetActive(i == Palette.Current);
        }
        colorPanel.SetActive(true);
        colorPanel.transform.SetAsLastSibling();
        colorWindow.localScale = Vector3.one * 0.8f;
        Tween.Scale(colorWindow, 1f, 0.35f, Ease.OutBack);
    }

    public void HideColors() => colorPanel.SetActive(false);

    public void PickColor(int i)
    {
        if (i == Palette.Current) HideColors();
        else
        {
            Stats.Log("reglage", ("reglage", "couleur"), ("valeur", Palette.Names[i]));
            Palette.Set(i);
        }
    }

    // ---------- Ma partie ----------

    public void CopySave()
    {
        GUIUtility.systemCopyBuffer = Save.ToCode();
        ShowSave(Lang.T("Code copié !"), Lang.F("Colle-le tout de suite dans un message à toi-même (WhatsApp, notes, mail...) et garde-le.\n\nIl contient tes {0} cartes d'aujourd'hui. Pense à en refaire un de temps en temps.", Save.UniqueOwned), null);
    }

    public void FindSave()
    {
        foundSave = Save.FromCode(GUIUtility.systemCopyBuffer, out var found);
        if (foundSave == null)
            ShowSave(Lang.T("Pas de code trouvé"), Lang.T("Copie d'abord ton code en entier (il commence par SUPERNOVA1), puis reviens ici."), null);
        else
            ShowSave(Lang.T("Partie trouvée"), Lang.F("Elle contient {0} cartes et {1} poussière d'étoile.\n\nElle va remplacer ta partie actuelle ({2} cartes).",
                Save.CountCards(found), found.dust, Save.UniqueOwned), Lang.T("Remplacer"));
    }

    // confirm : texte du bouton qui remplace la partie (null = simple message)
    void ShowSave(string head, string text, string confirm)
    {
        saveTitle.text = head;
        saveBody.text = text;
        saveConfirm.gameObject.SetActive(confirm != null);
        if (confirm != null) saveConfirm.label.text = confirm;
        saveClose.label.text = confirm != null ? Lang.T("Annuler") : "OK";
        savePanel.SetActive(true);
        savePanel.transform.SetAsLastSibling();
        saveWindow.localScale = Vector3.one * 0.8f;
        Tween.Scale(saveWindow, 1f, 0.35f, Ease.OutBack);
    }

    public void CloseSave() => savePanel.SetActive(false);

    public void ReplaceSave()
    {
        Save.Replace(foundSave);
        GameManager.I.Show<HomeScreen>();
    }

    // Champ de commande : On Submit (touche Entrée), ou bouton OK
    public void Submit(string text)
    {
        text = (text ?? "").Trim();
        if (text.Length == 0) return;
        Print("<color=#9AA4FF>> " + text + "</color>");
        string answer = DebugCommands.Run(text);
        if (answer.Length > 0) Print(answer);
        commandField.SetTextWithoutNotify("");
        commandField.ActivateInputField();   // on peut retaper tout de suite
        if (answer.Contains("Erreur")) { Sfx.Error(); Tween.Punch(output.rectTransform, 0.05f, 0.25f); }
        else Sfx.Ding();
    }

    public void SubmitButton() => Submit(commandField.text);

    // Bouton COMMANDES : fenêtre avec toutes les commandes ; toucher une commande l'écrit dans la console
    public void ShowHelp()
    {
        if (helpList.childCount <= 1) BuildHelp();
        helpPanel.SetActive(true);
        helpPanel.transform.SetAsLastSibling();
        helpWindow.localScale = Vector3.one * 0.8f;
        Tween.Scale(helpWindow, 1f, 0.35f, Ease.OutBack);
    }

    public void HideHelp() => helpPanel.SetActive(false);

    void BuildHelp()
    {
        helpRowTemplate.gameObject.SetActive(false);
        foreach (var e in DebugCommands.Entries)
        {
            var row = Instantiate(helpRowTemplate, helpList, false);
            row.name = "Row " + e.syntax;
            row.gameObject.SetActive(true);
            row.transform.Find("Syntax").GetComponent<Text>().text = e.syntax;
            row.transform.Find("Desc").GetComponent<Text>().text = e.description;
            string example = e.example;
            row.onClick = () =>
            {
                HideHelp();
                commandField.text = example;
                commandField.ActivateInputField();
                Tween.Delay(this, 0.05f, () => commandField.MoveTextEnd(false));   // curseur à la fin, prêt à compléter
            };
        }
    }

    // Bouton CRÉDITS : fenêtre qui défile avec les crédits du jeu puis ceux de chaque photo, album par album
    public void ShowCredits()
    {
        if (!creditsBuilt) BuildCredits();
        creditsPanel.SetActive(true);
        creditsPanel.transform.SetAsLastSibling();
        creditsScroll.verticalNormalizedPosition = 1f;
        creditsWindow.localScale = Vector3.one * 0.8f;
        Tween.Scale(creditsWindow, 1f, 0.35f, Ease.OutBack);
    }

    public void HideCredits() => creditsPanel.SetActive(false);

    void BuildCredits()
    {
        creditsBuilt = true;
        creditsSectionTemplate.gameObject.SetActive(false);
        creditsBodyTemplate.gameObject.SetActive(false);
        var content = creditsSectionTemplate.transform.parent;
        var sb = new System.Text.StringBuilder();
        foreach (var set in CardDatabase.Sets)
        {
            var cards = CardDatabase.InSet(set);
            var title = Instantiate(creditsSectionTemplate, content, false);
            title.name = "Section " + set;
            title.text = CardDatabase.SetUpper(set) + "  <size=26><color=#B3B3D9>(" + Lang.F("{0} photos", cards.Count) + ")</color></size>";
            title.gameObject.SetActive(true);
            for (int i = 0; i < cards.Count; i += creditsLinesPerBlock)
            {
                sb.Clear();
                for (int k = i; k < Mathf.Min(i + creditsLinesPerBlock, cards.Count); k++)
                {
                    var c = cards[k];
                    if (sb.Length > 0) sb.Append('\n');
                    sb.Append("<b>").Append(c.name).Append("</b>  ");
                    sb.Append(string.IsNullOrEmpty(c.credit) ? Lang.T("auteur inconnu") : c.credit);
                    if (!string.IsNullOrEmpty(c.license)) sb.Append("  <color=#8F8FB8>· ").Append(License(c.license)).Append("</color>");
                    int file = c.source.IndexOf("File:");   // nom du fichier sur Wikimedia Commons : les licences CC demandent le titre et le lien
                    if (file >= 0) sb.Append("  <color=#8F8FB8>· ").Append(System.Uri.UnescapeDataString(c.source.Substring(file + 5)).Replace('_', ' ')).Append("</color>");
                }
                var body = Instantiate(creditsBodyTemplate, content, false);
                body.name = "Photos " + set + " " + (i / creditsLinesPerBlock + 1);
                body.text = sb.ToString();
                body.gameObject.SetActive(true);
            }
        }
    }

    static string License(string l)
    {
        switch (l)
        {
            case "Public domain": return Lang.T("domaine public");
            case "Attribution": return Lang.T("attribution");
            default: return l;
        }
    }

    public void Back() => GameManager.I.Show<HomeScreen>();

    void Print(string s)
    {
        foreach (var l in s.Split('\n')) lines.Add(l);
        while (lines.Count > maxLines) lines.RemoveAt(0);
        output.text = string.Join("\n", lines);
    }
}
