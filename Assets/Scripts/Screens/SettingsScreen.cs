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

    [Header("Cheat mode : boutons de triche sur l'accueil")]
    [SerializeField] Toggle cheatToggle;

    // Enregistré à part, comme les volumes (pas dans la partie)
    public static bool CheatMode
    {
        get => PlayerPrefs.GetInt("cheat_mode", 0) == 1;
        set { PlayerPrefs.SetInt("cheat_mode", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    [Header("Commandes de debug")]
    [SerializeField] InputField commandField;
    [SerializeField] Text output;              // dernières réponses (la plus récente en bas)
    [SerializeField] int maxLines = 16;

    [Header("Liste des commandes (bouton COMMANDES)")]
    [SerializeField] GameObject helpPanel;
    [SerializeField] RectTransform helpWindow;
    [SerializeField] RectTransform helpList;           // les lignes sont créées ici à partir du modèle
    [SerializeField] JuicyButton helpRowTemplate;      // modèle d'une ligne (désactivé) : enfants "Syntax" et "Desc"

    readonly List<string> lines = new List<string>();
    float lastSfxTest;

    protected override void OnShow()
    {
        musicSlider.SetValueWithoutNotify(Sfx.MusicVolume);
        sfxSlider.SetValueWithoutNotify(Sfx.Volume);
        UpdateValues();
        cheatToggle.SetIsOnWithoutNotify(CheatMode);
        commandField.SetTextWithoutNotify("");
        helpPanel.SetActive(false);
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

    public void SetCheatMode(bool on) { CheatMode = on; Sfx.Click(); }

    public void SetSfxVolume(float v)
    {
        Sfx.SetVolume(v);
        UpdateValues();
        if (Time.unscaledTime - lastSfxTest > 0.12f) { lastSfxTest = Time.unscaledTime; Sfx.Click(); }   // pour entendre le volume choisi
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

    public void Back() => GameManager.I.Show<HomeScreen>();

    void Print(string s)
    {
        foreach (var l in s.Split('\n')) lines.Add(l);
        while (lines.Count > maxLines) lines.RemoveAt(0);
        output.text = string.Join("\n", lines);
    }
}
