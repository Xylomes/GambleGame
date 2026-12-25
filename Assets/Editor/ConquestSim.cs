using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Équilibre des pouvoirs de Conquête : pour chaque type, un paquet avec 5 cartes de ce type contre des paquets variés.
// Menu Supernova TCG > Équilibre du combat (résultat dans la console, quelques secondes).
public static class ConquestSim
{
    static readonly int[] FiveCards = { 0, 1, 1, 2, 3 };   // raretés des 5 cartes échangées

    // Collection d'un joueur qui a ouvert k boosters (4 cartes libres + 1 au moins Lunaire, pitié de 10)
    public static List<TeamCard> SimulatedCollection(int k, System.Random rng)
    {
        var owned = new HashSet<CardDef>();
        int pity = 0;
        for (int b = 0; b < k; b++)
        {
            var rs = new List<int>();
            for (int i = 0; i < 5; i++) rs.Add(RollRarity(rng, i == 4 ? 1 : 0));
            if (rs.Max() >= 3) pity = 0; else if (++pity >= 10) { rs[4] = 3; pity = 0; }
            foreach (int r in rs) { var pool = CardDatabase.OfRarity((Rarity)r); owned.Add(pool[rng.Next(pool.Count)]); }
        }
        return owned.Select(c => new TeamCard(c)).ToList();
    }

    static int RollRarity(System.Random rng, int min)
    {
        float total = 0f; for (int i = min; i < RarityInfo.Count; i++) total += RarityInfo.Weights[i];
        float roll = (float)rng.NextDouble() * total;
        for (int i = min; i < RarityInfo.Count; i++) { roll -= RarityInfo.Weights[i]; if (roll <= 0f) return i; }
        return RarityInfo.Count - 1;
    }

    public static int Play(List<TeamCard> a, List<TeamCard> b, int seed, int foeBoost = 0, ConquestRule rule = ConquestRule.None)
    {
        var g = new Conquest(a, b, seed, null, foeBoost, rule);
        while (!g.over)
        {
            var p0 = g.Plan(0); var p1 = rule == ConquestRule.Oracle ? null : g.Plan(1);
            foreach (var x in p0) g.Do(x);
            foreach (var x in p1 ?? g.Plan(1)) g.Do(x);
            g.EndTurn();
        }
        return g.Result();
    }

    // % de parties gagnées par des joueurs simulés (k boosters ouverts, paquet conseillé) contre la zone, pour une force donnée
    public static int Rate(int zone, int force, int boosters, int games, CardDef boss = null)
    {
        int won = 0;
        for (int n = 0; n < games; n++)
        {
            var rng = new System.Random(n * 97 + boosters);
            var mine = Conquest.RandomDeck(SimulatedCollection(boosters, rng), rng);
            if (Play(mine, ConquestFoes.Deck(zone, force, n, boss), n * 31 + zone, ConquestFoes.Boost(force)) > 0) won++;
        }
        return 100 * won / games;
    }

    // % de victoires à chaque niveau, avec le nombre de boosters qu'un joueur a ouverts en y arrivant (à peu près)
    static readonly int[] Boosters = { 15, 25, 40, 60, 85, 110, 140, 170 };
    [MenuItem("Supernova TCG/Difficulté du combat")]
    public static void LogLevels() => Debug.Log("[Conquête] " + Levels(200));

    public static string Levels(int games)
    {
        var s = "victoires (%) par zone, niveaux 1 à 10 :\n";
        for (int z = 0; z < SkyMap.ZoneCount; z++)
        {
            for (int l = 1; l <= SkyMap.LevelsPerZone; l++) s += Win(z, l, Boosters[Mathf.Min(z, Boosters.Length - 1)], games).ToString().PadLeft(4);
            s += "   " + SkyMap.ZoneSet(z) + "\n";
        }
        s += "tour, étages 1, 5, 10... 60, avec 25 / 60 / 110 / 170 boosters :\n";
        foreach (int k in new[] { 25, 60, 110, 170 })
        {
            foreach (int f in new[] { 1, 5, 10, 15, 20, 25, 30, 40, 50, 60 }) s += Win(Tower.Zone, f, k, games).ToString().PadLeft(4);
            s += "\n";
        }
        return s;
    }

    // Boss : % de victoires selon la force donnée au boss (pour régler ConquestFoes.RuleForce)
    public static string Bosses(int games)
    {
        var s = "";
        for (int z = 0; z < SkyMap.ZoneCount; z++)
        {
            int now = ConquestFoes.Force(z, SkyMap.LevelsPerZone);
            for (int f = -9; f <= 9; f += 3) s += Win(z, SkyMap.LevelsPerZone, Boosters[Mathf.Min(z, Boosters.Length - 1)], games, now + f).ToString().PadLeft(4);
            s += "   " + Conquest.RuleNames[(int)ConquestFoes.RuleOf(z, SkyMap.LevelsPerZone)] + " (force -9 à +9 autour de " + now + ")\n";
        }
        return s;
    }

    // Vrais paquets des niveaux (Rate, lui, en change à chaque partie)
    static int Win(int zone, int level, int boosters, int games, int force = -1)
    {
        if (force < 0) force = ConquestFoes.Force(zone, level);
        var foe = ConquestFoes.Deck(zone, level, force);
        var rule = ConquestFoes.RuleOf(zone, level);
        int boost = ConquestFoes.Boost(force), won = 0;
        for (int n = 0; n < games; n++)
        {
            var rng = new System.Random(n * 97 + boosters);
            if (Play(Conquest.RandomDeck(SimulatedCollection(boosters, rng), rng), foe, n * 31 + level, boost, rule) > 0) won++;
        }
        return 100 * won / games;
    }

    [MenuItem("Supernova TCG/Équilibre du combat")]
    public static void Log() => Debug.Log("[Conquête] " + Run(800));

    public static string Run(int games)
    {
        var all = CardDatabase.All.ConvertAll(c => new TeamCard(c));
        var rng = new System.Random(5);
        var s = "parties gagnées avec 5 cartes d'un type :\n";
        for (int k = 0; k < CardDatabase.Kinds.Length; k++)
        {
            int won = 0;
            for (int n = 0; n < games; n++)
            {
                var d = Conquest.RandomDeck(all, rng);
                foreach (int r in FiveCards)
                {
                    int i = d.FindIndex(t => (int)t.card.rarity == r && t.card.kind != k);
                    var pool = all.FindAll(t => t.card.kind == k && (int)t.card.rarity == r && !d.Exists(x => x.card == t.card));
                    if (i >= 0 && pool.Count > 0) d[i] = pool[rng.Next(pool.Count)];
                }
                if (Play(d, Conquest.RandomDeck(all, rng), n * 31 + k) > 0) won++;
            }
            s += (k == 0 ? "au hasard" : CardDatabase.KindName(k)) + " : " + 100 * won / games + " %\n";
        }
        return s;
    }
}
