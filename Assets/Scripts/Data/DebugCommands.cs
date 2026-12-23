using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Commandes de debug tapées dans l'écran Réglages (idée 6), pour tester sans attendre la chance.
// Run("/give hyper") exécute la commande et renvoie la ligne de réponse à afficher.
// Pour ajouter une commande : un "case" dans Run, et une ligne dans Entries (liste du bouton COMMANDES et de /aide).
public static class DebugCommands
{
    public struct Entry
    {
        public string example;       // écrit dans la console quand on touche la commande dans la liste
        public string syntax;        // ce qu'on affiche
        public string description;
        public Entry(string example, string syntax, string description) { this.example = example; this.syntax = syntax; this.description = description; }
    }

    public static readonly Entry[] Entries =
    {
        new Entry("/give hyper", "/give hyper [carte]", "Donne une Hyper Supernova : au hasard, ou celle choisie (/give hyper soleil)."),
        new Entry("/give ", "/give <carte> [prism | hyper]", "Donne une carte : clé ou nom (planet:mars, Mars, m31). Ajoute prism ou hyper pour cette version."),
        new Entry("/give all", "/give all", "Donne toute la collection (1 exemplaire de chaque carte manquante)."),
        new Entry("/pack hyper", "/pack hyper  ·  /pack prism", "Le prochain booster contient une Hyper Supernova, ou une carte prismatique."),
        new Entry("/pack supernova", "/pack <rareté>", "Le prochain booster contient une carte de cette rareté : supernova, nebuleuse, stellaire ou lunaire."),
        new Entry("/packs 5", "/packs <nombre>", "Ajoute des boosters à la réserve."),
        new Entry("/dust 1000", "/dust <nombre>", "Ajoute de la poussière d'étoile (un nombre négatif en enlève)."),
        new Entry("/win 1 10", "/win <zone> <niveau>", "Gagne un niveau de la carte du ciel (zone 1 à 6, niveau 1 à 10) avec ses récompenses."),
        new Entry("/combat ", "/combat <mot de passe>", "Passe du combat normal à l'essai du nouveau combat (et inversement), tant que le cheat mode est activé."),
        new Entry("/reset", "/reset oui", "Efface toute la partie : cartes, poussière, boosters (/annuler pour la récupérer)."),
        new Entry("/annuler", "/annuler", "Remet la partie d'avant le dernier /reset ou la dernière récupération par code."),
        new Entry("/tuto", "/tuto", "Relance le tuto du début, sans toucher à ta partie."),
        new Entry("/aide", "/aide", "Écrit la liste des commandes dans la console."),
    };

    public static string Help
    {
        get
        {
            var sb = new System.Text.StringBuilder();
            foreach (var e in Entries) sb.Append(sb.Length > 0 ? "\n" : "").Append("<color=#FFD966>").Append(e.syntax).Append("</color> : ").Append(e.description);
            return sb.ToString();
        }
    }

    const string CombatPassword = "1234";   // évite juste d'ouvrir l'essai par erreur : le code est public, ce n'est pas un vrai secret

    static readonly CompareInfo Cmp = CultureInfo.InvariantCulture.CompareInfo;
    const CompareOptions Loose = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

    public static string Run(string line)
    {
        line = (line ?? "").Trim();
        if (line.Length == 0) return "";
        if (line[0] == '/') line = line.Substring(1);
        var words = new List<string>(line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries));
        if (words.Count == 0) return "";
        string cmd = words[0].ToLowerInvariant();
        words.RemoveAt(0);
        var d = Save.Data;

        switch (cmd)
        {
            case "help":
            case "aide":
                return Help;

            case "give":
            {
                if (words.Count == 0) return Error("/give <carte>, /give hyper ou /give all");
                if (Is(words[0], "all") || Is(words[0], "tout"))
                {
                    foreach (var c in CardDatabase.All) if (Save.Owned(c.id) == 0) d.counts[c.id] = 1;
                    Save.Write();
                    return Ok("toute la collection (" + CardDatabase.Count + " cartes)");
                }
                bool hyper = false, prism = false;
                if (Is(words[0], "hyper")) { hyper = true; words.RemoveAt(0); }
                if (words.Count > 1 && Is(words[words.Count - 1], "hyper")) { hyper = true; words.RemoveAt(words.Count - 1); }
                if (words.Count > 1 && (Is(words[words.Count - 1], "prism") || Is(words[words.Count - 1], "prismatique"))) { prism = true; words.RemoveAt(words.Count - 1); }

                CardDef card;
                if (words.Count == 0)
                {
                    if (!hyper) return Error("quelle carte ?");
                    card = RandomHyperTarget();
                }
                else
                {
                    string err;
                    card = Find(string.Join(" ", words), out err);
                    if (card == null) return Error(err);
                }
                if (hyper && card.rarity != Rarity.Supernova) return Error(card.name + " n'est pas une Supernova (seules les Supernova ont une version Hyper)");

                if (hyper) d.hyperCounts[card.id]++;
                else if (prism) d.prismCounts[card.id]++;
                else d.counts[card.id]++;
                Save.MarkGot(card.id);
                Save.Write();
                return Ok(card.name + (hyper ? " en HYPER SUPERNOVA" : prism ? " prismatique" : "") + "  (" + card.key + ")");
            }

            case "pack":
            {
                if (words.Count == 0) return Error("/pack hyper, prism, supernova, nebuleuse, stellaire ou lunaire");
                string w = words[0];
                if (Is(w, "hyper")) { Booster.ForceHyper = true; return Ok("le prochain booster contient une Hyper Supernova"); }
                if (Is(w, "prism") || Is(w, "prismatique")) { Booster.ForcePrism = true; return Ok("la dernière carte du prochain booster sera prismatique"); }
                for (int r = 1; r < RarityInfo.Count; r++)
                    if (Is(w, RarityInfo.Name((Rarity)r)) || Is(w, ((Rarity)r).ToString()))
                    {
                        Booster.ForceRarity = (Rarity)r;
                        return Ok("le prochain booster contient une carte " + RarityInfo.Name((Rarity)r));
                    }
                return Error("rareté inconnue : " + w);
            }

            case "packs":
            case "boosters":
            {
                int n;
                if (words.Count == 0 || !int.TryParse(words[0], out n) || n <= 0) return Error("/packs <nombre>");
                d.packs += n;
                Save.Write();
                return Ok("+" + n + " boosters (" + d.packs + " en réserve)");
            }

            case "dust":
            case "poussiere":
            case "poussière":
            {
                int n;
                if (words.Count == 0 || !int.TryParse(words[0], out n)) return Error("/dust <nombre>");
                d.dust = Mathf.Max(0, d.dust + n);
                Save.Write();
                return Ok((n >= 0 ? "+" : "") + n + " poussière d'étoile (" + d.dust + " en tout)");
            }

            case "win":
            {
                int zone, level;
                if (words.Count < 2 || !int.TryParse(words[0], out zone) || !int.TryParse(words[1], out level)) return Error("/win <zone> <niveau>, ex. /win 1 10");
                if (zone < 1 || zone > SkyMap.ZoneCount) return Error("zone de 1 à " + SkyMap.ZoneCount);
                if (level < 1 || level > SkyMap.LevelsPerZone) return Error("niveau de 1 à " + SkyMap.LevelsPerZone);
                var rew = SkyMap.Win(zone - 1, level);
                return Ok("niveau " + level + " de « " + SkyMap.ZoneSet(zone - 1) + " » gagné : +" + rew.dust + " poussière"
                          + (rew.packs > 0 ? ", +" + rew.packs + " booster" : "")
                          + (rew.title != null ? ", titre « " + rew.title + " »" : "")
                          + (rew.specialPacks.Count > 0 ? ", " + rew.specialPacks.Count + " boosters spéciaux" : ""));
            }

            case "combat":
                if (words.Count == 0 || words[0] != CombatPassword) return Error("mot de passe incorrect");
                bool on = SkyMap.ToggleConquest();
                if (d.tutorial >= Tutorial.ConquestStep) { d.tutorial = on ? Tutorial.ConquestStep : Tutorial.Done; Save.Write(); }   // revoir son tuto à chaque ouverture
                if (!on) return Ok("combat normal remis");
                return Ok("nouveau combat ouvert : touche Combat" + (Save.UniqueOwned < Conquest.DeckSize ? " (il te faut d'abord " + Conquest.DeckSize + " cartes différentes)" : ""));

            case "reset":
                if (words.Count == 0 || !Is(words[0], "oui")) return "⚠ Efface toute la partie (cartes, poussière, boosters). Pour confirmer : /reset oui";
                Save.ResetAll();
                return Ok("partie effacée (/annuler pour la récupérer)");

            case "annuler":
                return Save.Undo() ? Ok("partie d'avant remise : " + Save.UniqueOwned + " cartes") : Error("aucune partie à remettre");

            case "tuto":
                d.tutorial = 0;
                Save.Write();
                return Ok("le tuto recommence sur l'accueil");

            default:
                return Error("commande inconnue « /" + cmd + " » (tape /aide)");
        }
    }

    static string Ok(string s) => "<color=#8CFF9E>OK :</color> " + s;
    static string Error(string s) => "<color=#FF7A7A>Erreur :</color> " + s;
    static bool Is(string a, string b) => Cmp.Compare(a, b, Loose) == 0;

    // Une Supernova dont on n'a pas encore la version Hyper (sinon n'importe laquelle)
    static CardDef RandomHyperTarget()
    {
        var all = CardDatabase.OfRarity(Rarity.Supernova);
        var missing = all.FindAll(c => !Save.OwnsHyper(c.id));
        var pool = missing.Count > 0 ? missing : all;
        return pool[Random.Range(0, pool.Count)];
    }

    // Cherche une carte : clé exacte, puis nom exact, puis nom ou n° de catalogue qui contient le texte
    static CardDef Find(string text, out string error)
    {
        error = null;
        var byKey = CardDatabase.ByKey(text.ToLowerInvariant());
        if (byKey != null) return byKey;
        foreach (var c in CardDatabase.All) if (Is(c.name, text)) return c;
        var found = new List<CardDef>();
        foreach (var c in CardDatabase.All)
            if (Cmp.IndexOf(c.searchText, text, Loose) >= 0) found.Add(c);
        if (found.Count == 1) return found[0];
        if (found.Count == 0) { error = "aucune carte « " + text + " »"; return null; }
        // Plusieurs : on prend la plus courte (« Mars » plutôt que « Mars Pathfinder »)
        found.Sort((a, b) => a.name.Length.CompareTo(b.name.Length));
        return found[0];
    }
}
