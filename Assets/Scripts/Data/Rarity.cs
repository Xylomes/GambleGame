using UnityEngine;

// Les 5 raretés du set, de la plus commune à la plus rare.
public enum Rarity { Poussiere = 0, Lunaire = 1, Stellaire = 2, Nebuleuse = 3, Supernova = 4 }

public static class RarityInfo
{
    public const int Count = 5;

    // Chance (sur 100) qu'une carte tirée soit de cette rareté
    public static readonly float[] Weights = { 60f, 25f, 10f, 4f, 1f };

    public static readonly string[] Names = { "Poussière", "Lunaire", "Stellaire", "Nébuleuse", "Supernova" };

    public static readonly Color[] Colors =
    {
        new Color(0.72f, 0.76f, 0.86f), // Poussière : gris argenté
        new Color(0.35f, 0.80f, 1.00f), // Lunaire   : bleu glacé
        new Color(1.00f, 0.80f, 0.25f), // Stellaire : or
        new Color(0.78f, 0.40f, 1.00f), // Nébuleuse : violet
        new Color(1.00f, 0.42f, 0.22f), // Supernova : orange flamboyant
    };

    // Poussière d'étoile gagnée quand on tire un doublon
    public static readonly int[] DustOnDuplicate = { 5, 15, 50, 200, 800 };

    // Coût en poussière pour créer une carte manquante
    public static readonly int[] CraftCost = { 40, 100, 400, 1600, 4000 };

    // Chance qu'une carte sorte en version Prismatique (toutes raretés)
    public const float PrismaticChance = 0.005f;
    public const int PrismaticDustMultiplier = 3;

    // Hyper Supernova (idée 5) : 1 Supernova sur 50 sort en version Hyper (environ 1 tous les 770 boosters).
    // Jamais prismatique en même temps, ne se fabrique pas. Look bleu-blanc (CardView, SupernovaFX).
    public const float HyperChance = 1f / 50f;
    public const int HyperDustMultiplier = 5;     // doublon d'une Hyper
    public static readonly Color HyperColor = new Color(0.55f, 0.82f, 1f);   // bleu-blanc très chaud

    public static string Name(Rarity r) => Lang.T(Names[(int)r]);
    public static Color GetColor(Rarity r) => Colors[(int)r];

    // Tire une rareté au hasard selon les poids (en option : rareté minimum)
    public static Rarity Roll(Rarity min = Rarity.Poussiere)
    {
        float total = 0f;
        for (int i = (int)min; i < Count; i++) total += Weights[i];
        float roll = Random.value * total;
        for (int i = (int)min; i < Count; i++)
        {
            roll -= Weights[i];
            if (roll <= 0f) return (Rarity)i;
        }
        return Rarity.Supernova;
    }
}
