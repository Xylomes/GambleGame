using UnityEditor;
using UnityEngine;

// Vérifie les règles des missions, des cadeaux d'album, de la tour, des événements, du quiz et du pouvoir de combat (sans toucher à la sauvegarde).
public static class RewardsCheck
{
    [MenuItem("Supernova TCG/Vérifier missions et cadeaux")]
    public static void Run()
    {
        int errors = 0;
        void Is(bool ok, string what) { if (!ok) { errors++; Debug.LogError("[RewardsCheck] " + what); } }

        Is(AlbumRewards.Reached(0, 78) == 0, "album vide");
        Is(AlbumRewards.Reached(19, 78) == 0 && AlbumRewards.Reached(20, 78) == 1, "palier 25 % de 78 cartes = 20 cartes");
        Is(AlbumRewards.Reached(77, 78) == 3 && AlbumRewards.Reached(78, 78) == 4, "palier 100 % seulement avec toutes les cartes");

        Is(Daily.NextStreak(100, 101, 3) == 4, "la série continue le lendemain");
        Is(Daily.NextStreak(100, 101, 7) == 1, "la série recommence après 7 jours");
        Is(Daily.NextStreak(100, 102, 3) == 1, "un jour manqué remet la série à 1");
        Is(Daily.NextStreak(0, 100, 0) == 1, "premier lancement");
        Is(!Daily.IsNewDay(100, 100) && Daily.IsNewDay(100, 101) && !Daily.IsNewDay(100, 99) && Daily.IsNewDay(100, 90), "changement de jour");

        for (int f = 1; f < 200; f++)
            Is(Tower.Points(f + 1) >= Tower.Points(f) && Tower.Growth(f + 1) >= Tower.Growth(f) && Tower.TeamFor(f).Count == Battle.TeamSize, "tour : étage " + f);
        for (int z = 0; z < SkyMap.ZoneCount; z++) for (int l = 1; l <= SkyMap.LevelsPerZone; l++) Is(SkyMap.Power(z, l) > 0.8f && SkyMap.Power(z, l) < 1.5f, "carte du ciel : force de la zone " + z + " niveau " + l);
        Is(Tower.Power(200) > Tower.Power(100), "la tour devient toujours plus dure");
        Is(Tower.Reward(5).packs == 1 && Tower.Reward(10).specialPacks.Count == 1 && Tower.Reward(11).packs == 0, "tour : récompenses");

        // Code de sauvegarde : aller-retour exact, même au milieu d'un message ; un code coupé est refusé
        string code = Save.ToCode(), json = Save.FromCode("Ma partie :\n" + code.Insert(200, "\n") + "\n", out var copy);
        Is(json == PlayerPrefs.GetString("cielprofond_save_v2") && Save.CountCards(copy) == Save.UniqueOwned, "code de sauvegarde : partie différente");
        Is(Save.FromCode(code.Substring(0, code.Length - 40), out _) == null && Save.FromCode(code.Substring(0, code.Length / 2 / 4 * 4 + 3), out _) == null, "code de sauvegarde : code coupé accepté");
        Is(Save.FromCode("bonjour", out _) == null && Save.FromCode(null, out _) == null, "code de sauvegarde : faux code accepté");
        var fought = new SaveData { packsOpened = 3, battlesWon = 1 }; var calm = new SaveData { packsOpened = 3 };
        Is(Tutorial.FirstStep(new SaveData()) == 0 && Tutorial.FirstStep(calm) == Tutorial.CombatStep && Tutorial.FirstStep(fought) == Tutorial.Done, "tuto : étape de départ");
        Is(Tutorial.Renumber(3, calm) == 6 && Tutorial.Renumber(9, calm) == Tutorial.CombatStep && Tutorial.Renumber(0, calm) == 0 && Tutorial.Renumber(-1, calm) == -1 && Tutorial.Renumber(Tutorial.Done, calm) == Tutorial.Done
            && Tutorial.Renumber(13, calm) == Tutorial.CombatStep && Tutorial.Renumber(13, fought) == Tutorial.Done && Tutorial.Renumber(12, fought) == 12, "tuto : anciens numéros");

        // Événements du ciel : la carte existe, et jamais deux le même jour
        foreach (var e in SkyEvents.All) Is(CardDatabase.ByKey(e.card) != null, "événement " + e.name + " : carte inconnue " + e.card);
        for (var day = new System.DateTime(2028, 1, 1); day.Year == 2028; day = day.AddDays(1))
            Is(System.Array.FindAll(SkyEvents.All, e => e.IsOn(day)).Length <= 1, "deux événements le " + day.ToShortDateString());
        Is(SkyEvents.At(new System.DateTime(2027, 8, 12, 23, 59, 0))?.name == "Perséides" && SkyEvents.At(new System.DateTime(2027, 8, 15)) == null, "dates des Perséides");

        // Quiz : chaque carte donne une question correcte (4 réponses différentes, la bonne au bon endroit)
        var rng = new System.Random(5);
        foreach (var c in CardDatabase.All)
            foreach (bool onStat in new[] { false, true })
            {
                var q = Quiz.Make(c, onStat, rng);
                if (q == null) { Is(onStat, "quiz : pas de question pour " + c.name); continue; }
                Is(new System.Collections.Generic.HashSet<string>(q.answers).Count == Quiz.AnswerCount, "quiz : réponses en double pour " + c.name);
                Is(onStat ? System.Array.Exists(c.stats, s => Lang.T(s.value) == q.answers[q.right]) : q.answers[q.right] == c.name, "quiz : mauvaise bonne réponse pour " + c.name);
            }

        for (int i = 0; i < 500; i++)
        {
            var q = Quiz.Next(rng);
            Is(!q.card.key.StartsWith("constellation:") || q.answers[q.right] != q.card.name, "quiz : le nom de la constellation est écrit sur sa photo");
        }

        // Pouvoir du joueur : le combat est identique jusqu'à la manche où il agit
        for (int seed = 0; seed < 60; seed++)
        {
            var me = Tower.TeamFor(20 + seed % 7); var bot = Tower.TeamFor(21 + seed % 9);
            var plain = Battle.Run(me, bot, seed);
            int round = 1 + seed % System.Math.Min(3, plain.rounds);
            for (int act = 1; act <= 3; act++)
            {
                var with = Battle.Run(me, bot, seed, 1f, (BattleAction)act, round);
                int at = plain.events.FindIndex(e => e.type == BattleEventType.Round && e.amount == round);
                bool same = with.events.Count > at + 1 && with.events[at + 1].type == BattleEventType.Power && with.events[at + 1].source == -1;
                for (int i = 0; i <= at && same; i++) same = plain.events[i].ToString() == with.events[i].ToString();
                Is(same, "pouvoir " + (BattleAction)act + " : le début du combat change (graine " + seed + ")");
            }
        }

        // Tout l'état visible d'une partie, pour vérifier qu'annuler remet tout comme avant (l'ordre des cartes en main ne compte pas)
        string State(Conquest g)
        {
            var t = "";
            for (int s = 0; s < 2; s++)
            {
                var h = g.hand[s].ConvertAll(c => c.card.card.id); h.Sort();
                t += g.energy[s] + " " + g.cheaper[s] + g.usedExplosion[s] + " " + string.Join(",", h);
                for (int p = 0; p < Conquest.Places; p++) { t += "|" + g.Total(s, p) + ":"; foreach (var c in g.Cards(s, p)) t += c.card.card.id + "m" + c.movedTurn + (c.exploded ? "x" : "") + "+" + c.extra + ","; }
            }
            return t;
        }

        // Conquête : règles respectées sur 400 parties ordinateur contre ordinateur, et aucun camp avantagé
        var all = CardDatabase.All.ConvertAll(c => new TeamCard(c));
        // Une partie sur deux sans règle (la chance des deux camps se mesure sur celles-là), les autres avec chaque règle de boss à tour de rôle
        int won = 0, lost = 0;
        for (int n = 0; n < 800; n++)
        {
            var rule = n % 2 == 0 ? ConquestRule.None : (ConquestRule)(1 + n / 2 % (Conquest.RuleNames.Length - 1));
            var g = new Conquest(Conquest.RandomDeck(all, rng), Conquest.RandomDeck(all, rng), n, null, 0, rule);
            Is(g.hand[0].Exists(c => c.Cost <= g.energy[0]) && g.hand[1].Exists(c => c.Cost <= g.energy[1]), "conquête : rien à jouer au 1er tour");
            Is(g.hand[0][0].Cost <= g.energy[0], "conquête : la 1re carte (tuto) n'est pas jouable");
            for (int t = 1; t <= Conquest.Turns; t++)
            {
                Is(g.turn == t && !g.over, "conquête : tour " + t);
                var start = State(g);
                var energy = new[] { g.energy[0], g.energy[1] };
                var plans = new[] { g.Plan(0), g.Plan(1) };   // chacun choisit sans voir l'autre
                Is(State(g) == start, "conquête : préparer le tour change la partie");
                for (int s = 0; s < 2; s++)
                {
                    var before = State(g);
                    int spent = 0;
                    foreach (var a in plans[s]) { Is(g.Do(a), "conquête : action prévue impossible"); if (a.type == ConquestMove.Play) spent += a.paid; }
                    Is(g.energy[s] >= 0 && spent + g.energy[s] == energy[s] && energy[s] == Conquest.EnergyAt(t), "conquête : énergie");
                    if (plans[s].Count == 0) continue;
                    // Tout annuler, en commençant par la 1re action (les autres se refont sans elle), rend la partie comme avant ; puis on refait tout
                    foreach (var a in plans[s]) while (g.CanTakeBack(a.card)) Is(g.TakeBack(a.card), "conquête : annuler");
                    Is(State(g) == before, "conquête : annuler ne remet pas tout comme avant");
                    foreach (var a in plans[s]) Is(g.Do(a), "conquête : refaire une action");
                }
                var top = g.Cards(0, 0).ToArray();
                g.EndTurn();
                if (t != Conquest.EventTurn) continue;
                if (rule == ConquestRule.Collision) Is(string.Join(",", System.Array.ConvertAll(top, c => c.card.card.key)) == string.Join(",", g.Cards(0, 2).ConvertAll(c => c.card.card.key)) && g.Cards(0, 2).TrueForAll(c => c.place == 2), "conquête : Collision");
                if (rule == ConquestRule.Nova) Is(g.Cards(0, 1).Count == 0 && g.Cards(1, 1).Count == 0, "conquête : Supernova");
            }
            Is(g.over && g.Plan(0).Count == 0, "conquête : la partie continue après la fin");
            for (int s = 0; s < 2; s++) for (int p = 0; p < Conquest.Places; p++) Is(g.Cards(s, p).Count <= Conquest.MaxPerPlace, "conquête : trop de cartes sur un lieu");
            if (rule != ConquestRule.None) continue;
            if (g.Result() > 0) won++; else if (g.Result() < 0) lost++;
        }
        Is(Mathf.Abs(won - lost) < 80, "conquête : un camp est avantagé (" + won + " / " + lost + ")");
        // Paquet conseillé : 10 cartes différentes, les meilleures versions d'abord ; une ancienne sauvegarde a un paquet vide
        var mine = all.ConvertAll(t => new TeamCard(t.card, t.card.id % 7 == 0));
        var tip = Conquest.RandomDeck(mine, rng, true);
        Is(tip.Count == Conquest.DeckSize && new System.Collections.Generic.HashSet<CardDef>(tip.ConvertAll(t => t.card)).Count == Conquest.DeckSize && tip.TrueForAll(t => t.prismatic), "conquête : paquet conseillé");
        // Adversaires : 10 cartes différentes de l'album, toujours les mêmes, le boss dans le paquet du niveau 10, et de plus en plus forts
        void Foe(int zone, int level, int album, bool boss)
        {
            var d = ConquestFoes.Deck(zone, level).ConvertAll(t => t.card);
            string what = "conquête : adversaire, zone " + zone + " niveau " + level;
            Is(new System.Collections.Generic.HashSet<CardDef>(d).Count == Conquest.DeckSize && d.TrueForAll(c => c.set == SkyMap.ZoneSet(album)), what);
            Is(string.Join(",", d.ConvertAll(c => c.key)) == string.Join(",", ConquestFoes.Deck(zone, level).ConvertAll(t => t.card.key)), what + " change d'une fois à l'autre");
            Is(!boss || d.Contains(SkyMap.Boss(album)), what + " sans son boss");
        }
        for (int z = 0; z < SkyMap.ZoneCount; z++) for (int l = 1; l <= SkyMap.LevelsPerZone; l++)
        {
            Foe(z, l, z, l == SkyMap.LevelsPerZone);
            Is(l == 1 || l == SkyMap.LevelsPerZone || ConquestFoes.Force(z, l) >= ConquestFoes.Force(z, l - 1), "conquête : force de la zone " + z + " niveau " + l);
        }
        for (int z = 0; z < SkyMap.ZoneCount; z++) Is((int)ConquestFoes.RuleOf(z, SkyMap.LevelsPerZone) == z + 1 && ConquestFoes.RuleOf(z, 9) == ConquestRule.None, "conquête : règle du boss de la zone " + z);
        for (int f = 1; f <= 100; f++) Foe(Tower.Zone, f, (f - 1) % SkyMap.ZoneCount, Tower.IsBoss(f));
        Is(JsonUtility.FromJson<SaveData>("{\"dust\":5}").deck.Count == 0, "conquête : paquet d'une ancienne sauvegarde");
        foreach (var p in Conquest.AllPlaces) Is(CardDatabase.ByKey(p.photo) != null, "conquête : photo inconnue " + p.photo);
        foreach (var p in Conquest.AllPlaces) Is(p.kinds.Length <= 2, "conquête : 2 logos au maximum sous un lieu, " + p.name);

        if (errors == 0) Debug.Log("[RewardsCheck] tout est bon");
    }
}
