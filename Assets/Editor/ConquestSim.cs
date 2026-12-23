using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Équilibre des pouvoirs de Conquête : pour chaque type, un paquet avec 5 cartes de ce type contre des paquets variés.
// Menu Supernova TCG > Équilibre du nouveau combat (résultat dans la console, quelques secondes).
public static class ConquestSim
{
    static readonly int[] FiveCards = { 0, 1, 1, 2, 3 };   // raretés des 5 cartes échangées

    public static int Play(List<TeamCard> a, List<TeamCard> b, int seed)
    {
        var g = new Conquest(a, b, seed);
        while (!g.over)
        {
            var p0 = g.Plan(0); var p1 = g.Plan(1);
            foreach (var x in p0) g.Do(x);
            foreach (var x in p1) g.Do(x);
            g.EndTurn();
        }
        return g.Result();
    }

    [MenuItem("Supernova TCG/Équilibre du nouveau combat")]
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
