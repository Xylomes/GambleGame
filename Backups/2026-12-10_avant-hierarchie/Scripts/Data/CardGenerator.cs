using System.Collections.Generic;
using UnityEngine;

// Génère des cartes procédurales : nom (avec accord masculin/féminin), rareté, type d'astre,
// couleurs et phrase d'ambiance. Toujours le même résultat pour une même graine.
public static class CardGenerator
{
    // Un nom d'astre et son genre (true = féminin)
    struct Noun { public string text; public bool fem; public Noun(string t, bool f) { text = t; fem = f; } }

    static System.Random rng;

    // ---------- Combien de cartes de chaque rareté (sur 1000) ----------
    static readonly int[] Share = { 420, 290, 170, 80, 40 };

    // ---------- Quels types d'astres pour chaque rareté ----------
    static readonly Visual[][] VisualsByRarity =
    {
        new[] { Visual.Asteroid, Visual.Asteroid, Visual.Moon, Visual.Moon, Visual.Comet, Visual.Dust, Visual.Star, Visual.Planet, Visual.Nebula },
        new[] { Visual.Planet, Visual.Planet, Visual.Ocean, Visual.GasGiant, Visual.Star, Visual.Comet, Visual.Nebula, Visual.Belt, Visual.Moon },
        new[] { Visual.Ringed, Visual.Ringed, Visual.Lava, Visual.DoubleStar, Visual.Pulsar, Visual.Star, Visual.Ocean, Visual.GasGiant },
        new[] { Visual.Nebula, Visual.Nebula, Visual.Magnetar, Visual.Quasar, Visual.Pulsar, Visual.Galaxy },
        new[] { Visual.BlackHole, Visual.BlackHole, Visual.Galaxy, Visual.Galaxy, Visual.Quasar },
    };

    // ---------- Noms ----------
    static readonly Dictionary<Visual, Noun[]> Nouns = new Dictionary<Visual, Noun[]>
    {
        { Visual.Asteroid, new[] { N("Astéroïde", false), N("Rocher", false), N("Météorite", true), N("Planétoïde", false), N("Fragment", false), N("Caillou", false) } },
        { Visual.Belt, new[] { N("Ceinture", true), N("Essaim", false), N("Champ d'Astéroïdes", false), N("Nuée de Rochers", true) } },
        { Visual.Moon, new[] { N("Lune", true), N("Satellite", false), N("Petite Lune", true), N("Lune de Glace", true) } },
        { Visual.Planet, new[] { N("Planète", true), N("Monde", false), N("Exoplanète", true), N("Planète Naine", true) } },
        { Visual.Ocean, new[] { N("Planète Océan", true), N("Monde Océan", false), N("Planète Abyssale", true) } },
        { Visual.Lava, new[] { N("Monde Volcanique", false), N("Planète Ardente", true), N("Fournaise", true), N("Monde de Magma", false) } },
        { Visual.GasGiant, new[] { N("Géante Gazeuse", true), N("Colosse Gazeux", false), N("Géante de Glace", true) } },
        { Visual.Ringed, new[] { N("Planète à Anneaux", true), N("Géante Annelée", true), N("Monde Annelé", false) } },
        { Visual.Star, new[] { N("Étoile", true), N("Soleil", false), N("Naine Rouge", true), N("Naine Jaune", true), N("Géante Bleue", true), N("Supergéante", true), N("Astre", false) } },
        { Visual.DoubleStar, new[] { N("Étoile Double", true), N("Système Binaire", false), N("Couple Stellaire", false) } },
        { Visual.Pulsar, new[] { N("Pulsar", false), N("Étoile à Neutrons", true), N("Phare Stellaire", false) } },
        { Visual.Magnetar, new[] { N("Magnétar", false), N("Étoile Magnétique", true) } },
        { Visual.Comet, new[] { N("Comète", true), N("Météore", false), N("Étoile Filante", true), N("Bolide", false) } },
        { Visual.Nebula, new[] { N("Nébuleuse", true), N("Nuage Stellaire", false), N("Pouponnière d'Étoiles", true), N("Voile Cosmique", false) } },
        { Visual.Dust, new[] { N("Poussière d'Étoile", true), N("Brume Cosmique", true), N("Pluie d'Étoiles", true), N("Nuée Scintillante", true) } },
        { Visual.BlackHole, new[] { N("Trou Noir", false), N("Singularité", true), N("Abîme", false), N("Gouffre", false) } },
        { Visual.Quasar, new[] { N("Quasar", false), N("Blazar", false), N("Noyau Actif", false) } },
        { Visual.Galaxy, new[] { N("Galaxie", true), N("Galaxie Spirale", true), N("Spirale", true), N("Galaxie Naine", true) } },
    };

    // Adjectifs : masculin | féminin
    static readonly string[] Adjectives =
    {
        "Errant|Errante", "Silencieux|Silencieuse", "Oublié|Oubliée", "Ancien|Ancienne", "Pâle|Pâle", "Écarlate|Écarlate",
        "Sombre|Sombre", "Brillant|Brillante", "Glacé|Glacée", "Ardent|Ardente", "Solitaire|Solitaire", "Perdu|Perdue",
        "Endormi|Endormie", "Mystérieux|Mystérieuse", "Lointain|Lointaine", "Fantôme|Fantôme", "Céleste|Céleste", "Doré|Dorée",
        "Azur|Azur", "Pourpre|Pourpre", "Cristallin|Cristalline", "Furieux|Furieuse", "Tranquille|Tranquille", "Hurlant|Hurlante",
        "Jumeau|Jumelle", "Fragile|Fragile", "Minuscule|Minuscule", "Vagabond|Vagabonde", "Rêveur|Rêveuse", "Sauvage|Sauvage",
        "Fidèle|Fidèle", "Brisé|Brisée", "Secret|Secrète", "Mourant|Mourante", "Naissant|Naissante", "Spectral|Spectrale",
        "Radieux|Radieuse", "Timide|Timide", "Rouillé|Rouillée", "Bavard|Bavarde", "Insomniaque|Insomniaque", "Têtu|Têtue",
    };

    // Adjectifs grandioses, pour les raretés hautes
    static readonly string[] GrandAdjectives =
    {
        "Primordial|Primordiale", "Éternel|Éternelle", "Colossal|Colossale", "Divin|Divine", "Impérial|Impériale",
        "Absolu|Absolue", "Infini|Infinie", "Légendaire|Légendaire", "Souverain|Souveraine", "Originel|Originelle",
        "Sacré|Sacrée", "Titanesque|Titanesque", "Immortel|Immortelle", "Sublime|Sublime",
    };

    static readonly string[] Complements =
    {
        "d'Ambre", "de Cristal", "des Abysses", "du Silence", "de l'Aube", "du Crépuscule", "des Marées", "du Corbeau",
        "de la Forge", "des Mille Feux", "du Nord", "de Givre", "d'Émeraude", "de Saphir", "de Rubis", "d'Obsidienne",
        "de Jade", "des Rêves", "des Larmes", "du Loup", "du Dragon", "du Phénix", "de la Baleine", "du Serpent",
        "des Murmures", "de l'Oubli", "du Voyageur", "des Anciens", "de Minuit", "de Velours", "d'Argent", "d'Or",
        "de Cendre", "des Tempêtes", "du Chasseur", "de la Couronne", "du Lys", "des Échos", "sans Nom", "du Bout du Monde",
        "des Lucioles", "du Hibou", "de la Licorne", "des Profondeurs", "du Vent Solaire", "de Lumière",
    };

    static readonly string[] Syllables =
    {
        "ka", "vé", "lo", "ra", "tha", "or", "ia", "zen", "myr", "sel", "dra", "nu", "ae", "ly", "os", "tar",
        "quil", "phé", "rion", "sa", "mi", "el", "ur", "is", "an", "vor", "ké", "lu", "zé", "ondi", "ix", "bel",
    };

    static readonly string[] Greek = { "Alpha", "Bêta", "Gamma", "Delta", "Epsilon", "Zêta", "Thêta", "Iota", "Kappa", "Lambda", "Oméga", "Sigma" };

    // ---------- Phrases d'ambiance ----------
    static readonly Dictionary<string, string[]> Flavors = new Dictionary<string, string[]>
    {
        { "rock", new[] {
            "Il tourne sur lui-même depuis avant les dinosaures.",
            "Un caillou de l'espace. Mais un caillou avec du caractère.",
            "On dit qu'il porte bonheur. Personne n'a vérifié.",
            "Couvert de cratères, comme une vieille pièce de monnaie.",
            "Il a traversé {n} millions de kilomètres pour arriver ici.",
            "Rien n'a jamais poussé dessus. Rien ne poussera jamais." } },
        { "moon", new[] {
            "Elle éclaire les nuits d'un monde que personne ne connaît.",
            "Ses marées font danser les océans de sa planète.",
            "Une face toujours visible, l'autre toujours secrète.",
            "Les astronomes l'ont baptisée un soir de pleine lune.",
            "Sa surface garde la trace de {n} impacts." } },
        { "planet", new[] {
            "Une journée y dure {n} heures. Personne ne s'en plaint.",
            "Peut-être habitable. Peut-être habitée.",
            "Ses nuages forment des motifs que personne n'a su lire.",
            "Vue d'ici, elle tiendrait dans le creux de ta main.",
            "Il y fait -{n} degrés à l'ombre. Et à l'ombre, c'est partout.",
            "Ses vents soufflent à {n}0 km/h depuis toujours." } },
        { "star", new[] {
            "Sa lumière a voyagé {n} ans pour arriver jusqu'à toi.",
            "Elle brûle depuis des milliards d'années, sans jamais faiblir.",
            "Autour d'elle tournent des mondes encore sans nom.",
            "Les marins d'une autre planète se guident grâce à elle.",
            "Si tu la regardes assez longtemps, elle te fait un clin d'œil." } },
        { "comet", new[] {
            "Elle repasse tous les {n} ans. Prépare un vœu.",
            "Sa queue s'étire sur des millions de kilomètres.",
            "Un glaçon cosmique qui fond en passant près du soleil.",
            "Elle file trop vite pour qu'on lui dise au revoir." } },
        { "nebula", new[] {
            "Une pouponnière où naissent des milliers d'étoiles.",
            "Ses couleurs changent selon l'humeur de l'univers.",
            "Un nuage si grand que la lumière met {n} ans à le traverser.",
            "On jurerait y voir un visage. On a peut-être raison.",
            "Les restes d'une étoile, devenus quelque chose de plus beau." } },
        { "exotic", new[] {
            "La physique y devient un peu bizarre. Un peu beaucoup.",
            "Une cuillère de sa matière pèse autant qu'une montagne.",
            "Il émet un signal régulier, comme un cœur qui bat.",
            "Les instruments s'affolent dès qu'on s'en approche.",
            "Il tourne {n}0 fois par seconde sans jamais avoir le tournis." } },
        { "abyss", new[] {
            "Même la lumière n'en revient pas.",
            "Le temps y ralentit jusqu'à presque s'arrêter.",
            "Il dévore des étoiles entières pour son petit-déjeuner.",
            "Au centre, peut-être, un passage vers ailleurs.",
            "Sa masse égale celle de {n} millions de soleils." } },
        { "galaxy", new[] {
            "Des milliards d'étoiles, et autant d'histoires.",
            "Vue de loin, on dirait une goutte de lait dans du café.",
            "Elle tourne si lentement qu'un tour prend {n}0 millions d'années.",
            "Quelque part dedans, quelqu'un regarde peut-être vers toi.",
            "Ses bras spiraux brillent comme des colliers de perles." } },
    };

    static string FlavorGroup(Visual v)
    {
        switch (v)
        {
            case Visual.Asteroid: case Visual.Belt: return "rock";
            case Visual.Moon: return "moon";
            case Visual.Planet: case Visual.Ocean: case Visual.Lava: case Visual.GasGiant: case Visual.Ringed: return "planet";
            case Visual.Star: case Visual.DoubleStar: return "star";
            case Visual.Comet: return "comet";
            case Visual.Nebula: case Visual.Dust: return "nebula";
            case Visual.Pulsar: case Visual.Magnetar: case Visual.Quasar: return "exotic";
            case Visual.BlackHole: return "abyss";
            default: return "galaxy";
        }
    }

    static Noun N(string t, bool f) => new Noun(t, f);

    // ---------- Génération ----------

    public static void Generate(int count, int seed)
    {
        rng = new System.Random(seed);

        // Liste des raretés à produire, mélangée (les numéros mélangent les raretés, comme un vrai set)
        var rarities = new List<Rarity>();
        int total = 0;
        foreach (int s in Share) total += s;
        for (int r = 0; r < Share.Length; r++)
        {
            int n = Mathf.RoundToInt(count * Share[r] / (float)total);
            for (int i = 0; i < n; i++) rarities.Add((Rarity)r);
        }
        while (rarities.Count < count) rarities.Add(Rarity.Poussiere);
        while (rarities.Count > count) rarities.RemoveAt(rarities.Count - 1);
        for (int i = rarities.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            var tmp = rarities[i]; rarities[i] = rarities[j]; rarities[j] = tmp;
        }

        var used = new HashSet<string>();
        foreach (var c in CardDatabase.All) used.Add(c.name);

        foreach (var rarity in rarities)
        {
            var visuals = VisualsByRarity[(int)rarity];
            var visual = visuals[rng.Next(visuals.Length)];
            float size = SizeFor(visual, rarity);
            string name = UniqueName(visual, rarity, used);
            Palette(visual, out Color c1, out Color c2);
            CardDatabase.Add(name, rarity, visual, c1, c2, size, Flavor(visual));
        }
    }

    static float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    static T Pick<T>(T[] arr) => arr[rng.Next(arr.Length)];

    static float SizeFor(Visual v, Rarity r)
    {
        float s = Rand(0.2f, 1f);
        if (r == Rarity.Poussiere && (v == Visual.Star || v == Visual.Planet || v == Visual.Nebula)) s = Rand(0.15f, 0.4f);
        if (r >= Rarity.Stellaire && v == Visual.Star) s = Rand(0.8f, 1f);
        if (r >= Rarity.Nebuleuse && v == Visual.Nebula) s = Rand(0.8f, 1f);
        return s;
    }

    static string UniqueName(Visual v, Rarity r, HashSet<string> used)
    {
        for (int attempt = 0; attempt < 30; attempt++)
        {
            string name = MakeName(v, r);
            if (used.Add(name)) return name;
        }
        // Collision persistante : on ajoute une lettre grecque
        string baseName = MakeName(v, r);
        foreach (var g in Greek)
        {
            string name = baseName + " " + g;
            if (used.Add(name)) return name;
        }
        string fallback = baseName + " " + used.Count;
        used.Add(fallback);
        return fallback;
    }

    static string MakeName(Visual v, Rarity r)
    {
        var noun = Pick(Nouns[v]);
        double roll = rng.NextDouble();
        bool grand = r >= Rarity.Nebuleuse && rng.NextDouble() < 0.6;

        if (roll < 0.4 || grand)
        {
            string adj = Pick(grand ? GrandAdjectives : Adjectives);
            var forms = adj.Split('|');
            return noun.text + " " + (noun.fem ? forms[1] : forms[0]);
        }
        if (roll < 0.75) return noun.text + " " + Pick(Complements);
        return noun.text + " " + ProperName();
    }

    // Nom propre inventé : 2 ou 3 syllabes, parfois avec un numéro
    static string ProperName()
    {
        int n = rng.Next(2, 4);
        string s = "";
        for (int i = 0; i < n; i++) s += Pick(Syllables);
        s = char.ToUpper(s[0]) + s.Substring(1);
        if (rng.NextDouble() < 0.3) s += "-" + rng.Next(2, 99);
        return s;
    }

    static string Flavor(Visual v)
    {
        string f = Pick(Flavors[FlavorGroup(v)]);
        return f.Replace("{n}", rng.Next(3, 900).ToString());
    }

    static Color Hsv(float h, float s, float v) => Color.HSVToRGB(Mathf.Repeat(h, 1f), Mathf.Clamp01(s), Mathf.Clamp01(v));

    // Couleurs cohérentes avec le type d'astre
    static void Palette(Visual v, out Color c1, out Color c2)
    {
        float h = (float)rng.NextDouble();
        switch (v)
        {
            case Visual.Asteroid:
            case Visual.Belt:
                h = Rand(0.03f, 0.13f);
                c1 = Hsv(h, Rand(0.1f, 0.4f), Rand(0.45f, 0.75f));
                c2 = v == Visual.Belt ? Hsv(Rand(0.08f, 0.15f), 0.5f, 1f) : Hsv(Rand(0f, 1f), 0.4f, 0.3f);
                break;
            case Visual.Moon:
                c1 = Hsv(h, Rand(0f, 0.25f), Rand(0.6f, 0.9f));
                c2 = Hsv(h + 0.5f, 0.4f, 0.4f);
                break;
            case Visual.Ocean:
                c1 = Hsv(Rand(0.5f, 0.65f), Rand(0.6f, 0.9f), Rand(0.7f, 1f));
                c2 = rng.NextDouble() < 0.5 ? Hsv(Rand(0.2f, 0.4f), 0.6f, 0.75f) : Hsv(Rand(0.05f, 0.12f), 0.5f, 0.7f);
                break;
            case Visual.Lava:
                c1 = Hsv(Rand(0.02f, 0.1f), Rand(0.8f, 1f), 1f);
                c2 = Hsv(Rand(0f, 0.08f), 0.5f, 0.18f);
                break;
            case Visual.Star:
            case Visual.DoubleStar:
                c1 = StarColor();
                c2 = v == Visual.DoubleStar ? StarColor() : Color.Lerp(c1, Color.black, 0.7f);
                break;
            case Visual.Pulsar:
            case Visual.Magnetar:
            case Visual.Quasar:
                c1 = Hsv(h, Rand(0.1f, 0.3f), 1f);
                c2 = Hsv(Rand(0.45f, 0.9f), Rand(0.6f, 0.9f), 1f);
                break;
            case Visual.Comet:
                c1 = Hsv(Rand(0.5f, 0.65f), Rand(0.05f, 0.4f), 1f);
                c2 = Hsv(h, Rand(0.5f, 0.9f), 1f);
                break;
            case Visual.Nebula:
            case Visual.Dust:
                c1 = Hsv(h, Rand(0.6f, 0.9f), 1f);
                c2 = Hsv(h + Rand(0.15f, 0.4f), Rand(0.6f, 0.9f), 1f);
                break;
            case Visual.BlackHole:
                c1 = rng.NextDouble() < 0.6 ? Hsv(Rand(0.02f, 0.12f), 0.75f, 1f) : Hsv(Rand(0.5f, 0.8f), 0.6f, 1f);
                c2 = Hsv(Rand(0f, 1f), 0.8f, 1f);
                break;
            case Visual.Galaxy:
                c1 = Hsv(Rand(0.5f, 0.7f), Rand(0.4f, 0.7f), 1f);
                c2 = Hsv(Rand(0.8f, 1.05f), Rand(0.4f, 0.7f), 1f);
                break;
            default: // Planet, GasGiant, Ringed
                c1 = Hsv(h, Rand(0.3f, 0.8f), Rand(0.7f, 0.95f));
                c2 = Hsv(h + Rand(-0.08f, 0.08f), Rand(0.4f, 0.8f), Rand(0.3f, 0.6f));
                break;
        }
    }

    // Couleur selon la température : rouge, orange, jaune, blanche ou bleue
    static Color StarColor()
    {
        Color[] temps =
        {
            new Color(1f, 0.4f, 0.25f), new Color(1f, 0.65f, 0.3f), new Color(1f, 0.88f, 0.5f),
            new Color(0.95f, 0.97f, 1f), new Color(0.55f, 0.72f, 1f),
        };
        return Color.Lerp(Pick(temps), Color.white, Rand(0f, 0.2f));
    }
}
