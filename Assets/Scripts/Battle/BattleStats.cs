using UnityEngine;

// Rôle d'une carte en combat : vient de son grand type (CardDatabase.Kinds)
public enum Role { Gardien, Eclair, Colosse, Pouponniere, Essaim, Guide, Tireur, Pilote, Brasier }

// Stats de combat d'une carte (calculées une fois, toujours les mêmes pour une même carte)
public struct FighterStats
{
    public int hp, atk, spd;
    public Role role;
}

// Stats de combat = rareté + type (décidé le 15/12/2026) : les vraies données des cartes ne se comparent pas d'un album à l'autre.
// Une petite variation par carte (tirée de sa clé) évite que deux cartes de même rareté et même type soient identiques.
// Tous les chiffres d'équilibrage sont ici.
public static class BattleStats
{
    public const int BaseHp = 100, BaseAtk = 20, BaseSpd = 100;
    public const float PrismaticBonus = 0.10f;     // une carte prismatique est un peu plus forte
    public const float HyperBonus = 0.30f;         // une Hyper Supernova : PV et attaque +30 % (et pouvoir renforcé, voir Battle)
    public const float Variation = 0.08f;          // ± 8 % par stat, selon la carte

    // Multiplicateur selon la rareté (Poussière → Supernova)
    public static readonly float[] RarityMult = { 1f, 1.15f, 1.3f, 1.5f, 1.75f };

    // Multiplicateurs PV / Attaque / Vitesse de chaque rôle (dans l'ordre de l'enum Role)
    static readonly Vector3[] RoleMult =
    {
        new Vector3(1.60f, 0.70f, 0.80f), // Gardien     : beaucoup de PV, encaisse moins (armure)
        new Vector3(0.85f, 1.15f, 1.50f), // Éclair      : très rapide, peu de PV, esquive parfois
        new Vector3(1.35f, 1.10f, 0.60f), // Colosse     : fort mais lent
        new Vector3(1.15f, 0.80f, 1.00f), // Pouponnière : soigne l'allié de devant
        new Vector3(1.05f, 1.00f, 1.05f), // Essaim      : plusieurs petits coups
        new Vector3(1.15f, 1.00f, 1.00f), // Guide       : + attaque pour toute l'équipe au début
        new Vector3(1.00f, 1.25f, 1.10f), // Tireur      : vise la carte la plus faible
        new Vector3(1.10f, 1.10f, 1.15f), // Pilote      : bonus aux engins spatiaux de l'équipe
        new Vector3(1.10f, 1.00f, 0.90f), // Brasier     : frappe la carte de devant et brûle un peu toutes les autres
    };

    public static readonly string[] RoleNames = { "Gardien", "Éclair", "Colosse", "Pouponnière", "Essaim", "Guide", "Tireur", "Pilote", "Brasier" };

    public static string RoleName(Role r) => Lang.T(RoleNames[(int)r]);

    // Grand type (index dans CardDatabase.Kinds) → rôle
    public static Role RoleOf(CardDef c)
    {
        switch (c.kind)
        {
            case 1: return Role.Gardien;      // planètes et lunes
            case 2: return Role.Eclair;       // petits corps
            case 3: return Role.Colosse;      // galaxies
            case 4: return Role.Pouponniere;  // nébuleuses
            case 5: return Role.Essaim;       // amas d'étoiles
            case 6: return Role.Tireur;       // engins spatiaux
            case 7: return Role.Pilote;       // astronautes
            case 8: return Role.Guide;        // constellations
            case 9: return Role.Brasier;      // étoiles
            case 10: return Role.Eclair;      // phénomènes : brefs et rapides
            case 11: return Role.Colosse;     // paysages : solides comme la Terre
            case 12: return Role.Colosse;     // extrêmes : trous noirs et amas géants
            default: return Role.Colosse;
        }
    }

    public static FighterStats For(CardDef c, bool prismatic, bool hyper = false)
    {
        var role = RoleOf(c);
        var m = RoleMult[(int)role];
        float k = RarityMult[(int)c.rarity] * (hyper ? 1f + HyperBonus : prismatic ? 1f + PrismaticBonus : 1f);
        uint h = StableHash(c.key);
        return new FighterStats
        {
            role = role,
            hp = Mathf.RoundToInt(BaseHp * m.x * k * Vary(h, 0)),
            atk = Mathf.RoundToInt(BaseAtk * m.y * k * Vary(h, 1)),
            spd = Mathf.RoundToInt(BaseSpd * m.z * Vary(h, 2)),   // la vitesse ne dépend pas de la rareté : elle donne seulement l'ordre
        };
    }

    // Variation de -Variation à +Variation, toujours la même pour une carte (n = numéro de la stat)
    static float Vary(uint h, int n) => 1f + Variation * (((h >> (n * 8)) & 0xFF) / 127.5f - 1f);

    // FNV-1a : même résultat sur toutes les plateformes (string.GetHashCode peut changer)
    public static uint StableHash(string s)
    {
        uint h = 2166136261;
        foreach (char ch in s) { h ^= ch; h *= 16777619; }
        return h;
    }
}
