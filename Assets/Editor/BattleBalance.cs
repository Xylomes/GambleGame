using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Outil d'équilibrage du combat (éditeur seulement) : lance des centaines de combats simulés
// et écrit un rapport dans Temp/battle_balance.txt.
// Menu : Supernova TCG > Combat : équilibrage   (ou BattleBalance.Report() depuis Unity MCP)
public static class BattleBalance
{
    const int N = 400;   // combats par test

    [MenuItem("Supernova TCG/Combat : équilibrage")]
    static void Menu()
    {
        var r = Report();
        Debug.Log(r);
        EditorUtility.RevealInFinder("Temp/battle_balance.txt");
    }

    public static string Report()
    {
        var sb = new StringBuilder();
        var rng = new System.Random(1234);
        int seed = 1;

        // 1) Rôle contre rôle : 5 cartes Stellaire inventées de chaque côté, sans synergie d'album
        sb.AppendLine("=== 1. RÔLE CONTRE RÔLE (5 Stellaire contre 5 Stellaire) — % de victoires de la ligne ===");
        int roles = BattleStats.RoleNames.Length;
        sb.Append("".PadRight(13));
        for (int b = 0; b < roles; b++) sb.Append(BattleStats.RoleNames[b].Substring(0, 5).PadLeft(7));
        sb.AppendLine("   moyenne");
        for (int a = 0; a < roles; a++)
        {
            sb.Append(BattleStats.RoleNames[a].PadRight(13));
            float total = 0f;
            for (int b = 0; b < roles; b++)
            {
                int wins = 0;
                for (int i = 0; i < N; i++)
                    if (Battle.Run(FakeTeam((Role)a, Rarity.Stellaire, rng), FakeTeam((Role)b, Rarity.Stellaire, rng), seed++).winner == 0) wins++;
                float pct = 100f * wins / N;
                total += pct;
                sb.Append(pct.ToString("0").PadLeft(7));
            }
            sb.AppendLine((total / roles).ToString("0").PadLeft(10));
        }

        // 2) Rareté : 5 cartes réelles au hasard d'une rareté contre 5 d'une autre
        sb.AppendLine();
        sb.AppendLine("=== 2. RARETÉ CONTRE RARETÉ (5 cartes réelles au hasard) — % de victoires de la ligne ===");
        sb.Append("".PadRight(13));
        for (int b = 0; b < RarityInfo.Count; b++) sb.Append(RarityInfo.Names[b].Substring(0, 5).PadLeft(7));
        sb.AppendLine();
        for (int a = 0; a < RarityInfo.Count; a++)
        {
            sb.Append(RarityInfo.Names[a].PadRight(13));
            for (int b = 0; b < RarityInfo.Count; b++)
            {
                int wins = 0;
                for (int i = 0; i < N; i++)
                    if (Battle.Run(RealTeam((Rarity)a, rng), RealTeam((Rarity)b, rng), seed++).winner == 0) wins++;
                sb.Append((100f * wins / N).ToString("0").PadLeft(7));
            }
            sb.AppendLine();
        }

        // 3) Chaque Supernova : elle + 4 Stellaire au hasard, contre 5 Stellaire au hasard dont une Nébuleuse
        sb.AppendLine();
        sb.AppendLine("=== 3. CHAQUE SUPERNOVA (+ 4 Stellaire) contre (1 Nébuleuse + 4 Stellaire) — % de victoires ===");
        var novas = CardDatabase.OfRarity(Rarity.Supernova);
        var neb = CardDatabase.OfRarity(Rarity.Nebuleuse);
        foreach (var nova in novas)
        {
            int wins = 0;
            for (int i = 0; i < N; i++)
            {
                var me = RealTeam(Rarity.Stellaire, rng, 4); me.Insert(rng.Next(5), new TeamCard(nova));
                var foe = RealTeam(Rarity.Stellaire, rng, 4); foe.Insert(rng.Next(5), new TeamCard(neb[rng.Next(neb.Count)]));
                if (Battle.Run(me, foe, seed++).winner == 0) wins++;
            }
            string power = Battle.Powers.TryGetValue(nova.key, out var p) ? p[0] : "(aucun pouvoir !)";
            sb.AppendLine("  " + (100f * wins / N).ToString("0").PadLeft(3) + " %  " + nova.name + " — " + BattleStats.RoleNames[(int)BattleStats.RoleOf(nova)] + ", " + power);
        }

        // 4) Équipes réelles mélangées (toutes raretés tirées comme dans un booster) : présence d'un rôle → % de victoires
        sb.AppendLine();
        sb.AppendLine("=== 4. ÉQUIPES MÉLANGÉES (raretés comme dans les boosters) ===");
        var roleWins = new int[roles]; var roleGames = new int[roles];
        var rounds = new List<int>();
        int draws = 0, frontWins = 0;
        for (int i = 0; i < N * 5; i++)
        {
            var a = BoosterTeam(rng); var b = BoosterTeam(rng);
            var r = Battle.Run(a, b, seed++);
            rounds.Add(r.rounds);
            if (r.rounds >= Battle.MaxRounds) draws++;
            for (int side = 0; side < 2; side++)
            {
                var team = side == 0 ? a : b;
                foreach (var role in team.Select(t => BattleStats.RoleOf(t.card)).Distinct())
                {
                    roleGames[(int)role]++;
                    if (r.winner == side) roleWins[(int)role]++;
                }
            }
            if (r.winner == 0) frontWins++;
        }
        for (int k = 0; k < roles; k++)
            sb.AppendLine("  équipe avec un " + BattleStats.RoleNames[k].PadRight(12) + " : " + (100f * roleWins[k] / Mathf.Max(1, roleGames[k])).ToString("0") + " % de victoires");
        rounds.Sort();
        sb.AppendLine("  manches : médiane " + rounds[rounds.Count / 2] + ", min " + rounds[0] + ", max " + rounds[rounds.Count - 1] +
                      " ; combats arrivés à la limite de " + Battle.MaxRounds + " manches : " + draws);
        sb.AppendLine("  joueur (équipe 0) gagne " + (100f * frontWins / (N * 5)).ToString("0") + " % (doit être ~50 %)");

        // 5) Ordre : la même équipe, Gardien devant contre Gardien derrière
        sb.AppendLine();
        sb.AppendLine("=== 5. L'ORDRE COMPTE ? (même équipe : Gardien devant contre Gardien derrière) ===");
        {
            int wins = 0;
            for (int i = 0; i < N; i++)
            {
                var team = new List<TeamCard> { Pick(Role.Gardien, Rarity.Stellaire, rng), Pick(Role.Colosse, Rarity.Stellaire, rng),
                    Pick(Role.Tireur, Rarity.Stellaire, rng), Pick(Role.Pouponniere, Rarity.Stellaire, rng), Pick(Role.Essaim, Rarity.Stellaire, rng) };
                var back = new List<TeamCard>(team.Skip(1)) { team[0] };
                if (Battle.Run(team, back, seed++).winner == 0) wins++;
            }
            sb.AppendLine("  Gardien devant gagne " + (100f * wins / N).ToString("0") + " % (doit être > 50 %)");
        }

        // 6) Carte du ciel : un joueur qui a ouvert k boosters (équipe conseillée) contre chaque niveau
        sb.AppendLine();
        sb.AppendLine("=== 6. CARTE DU CIEL : % de victoires d'un joueur après k boosters (équipe conseillée) ===");
        int[] ks = { 10, 25, 50, 100, 200, 400 };
        const int Players = 10;   // 10 joueurs différents par valeur de k (la chance des boosters compte beaucoup)
        var teams = new List<List<TeamCard>>();
        var playerTeams = new List<List<List<TeamCard>>>();
        foreach (int k in ks)
        {
            var ps = new List<List<TeamCard>>();
            for (int pl = 0; pl < Players; pl++) ps.Add(BattleBots.BestTeam(SimulatedCollection(k, new System.Random(99 + k * 31 + pl))));
            playerTeams.Add(ps);
            teams.Add(ps[0]);
        }
        sb.Append("".PadRight(26));
        foreach (int k in ks) sb.Append(("k=" + k).PadLeft(7));
        sb.AppendLine();
        for (int zone = 0; zone < SkyMap.ZoneCount; zone++)
            foreach (int level in new[] { 1, 3, 5, 7, 9, 10 })
            {
                sb.Append((SkyMap.ZoneSet(zone) + " " + level + (level == SkyMap.LevelsPerZone ? " (boss)" : "")).PadRight(26));
                var bot = BattleBots.TeamFor(zone, level);
                foreach (var ps in playerTeams)
                {
                    int wins = 0;
                    foreach (var team in ps) for (int i = 0; i < 10; i++) if (Battle.Run(team, bot, seed++, SkyMap.Power(zone, level)).winner == 0) wins++;
                    sb.Append(wins.ToString().PadLeft(7));   // sur 100 combats (10 joueurs × 10)
                }
                sb.AppendLine("   bot : " + BattleBots.Points(zone, level) + " pts × " + SkyMap.Power(zone, level).ToString("0.00"));
            }
        // Tour sans fin : mêmes joueurs, étage par étage
        sb.AppendLine("--- TOUR SANS FIN ---");
        foreach (int floor in new[] { 1, 5, 10, 15, 20, 25, 30, 35, 40, 50, 60, 80 })
        {
            sb.Append(("étage " + floor + (Tower.IsBoss(floor) ? " (boss)" : "")).PadRight(26));
            var bot = Tower.TeamFor(floor);
            foreach (var ps in playerTeams)
            {
                int wins = 0;
                foreach (var team in ps) for (int i = 0; i < 10; i++) if (Battle.Run(team, bot, seed++, Tower.Power(floor)).winner == 0) wins++;
                sb.Append(wins.ToString().PadLeft(7));
            }
            sb.AppendLine("   bot : " + Tower.Points(floor) + " pts × " + Tower.Power(floor).ToString("0.00"));
        }
        for (int i = 0; i < ks.Length; i++)
            sb.AppendLine("  équipe après " + ks[i] + " boosters : " + string.Join(", ", teams[i].Select(t => t.card.name + " (" + RarityInfo.Names[(int)t.card.rarity].Substring(0, 3) + ")")));
        sb.AppendLine("  boss : " + string.Join(", ", Enumerable.Range(0, SkyMap.ZoneCount).Select(z => SkyMap.Boss(z).name)));

        // Exemple d'un combat, événement par événement
        sb.AppendLine();
        sb.AppendLine("=== EXEMPLE DE COMBAT ===");
        var ex = Battle.Run(BoosterTeam(rng), BoosterTeam(rng), 42);
        foreach (var f in ex.fighters)
            sb.AppendLine("  [" + f.index + "] " + f.card.name + " (" + RarityInfo.Names[(int)f.card.rarity] + ", " + BattleStats.RoleNames[(int)f.role] + ") PV " + f.maxHp + " ATQ " + f.atk.ToString("0") + " VIT " + f.spd.ToString("0") + " → reste " + f.hp);
        int shown = 0;
        foreach (var e in ex.events) { if (shown++ > 60) { sb.AppendLine("  ..."); break; } sb.AppendLine("  " + e); }
        sb.AppendLine("  vainqueur : " + (ex.winner == 0 ? "joueur" : "bot") + " en " + ex.rounds + " manches");

        var text = sb.ToString();
        System.IO.File.WriteAllText("Temp/battle_balance.txt", text);
        return text;
    }

    // ---------- Équipes de test ----------

    static readonly Dictionary<Role, List<CardDef>> byRole = new Dictionary<Role, List<CardDef>>();

    // Carte inventée d'un rôle et d'une rareté (clé au hasard → variation au hasard ; album unique → pas de synergie d'album)
    static TeamCard Fake(Role role, Rarity r, System.Random rng)
    {
        int kind = role == Role.Gardien ? 1 : role == Role.Eclair ? 2 : role == Role.Colosse ? 3 : role == Role.Pouponniere ? 4 :
                   role == Role.Essaim ? 5 : role == Role.Tireur ? 6 : role == Role.Pilote ? 7 : role == Role.Brasier ? 9 : 8;
        string key = "test:" + rng.Next();
        return new TeamCard(new CardDef { key = key, name = key, kind = kind, rarity = r, set = key });
    }

    static List<TeamCard> FakeTeam(Role role, Rarity r, System.Random rng)
    {
        var t = new List<TeamCard>();
        for (int i = 0; i < Battle.TeamSize; i++) t.Add(Fake(role, r, rng));
        return t;
    }

    // Vraie carte d'un rôle et d'une rareté (hors Supernova), sinon carte inventée
    static TeamCard Pick(Role role, Rarity r, System.Random rng)
    {
        var pool = CardDatabase.OfRarity(r).Where(c => BattleStats.RoleOf(c) == role).ToList();
        return pool.Count > 0 ? new TeamCard(pool[rng.Next(pool.Count)]) : Fake(role, r, rng);
    }

    static List<TeamCard> RealTeam(Rarity r, System.Random rng, int n = Battle.TeamSize)
    {
        var pool = CardDatabase.OfRarity(r);
        var t = new List<TeamCard>();
        while (t.Count < n) { var c = pool[rng.Next(pool.Count)]; if (t.All(x => x.card != c) || pool.Count < n) t.Add(new TeamCard(c)); }
        return t;
    }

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

    // 5 cartes aux raretés tirées comme dans un booster (60 / 25 / 10 / 4 / 1 %)
    static List<TeamCard> BoosterTeam(System.Random rng)
    {
        var t = new List<TeamCard>();
        while (t.Count < Battle.TeamSize)
        {
            float roll = (float)rng.NextDouble() * 100f; int r = 0;
            while (r < RarityInfo.Count - 1 && roll >= RarityInfo.Weights[r]) { roll -= RarityInfo.Weights[r]; r++; }
            var pool = CardDatabase.OfRarity((Rarity)r);
            var c = pool[rng.Next(pool.Count)];
            if (t.All(x => x.card != c)) t.Add(new TeamCard(c));
        }
        return t;
    }
}
