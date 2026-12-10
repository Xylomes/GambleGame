using System.Collections.Generic;
using UnityEngine;

// Type d'illustration générée pour la carte
public enum Visual { Asteroid, Belt, Moon, Planet, Ocean, Lava, GasGiant, Ringed, Star, DoubleStar, Pulsar, Magnetar, Comet, Nebula, Dust, BlackHole, Quasar, Galaxy }

public class CardDef
{
    public int id;
    public string name;
    public Rarity rarity;
    public Visual visual;
    public Color c1, c2;   // couleurs principales de l'illustration
    public float size;     // taille de l'objet dans l'illustration (0..1)
    public string flavor;  // petite phrase d'ambiance
    public int Number => id + 1;
}

// Toutes les cartes du set "Ciel Profond". Pour ajouter une carte : une ligne Add(...).
public static class CardDatabase
{
    public const string SetName = "CIEL PROFOND";
    public static readonly List<CardDef> All = new List<CardDef>();

    static CardDatabase()
    {
        // --- POUSSIÈRE (communes) ---
        Add("Astéroïde Errant", Rarity.Poussiere, Visual.Asteroid, "9a8a76", "3b2f4a", 0.5f, "Il dérive depuis quatre milliards d'années. Il n'est pas pressé.");
        Add("Météorite Ferreuse", Rarity.Poussiere, Visual.Asteroid, "8d5f4a", "4a2020", 0.35f, "Lourde, froide, et un peu magnétique.");
        Add("Caillou Lunaire", Rarity.Poussiere, Visual.Asteroid, "b8b8c4", "2a3050", 0.2f, "Ramassé sur une lune sans nom.");
        Add("Lune Grise", Rarity.Poussiere, Visual.Moon, "c9c6c0", "30304a", 0.6f, "Elle regarde toujours dans la même direction.");
        Add("Étoile Filante", Rarity.Poussiere, Visual.Comet, "cfe8ff", "7fa8ff", 0.3f, "Fais un vœu. Vite.");
        Add("Poussière d'Étoile", Rarity.Poussiere, Visual.Dust, "ffd98a", "8a5cff", 0.5f, "Tout ce qui existe en est fait. Toi aussi.");
        Add("Nuage Gazeux", Rarity.Poussiere, Visual.Nebula, "5fd39a", "2a6fa8", 0.25f, "Une nébuleuse qui n'a pas encore décidé quoi devenir.");
        Add("Naine Brune", Rarity.Poussiere, Visual.Star, "c0602a", "3a1a10", 0.3f, "Trop petite pour briller vraiment. Elle essaie quand même.");
        Add("Planétoïde Rouge", Rarity.Poussiere, Visual.Planet, "d2603a", "7a2a1a", 0.35f, "Désert, venteux, et très rouge.");
        Add("Lune de Glace", Rarity.Poussiere, Visual.Moon, "bfe6ff", "2a4a7a", 0.5f, "Sous la glace, un océan qui dort.");
        Add("Météore Fugace", Rarity.Poussiere, Visual.Comet, "ffb060", "ff6a3a", 0.15f, "Une seconde de gloire, puis plus rien.");
        Add("Étoile Naine", Rarity.Poussiere, Visual.Star, "ffe08a", "4a3a10", 0.35f, "Une petite étoile tranquille, parfaite pour une planète.");

        // --- LUNAIRE (peu communes) ---
        Add("Comète Bleue", Rarity.Lunaire, Visual.Comet, "7fd8ff", "3a6aff", 0.8f, "Elle repasse tous les 300 ans. Personne ne s'en souvient.");
        Add("Ceinture d'Astéroïdes", Rarity.Lunaire, Visual.Belt, "a08f80", "ffcf80", 0.5f, "Des millions de rochers qui n'ont jamais formé de planète.");
        Add("Planète Océan", Rarity.Lunaire, Visual.Ocean, "2f8fff", "3fbf6a", 0.6f, "Pas un seul continent. Que des vagues.");
        Add("Naine Blanche", Rarity.Lunaire, Visual.Star, "dff2ff", "6aa8ff", 0.2f, "Le cœur d'une étoile morte, encore brûlant.");
        Add("Géante Gazeuse", Rarity.Lunaire, Visual.GasGiant, "e8b878", "9a5a30", 0.85f, "Tu pourrais y tomber pendant mille ans.");
        Add("Nébuleuse Verte", Rarity.Lunaire, Visual.Nebula, "40e0c0", "3060ff", 0.6f, "Les nouvelles étoiles y naissent en silence.");
        Add("Planète Émeraude", Rarity.Lunaire, Visual.Planet, "4fd07a", "1f6a4a", 0.6f, "Couverte de forêts que personne n'a jamais vues.");
        Add("Étoile Bleue", Rarity.Lunaire, Visual.Star, "7ab8ff", "2040a0", 0.55f, "Elle brûle vite et fort. Elle ne vivra pas vieille.");

        // --- STELLAIRE (rares) ---
        Add("Géante Rouge", Rarity.Stellaire, Visual.Star, "ff5a3a", "7a1a10", 1f, "Un jour, notre Soleil lui ressemblera.");
        Add("Planète aux Anneaux", Rarity.Stellaire, Visual.Ringed, "f0d090", "a07850", 0.6f, "Ses anneaux sont faits de glace et de souvenirs.");
        Add("Planète de Lave", Rarity.Stellaire, Visual.Lava, "ff7a20", "2a1410", 0.65f, "Ici, il pleut du fer en fusion.");
        Add("Étoile Double", Rarity.Stellaire, Visual.DoubleStar, "ffb050", "70b0ff", 0.5f, "Deux étoiles qui dansent l'une autour de l'autre pour toujours.");
        Add("Pulsar", Rarity.Stellaire, Visual.Pulsar, "bff4ff", "40d0ff", 0.5f, "Il tourne mille fois par seconde. Écoute son tic-tac.");

        // --- NÉBULEUSE (épiques) ---
        Add("Nébuleuse Écarlate", Rarity.Nebuleuse, Visual.Nebula, "ff3a6a", "8a3aff", 1f, "Un nuage de gaz plus grand que mille systèmes solaires.");
        Add("Magnétar", Rarity.Nebuleuse, Visual.Magnetar, "f0d0ff", "c050ff", 0.5f, "Son champ magnétique pourrait effacer ta mémoire à mille kilomètres.");
        Add("Quasar", Rarity.Nebuleuse, Visual.Quasar, "a0d0ff", "6080ff", 0.5f, "Le phare le plus brillant de l'univers.");

        // --- SUPERNOVA (légendaires) ---
        Add("Trou Noir Primordial", Rarity.Supernova, Visual.BlackHole, "ff9a40", "ff5020", 0.5f, "Même la lumière n'en revient pas.");
        Add("Galaxie Spirale", Rarity.Supernova, Visual.Galaxy, "80b0ff", "ff70c0", 0.5f, "Deux cents milliards d'étoiles. Et une, quelque part, avec toi.");

        // --- 1000 cartes générées automatiquement (numéros 31 à 1030) ---
        // ATTENTION : la génération est déterministe (graine fixe). Ne change pas la graine ni
        // l'ordre de génération, sinon les cartes déjà possédées dans les sauvegardes changeraient.
        CardGenerator.Generate(1000, 20261210);

        // Listes par rareté, préparées une fois pour les tirages
        for (int i = 0; i < RarityInfo.Count; i++) byRarity[i] = All.FindAll(c => (int)c.rarity == i);
    }

    static readonly List<CardDef>[] byRarity = new List<CardDef>[RarityInfo.Count];

    public static int Count => All.Count;

    public static List<CardDef> OfRarity(Rarity r) => byRarity[(int)r];

    static void Add(string name, Rarity rarity, Visual visual, string c1, string c2, float size, string flavor)
        => Add(name, rarity, visual, Hex(c1), Hex(c2), size, flavor);

    public static void Add(string name, Rarity rarity, Visual visual, Color c1, Color c2, float size, string flavor)
    {
        All.Add(new CardDef { id = All.Count, name = name, rarity = rarity, visual = visual, c1 = c1, c2 = c2, size = size, flavor = flavor });
    }

    static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out var c);
        return c;
    }
}
