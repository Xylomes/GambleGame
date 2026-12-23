using System.Collections.Generic;
using UnityEngine;

// Les bots : l'équipe d'un niveau de la carte du ciel, et le rangement automatique d'une équipe.
// L'équipe d'un niveau est toujours la même (tirée avec une graine fixe) : on peut la rejouer et l'apprendre.
public static class BattleBots
{
    // Difficulté : chaque « point » fait monter une carte du bot d'une rareté (Poussière → Lunaire → ... → Supernova).
    // 5 cartes : de 0 point (5 Poussière) à 20 points (5 Supernova). Le joueur trouve vite quelques cartes rares
    // (après 25 boosters, son équipe conseillée vaut déjà ~17 points) : les points montent vite au début, puis lentement.
    // Zone z : de ZoneStart(z) points au niveau 1 à ZoneEnd(z) au niveau 9 ; le boss (niveau 10) a une Supernova + ZoneEnd + 1.
    // Plafond à 18 points (+1 pour le boss) : les bots d'un seul album ont toujours une grosse synergie (jusqu'à +35 %).
    public static float ZoneStart(int zone) => 18f - 16f * Mathf.Pow(0.6f, zone);   // 2 ; 8,4 ; 12,2 ; 14,5 ; 15,9 ; 16,7
    public static float ZoneEnd(int zone) => 18f - 7f * Mathf.Pow(0.6f, zone);      // 11 ; 13,8 ; 15,5 ; 16,5 ; 17,1 ; 17,5

    public static int Points(int zone, int level)
    {
        if (level >= SkyMap.LevelsPerZone) return Mathf.RoundToInt(ZoneEnd(zone)) + 1;
        return Mathf.RoundToInt(Mathf.Lerp(ZoneStart(zone), ZoneEnd(zone), (level - 1) / (SkyMap.LevelsPerZone - 2f)));
    }

    public static List<TeamCard> TeamFor(int zone, int level) => Build(zone, Points(zone, level), level == SkyMap.LevelsPerZone, level);

    // Équipe de l'album d'une zone : points à répartir, boss (une Supernova en plus), graine
    public static List<TeamCard> Build(int zone, int points, bool boss, int seed)
    {
        string set = SkyMap.ZoneSet(zone);
        var album = CardDatabase.InSet(set);
        var rng = new System.Random((int)BattleStats.StableHash(set) ^ (seed * 7919));   // toujours la même équipe pour ce niveau
        var rarities = new int[Battle.TeamSize];
        if (boss) { rarities[0] = (int)Rarity.Supernova; points -= (int)Rarity.Supernova; }
        int max = points > 15 ? (int)Rarity.Supernova : (int)Rarity.Nebuleuse;   // Supernova seulement pour les bots les plus forts
        for (int p = 0, slot = boss ? 1 : 0; p < points; p++)
        {
            // monte la carte suivante qui n'est pas déjà au maximum
            for (int tries = 0; tries < Battle.TeamSize && rarities[slot] >= max; tries++) slot = (slot + 1) % Battle.TeamSize;
            if (rarities[slot] >= max) break;
            rarities[slot]++;
            slot = (slot + 1) % Battle.TeamSize;
            if (boss && slot == 0) slot = 1;
        }

        var team = new List<TeamCard>();
        if (boss) team.Add(new TeamCard(SkyMap.Boss(zone)));
        for (int i = 0; team.Count < Battle.TeamSize && i < 50; i++)
        {
            var card = PickCard(album, (Rarity)rarities[team.Count % Battle.TeamSize], rng, team);
            if (card != null) team.Add(new TeamCard(card));
        }
        return Arrange(team);
    }

    // Une carte de l'album de cette rareté (ou de la plus proche en dessous), pas déjà dans l'équipe
    static CardDef PickCard(List<CardDef> album, Rarity r, System.Random rng, List<TeamCard> team)
    {
        for (int k = (int)r; k >= 0; k--)
        {
            var pool = album.FindAll(c => (int)c.rarity == k && !team.Exists(t => t.card == c));
            if (pool.Count > 0) return pool[rng.Next(pool.Count)];
        }
        return null;
    }

    // Range une équipe : ceux qui encaissent devant, ceux qui soignent et soutiennent derrière
    static readonly Role[] FrontToBack = { Role.Gardien, Role.Colosse, Role.Essaim, Role.Brasier, Role.Eclair, Role.Guide, Role.Tireur, Role.Pilote, Role.Pouponniere };
    public static List<TeamCard> Arrange(List<TeamCard> team)
    {
        var sorted = new List<TeamCard>(team);
        sorted.Sort((a, b) =>
        {
            int ra = System.Array.IndexOf(FrontToBack, BattleStats.RoleOf(a.card));
            int rb = System.Array.IndexOf(FrontToBack, BattleStats.RoleOf(b.card));
            if (ra != rb) return ra.CompareTo(rb);
            return BattleStats.For(b.card, b.prismatic, b.hyper).hp.CompareTo(BattleStats.For(a.card, a.prismatic, a.hyper).hp);
        });
        return sorted;
    }

    // Équipe conseillée parmi les cartes possédées : on prend les 10 plus fortes (PV × attaque) et on essaie
    // toutes les équipes de 5 parmi elles (252), synergies comprises ; puis on la range.
    const int Candidates = 10;
    public static List<TeamCard> BestTeam(List<TeamCard> owned)
    {
        var sorted = new List<TeamCard>(owned);
        sorted.Sort((a, b) => Score(b).CompareTo(Score(a)));
        var top = sorted.GetRange(0, Mathf.Min(Candidates, sorted.Count));
        if (top.Count <= Battle.TeamSize) return Arrange(top);

        List<TeamCard> best = null; float bestScore = -1f;
        var pick = new List<TeamCard>();
        void Try(int start)
        {
            if (pick.Count == Battle.TeamSize)
            {
                float sc = TeamScore(pick);
                if (sc > bestScore) { bestScore = sc; best = new List<TeamCard>(pick); }
                return;
            }
            for (int i = start; i <= top.Count - (Battle.TeamSize - pick.Count); i++) { pick.Add(top[i]); Try(i + 1); pick.RemoveAt(pick.Count - 1); }
        }
        Try(0);
        return Arrange(best);
    }

    // Force d'une équipe : somme des forces, avec le bonus de synergie de chaque carte
    static float TeamScore(List<TeamCard> team)
    {
        float total = 0f;
        foreach (var t in team)
        {
            int sameRole = 0, sameSet = 0;
            var role = BattleStats.RoleOf(t.card);
            foreach (var o in team) { if (BattleStats.RoleOf(o.card) == role) sameRole++; if (o.card.set == t.card.set) sameSet++; }
            float k = 1f + Battle.TypeBonus(sameRole) + Battle.SetBonus(sameSet);
            total += Score(t) * k * k;   // PV et attaque montent tous les deux
        }
        return total;
    }

    static float Score(TeamCard t)
    {
        var s = BattleStats.For(t.card, t.prismatic, t.hyper);
        return s.hp * s.atk * (Battle.Powers.ContainsKey(t.card.key) ? 1.2f : 1f);
    }

    // Toutes les cartes possédées par le joueur (version prismatique si on l'a : elle est plus forte)
    public static List<TeamCard> OwnedCards()
    {
        var list = new List<TeamCard>();
        var d = Save.Data;
        foreach (var c in CardDatabase.All)
            if (Save.Owned(c.id) > 0)
            {
                bool hyper = d.hyperCounts[c.id] > 0;   // la meilleure version qu'on possède
                list.Add(new TeamCard(c, !hyper && d.prismCounts[c.id] > 0, hyper));
            }
        return list;
    }
}
