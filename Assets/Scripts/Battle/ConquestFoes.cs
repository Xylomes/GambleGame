using System.Collections.Generic;
using UnityEngine;

// Les adversaires de Conquête : un paquet de 10 cartes de l'album de la zone, toujours le même pour un niveau (on peut l'apprendre).
// « Force » d'un adversaire : jusqu'à FullDeck, chaque point fait monter une de ses cartes d'une rareté ; ensuite, +1 point sur une carte de plus.
public static class ConquestFoes
{
    static readonly int[] Weak = { 0, 0, 0, 0, 0, 0, 0, 0, 1, 1 }, Full = { 0, 0, 1, 1, 1, 2, 2, 3, 3, 4 };   // raretés du paquet ; Full = le mélange le plus fort (voir Conquest.RandomDeck)
    public const int FullDeck = 15;   // somme de Full - somme de Weak

    // À force égale, certains albums sont plus faibles (même ordre que RuleSets). Tout est réglé avec le menu Supernova TCG > Difficulté du combat.
    static readonly int[] AlbumForce = { 0, 0, 3, 0, 0, 0, 0, 2, 5, 0, 0, -1 };

    // Règle spéciale du boss de chaque album, dans l'ordre de ConquestRule (la tour n'en a pas)
    static readonly string[] RuleSets = { "", "SYSTÈME SOLAIRE", "CONSTELLATIONS", "ÉTOILES CÉLÈBRES", "CIEL PROFOND", "CALDWELL", "NGC", "EXPLORATION", "ASTRONAUTES", "MERVEILLES DU CIEL", "LA TERRE VUE DE L'ESPACE", "UNIVERS EXTRÊME" };
    // Force en plus d'un boss, dans le même ordre : certaines règles l'aident déjà beaucoup
    static readonly int[] RuleForce = { 3, 9, 3, 3, 2, -6, 5, -4, 3, -3, 0, 7 };
    public static ConquestRule RuleOf(int zone, int level) =>
        zone == Tower.Zone || level < SkyMap.LevelsPerZone ? ConquestRule.None : (ConquestRule)Rank(zone);
    static int Rank(int album) => Mathf.Max(0, System.Array.IndexOf(RuleSets, SkyMap.ZoneSet(album)));

    // level : niveau de la zone (1 à 10, 10 = boss), ou étage si zone = Tower.Zone
    public static int Force(int zone, int level)
    {
        bool tower = zone == Tower.Zone, boss = level == SkyMap.LevelsPerZone;
        float f = tower ? 3f + 0.45f * level
            : Mathf.Lerp(2f + 1.6f * zone, 9f + 1.3f * zone, (level - 1) / (SkyMap.LevelsPerZone - 2f)) + (boss ? RuleForce[(int)RuleOf(zone, level)] : 0f);
        return Mathf.RoundToInt(f) + AlbumForce[Rank(Album(zone, level))];
    }

    static int Album(int zone, int level) => zone == Tower.Zone ? Tower.Album(level) : zone;
    static bool IsBoss(int zone, int level) => zone == Tower.Zone ? Tower.IsBoss(level) : level == SkyMap.LevelsPerZone;

    public static List<TeamCard> Deck(int zone, int level) => Deck(zone, level, Force(zone, level));
    public static List<TeamCard> Deck(int zone, int level, int force)
    {
        int album = Album(zone, level);
        return Deck(album, force, level, IsBoss(zone, level) ? SkyMap.Boss(album) : null);
    }

    // FNV-1a : même résultat sur toutes les plateformes (string.GetHashCode peut changer)
    public static uint StableHash(string s)
    {
        uint h = 2166136261;
        foreach (char ch in s) { h ^= ch; h *= 16777619; }
        return h;
    }

    public static int Boost(int force) => Mathf.Max(0, force - FullDeck);

    // seed : le niveau ou l'étage ; boss : la Supernova de l'album est dans le paquet
    public static List<TeamCard> Deck(int zone, int force, int seed, CardDef boss)
    {
        string set = SkyMap.ZoneSet(zone);
        var rng = new System.Random((int)StableHash(set) ^ (seed * 7919));
        var ranks = (int[])Weak.Clone();
        for (int n = Mathf.Min(force, FullDeck), i = 0; n > 0; i = (i + 1) % ranks.Length)
            if (ranks[i] < Full[i]) { ranks[i]++; n--; }
        var album = CardDatabase.InSet(set);
        var deck = new List<TeamCard>();
        if (boss != null) { deck.Add(new TeamCard(boss)); ranks[ranks.Length - 1] = -1; }
        foreach (int r in ranks)
            for (int k = r; k >= 0; k--)   // cette rareté, ou la plus proche en dessous
            {
                var pool = album.FindAll(c => (int)c.rarity == k && !deck.Exists(t => t.card == c));
                if (pool.Count == 0) continue;
                deck.Add(new TeamCard(pool[rng.Next(pool.Count)]));
                break;
            }
        return deck;
    }
}
