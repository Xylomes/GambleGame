using System;
using System.Collections.Generic;
using UnityEngine;

// Type d'illustration générée pour la carte (utilisée seulement si la carte n'a pas de photo)
public enum Visual { Asteroid, Belt, Moon, Planet, Ocean, Lava, GasGiant, Ringed, Star, DoubleStar, Pulsar, Magnetar, Comet, Nebula, Dust, BlackHole, Quasar, Galaxy }

[Serializable]
public class CardStat
{
    public string label;   // ex. "Diamètre"
    public string value;   // ex. "6 779 km"
}

public class CardDef
{
    public int id;          // position dans la liste (change si on ajoute des cartes) : sert seulement pendant la partie
    public string key;      // identifiant STABLE (ex. "planet:mars") : c'est lui qui est enregistré dans la sauvegarde
    public string name;     // dans la langue du jeu (CardDatabase.Translate)
    public string family;   // ex. "Planète", "Lune de Jupiter"
    public Rarity rarity;
    public Visual visual;
    public Color c1, c2;    // couleurs principales (illustration de secours)
    public float size;      // taille de l'objet dans l'illustration de secours (0..1)
    public string flavor;   // petite phrase d'ambiance, dans la langue du jeu
    public string frName, frFlavor;   // en français
    public CardStat[] stats = new CardStat[0];
    public string photo;    // nom de la photo dans Resources/Cards/Photos (vide = illustration générée)
    public float ratio;     // largeur / hauteur de la photo
    public string credit, license, source;   // crédits de la photo
    public string set;      // nom du set (album) de la carte, ex. "SYSTÈME SOLAIRE"
    public int setNumber;   // numéro de la carte dans son set (1, 2, 3...)
    public int kind;        // grand type pour le filtre de la collection (index dans CardDatabase.Kinds), calculé d'après la famille
    public string searchText; // texte où cherche la recherche par nom : nom + numéro de catalogue (ex. "M31", "C14", "Messier 31")
    public int Number => id + 1;   // numéro dans le grand album (toutes les cartes)
    public int SetCount => CardDatabase.InSet(set).Count;
    public bool HasPhoto => !string.IsNullOrEmpty(photo);
    public bool FullArt => rarity >= Rarity.Nebuleuse;   // photo sur toute la carte (Nébuleuse, Supernova)
    public bool Is3D => true;   // toutes les cartes en vraie 3D (Card3DDisplay) depuis le 15/12/2026 (le faux effet 3D des cartes 2D déformait la photo) ; couronne et braises restent pour les Supernova (SupernovaFX)
}

// Toutes les cartes du jeu. Elles sont lues dans Assets/Resources/Cards/cards.json,
// fabriqué par Tools/CardData/build_cards.py (pour ajouter des cartes : modifier ce script et le relancer).
public static class CardDatabase
{
    public const string GameName = "SUPERNOVA TCG";
    public const string Astronauts = "ASTRONAUTES";      // album absent de la version publique
    public const string JsonPath = "Cards/cards";          // dans Resources
    public const string PhotoFolder = "Cards/Photos/";     // dans Resources

    public static readonly List<CardDef> All = new List<CardDef>();
    public static readonly List<string> Sets = new List<string>();   // noms des sets, dans l'ordre du fichier
    static readonly Dictionary<string, List<CardDef>> bySet = new Dictionary<string, List<CardDef>>();
    static readonly Dictionary<string, CardDef> byKey = new Dictionary<string, CardDef>();
    static readonly List<CardDef>[] byRarity = new List<CardDef>[RarityInfo.Count];

    // ---------- Format du fichier JSON ----------
    [Serializable] class JsonFile { public string set; public JsonCard[] cards; }
    [Serializable] class JsonCard
    {
        public string key, set, name, family, rarity, visual, c1, c2, flavor, photo, credit, license, source;
        public float size, ratio;
        public CardStat[] stats;
    }

    static CardDatabase()
    {
        var asset = Resources.Load<TextAsset>(JsonPath);
        if (asset == null) Debug.LogError("[CardDatabase] Fichier introuvable : Resources/" + JsonPath + ".json");
        else
        {
            var file = JsonUtility.FromJson<JsonFile>(asset.text);
            // Chaque carte peut avoir son set ; sinon elle prend le set général du fichier
            foreach (var j in file.cards)
                if (!SkyMap.PublicBuild || j.set != Astronauts) AddFromJson(j, string.IsNullOrEmpty(j.set) ? (file.set ?? GameName) : j.set);
        }

        Translate();

        // Listes par rareté, préparées une fois pour les tirages
        for (int i = 0; i < RarityInfo.Count; i++)
        {
            byRarity[i] = All.FindAll(c => (int)c.rarity == i);
            if (byRarity[i].Count == 0) Debug.LogError("[CardDatabase] Aucune carte de rareté " + RarityInfo.Names[i] + " : les boosters ne pourront pas en tirer.");
        }
    }

    static void AddFromJson(JsonCard j, string set)
    {
        if (string.IsNullOrEmpty(j.key) || byKey.ContainsKey(j.key))
        {
            Debug.LogError("[CardDatabase] Clé vide ou en double : '" + j.key + "' (" + j.name + ")");
            return;
        }
        var c = new CardDef
        {
            id = All.Count, key = j.key, frName = j.name, family = j.family ?? "",
            rarity = ParseRarity(j.rarity), visual = ParseVisual(j.visual),
            c1 = Hex(j.c1), c2 = Hex(j.c2), size = j.size, frFlavor = j.flavor ?? "",
            stats = j.stats ?? new CardStat[0],
            photo = j.photo ?? "", ratio = j.ratio > 0f ? j.ratio : 1f, credit = j.credit ?? "", license = j.license ?? "", source = j.source ?? "",
        };
        All.Add(c);
        byKey[c.key] = c;
        if (!bySet.TryGetValue(set, out var list)) { bySet[set] = list = new List<CardDef>(); Sets.Add(set); }
        list.Add(c);
        c.set = set;
        c.setNumber = list.Count;
        c.kind = KindOf(c.family);
    }

    // Noms et phrases dans la langue du jeu (le reste, comme set et family, reste en français : il sert aussi au code)
    public static void Translate()
    {
        foreach (var c in All)
        {
            c.name = Lang.Card("@" + c.key, c.frName);
            c.flavor = Lang.Card("@" + c.key + "#", c.frFlavor);
            c.searchText = c.name + " | " + ShortCode(c.key);
            foreach (var s in c.stats) if (s.label == "Catalogue") c.searchText += " | " + s.value;
        }
    }

    // ---------- Grands types (filtre de la collection) ----------
    // 0 = tous les types ; les autres regroupent les ~50 familles des cartes.
    public static readonly string[] Kinds =
        { "TOUS LES TYPES", "PLANÈTES ET LUNES", "PETITS CORPS", "GALAXIES", "NÉBULEUSES", "AMAS D'ÉTOILES", "ENGINS SPATIAUX", "ASTRONAUTES", "CONSTELLATIONS", "ÉTOILES", "PHÉNOMÈNES", "PAYSAGES", "EXTRÊMES" };

    // Nom d'un type en minuscules, traduit : « Planètes et lunes »
    public static string KindName(int kind) => Lang.T(Kinds[kind].Substring(0, 1) + Kinds[kind].Substring(1).ToLowerInvariant());

    // Familles de l'album MERVEILLES DU CIEL
    static readonly string[] SkyFamilies = { "Éclipse", "Lueur du ciel", "Ciel étoilé", "Orage", "Nuage", "Rencontre céleste", "Étoiles filantes", "Clair de lune", "Lumière", "Arc", "Halo" };
    // Familles de l'album LA TERRE VUE DE L'ESPACE (ses orages, nuages et lueurs sont des phénomènes)
    static readonly string[] EarthFamilies = { "Terre entière", "Volcan", "Montagne", "Mer", "Île", "Fleuve", "Lac", "Désert", "Glace", "Ville" };
    // Familles de l'album UNIVERS EXTRÊME (noms à lui : « Reste de supernova » ou « Galaxies en collision » sont déjà pris par d'autres types)
    static readonly string[] ExtremeFamilies = { "Trou noir", "Quasar", "Vestige d'explosion", "Étoile à neutrons", "Étoile mourante", "Étoile naissante", "Choc de galaxies", "Galaxie étrange", "Mirage gravitationnel", "Univers lointain" };

    static int KindOf(string f)
    {
        if (System.Array.IndexOf(SkyFamilies, f) >= 0) return 10;
        if (System.Array.IndexOf(EarthFamilies, f) >= 0) return 11;
        if (System.Array.IndexOf(ExtremeFamilies, f) >= 0) return 12;
        if (f == "Lune d'astéroïde" || f == "Astéroïde" || f == "Objet de Kuiper" || f.StartsWith("Comète")) return 2;
        if (f == "Étoile" || f.StartsWith("Planète") || f.StartsWith("Lune")) return 1;   // le Soleil reste avec les planètes (son rôle de combat ne change pas)
        if (IsStarFamily(f)) return 9;
        if (f.StartsWith("Galaxie")) return 3;
        if (f.StartsWith("Nébuleuse") || f == "Reste de supernova") return 4;
        if (f.StartsWith("Amas") || f == "Nuage d'étoiles" || f == "Étoile double" || f == "Astérisme") return 5;
        if (f.StartsWith("Constellation")) return 8;
        if (f.EndsWith("naute") || f == "Touriste spatial" || f == "Astronaute privé") return 7;
        return 6;   // tout le reste : sondes, fusées, télescopes, stations, rovers...
    }

    // Familles de l'album ÉTOILES CÉLÈBRES (« Étoile double » reste un amas : c'est M40, dans le Ciel profond)
    static bool IsStarFamily(string f) =>
        f.StartsWith("Naine ") || f.StartsWith("Géante ") || f.StartsWith("Supergéante") || f.StartsWith("Hypergéante")
        || (f.StartsWith("Étoile ") && f != "Étoile double");

    // "messier:m31" → "M31", "caldwell:c14" → "C14" (pour chercher par numéro de catalogue)
    static string ShortCode(string key)
    {
        if (key.StartsWith("messier:")) return "M" + key.Substring(9);
        if (key.StartsWith("caldwell:")) return "C" + key.Substring(10);
        return "";
    }

    public static int Count => All.Count;

    public static List<CardDef> OfRarity(Rarity r) => byRarity[(int)r];

    // Nom d'album (ou de type) affiché, dans la langue du jeu : « Système solaire » (NGC reste en majuscules), et tout en majuscules
    public static string SetTitle(string set) => Lang.T(set.Length <= 3 ? set : Lower(set));
    static string Lower(string set) => (set[0] + set.Substring(1).ToLowerInvariant()).Replace("La terre", "La Terre");   // la planète garde sa majuscule
    public static string SetUpper(string set) => SetTitle(set).ToUpperInvariant();

    public static List<CardDef> InSet(string set) => set != null && bySet.TryGetValue(set, out var l) ? l : All;

    public static CardDef ByKey(string key) => key != null && byKey.TryGetValue(key, out var c) ? c : null;

    // Accepte "Nébuleuse" (nom affiché) ou "Nebuleuse" (nom dans le code)
    static Rarity ParseRarity(string s)
    {
        for (int i = 0; i < RarityInfo.Count; i++)
            if (string.Equals(s, RarityInfo.Names[i], StringComparison.OrdinalIgnoreCase) ||
                string.Equals(s, ((Rarity)i).ToString(), StringComparison.OrdinalIgnoreCase)) return (Rarity)i;
        Debug.LogWarning("[CardDatabase] Rareté inconnue : " + s);
        return Rarity.Poussiere;
    }

    static Visual ParseVisual(string s) => Enum.TryParse(s, true, out Visual v) ? v : Visual.Planet;

    static Color Hex(string hex)
    {
        if (string.IsNullOrEmpty(hex) || !ColorUtility.TryParseHtmlString("#" + hex, out var c)) return Color.gray;
        return c;
    }
}
