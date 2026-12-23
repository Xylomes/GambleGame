using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Langues du jeu. La clé d'une traduction est le texte français lui-même : une traduction absente s'affiche en français.
// Fichiers : Resources/Lang/<code>.txt, fabriqués par Tools/Lang/build_lang.py (voir ce script pour ajouter une langue).
public static class Lang
{
    public static readonly string[] Codes = { "fr", "en", "es", "de", "it", "pt" };
    public static readonly string[] Names = { "Français", "English", "Español", "Deutsch", "Italiano", "Português" };
    const string Pref = "lang";

    static string code;
    static readonly Dictionary<string, string> texts = new Dictionary<string, string>();
#if UNITY_EDITOR
    public static readonly HashSet<string> Missing = new HashSet<string>();   // pour vérifier : textes demandés mais pas traduits
#endif

    public static string Code { get { if (code == null) Use(Saved()); return code; } }
    public static string Name => Names[System.Array.IndexOf(Codes, Code)];

    // 1er lancement : la langue du téléphone (anglais si elle n'existe pas ici) ; une partie d'avant les langues reste en français
    static string Saved()
    {
        string c = PlayerPrefs.GetString(Pref, "");
        if (System.Array.IndexOf(Codes, c) >= 0) return c;
        c = PlayerPrefs.HasKey(Save.Key) ? "fr" : OfDevice();
        PlayerPrefs.SetString(Pref, c);
        return c;
    }

    static string OfDevice()
    {
        switch (Application.systemLanguage)
        {
            case SystemLanguage.French: return "fr";
            case SystemLanguage.Spanish: return "es";
            case SystemLanguage.German: return "de";
            case SystemLanguage.Italian: return "it";
            case SystemLanguage.Portuguese: return "pt";
            default: return "en";
        }
    }

    // Charge une langue sans l'enregistrer
    public static void Use(string newCode)
    {
        code = newCode;
        texts.Clear();
        var file = code == "fr" ? null : Resources.Load<TextAsset>("Lang/" + code);
        if (file == null) return;
        foreach (var line in file.text.Split('\n'))
        {
            int tab = line.IndexOf('\t');
            if (tab > 0) texts[Key(line.Substring(0, tab).Replace("\\n", "\n"))] = line.Substring(tab + 1).TrimEnd('\r').Replace("\\n", "\n");
        }
    }

    // Change la langue du jeu : la scène est rechargée, tous les textes sont refaits
    public static void Set(string newCode)
    {
        PlayerPrefs.SetString(Pref, newCode);
        PlayerPrefs.Save();
        Use(newCode);
        CardDatabase.Translate();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    static string Key(string s) => s.Replace('\u00a0', ' ');   // espaces insécables : comptent comme des espaces normales

    public static string T(string french)
    {
        if (string.IsNullOrEmpty(french) || Code == "fr") return french;
        if (texts.TryGetValue(Key(french), out var t)) return t;
#if UNITY_EDITOR
        Missing.Add(french);
#endif
        return french;
    }

    // Texte avec des trous : Lang.F("Étage {0}", 12)
    public static string F(string french, params object[] values) => string.Format(T(french), values);

    // Nom (« @clé ») ou phrase (« @clé# ») d'une carte
    public static string Card(string key, string french) => Code != "fr" && texts.TryGetValue(key, out var t) ? t : french;
}
