using System.Collections.Generic;
using UnityEngine;

// Moteur du combat automatique (idée 4) : aucune interface ici, seulement les règles.
// Battle.Run calcule tout le combat d'un coup et renvoie la liste des événements (attaques, soins, K.O....),
// que l'écran de combat jouera ensuite en animation. Même graine = même combat (rejouable).
//
// Règles :
// - 2 équipes de 5 cartes au plus. La carte n°1 est devant : c'est elle que l'ennemi frappe d'habitude.
// - Début du combat : synergies (même type, même album), Guides, Pilotes, pouvoirs de départ des Supernova.
// - Chaque manche, toutes les cartes vivantes agissent, de la plus rapide à la plus lente.
// - Une équipe gagne quand toutes les cartes adverses sont K.O. Après MaxRounds manches : l'équipe qui a
//   gardé le plus de PV (en %) gagne.

public struct TeamCard
{
    public CardDef card;
    public bool prismatic;
    public bool hyper;   // Hyper Supernova : plus forte, pouvoir renforcé
    public UnityEngine.Color Color => hyper ? RarityInfo.HyperColor : RarityInfo.GetColor(card.rarity);
    public TeamCard(CardDef card, bool prismatic = false, bool hyper = false) { this.card = card; this.prismatic = prismatic; this.hyper = hyper; }
}

// Pouvoir du joueur : un seul par combat, il agit au début d'une manche
public enum BattleAction { None, Meteor, Heal, Shield }

public enum BattleEventType { Buff, Attack, Hit, Dodge, Heal, KO, Power, Revive, Round, End }

public struct BattleEvent
{
    public BattleEventType type;
    public int source, target;   // index du combattant (0..4 : joueur, 5..9 : bot), -1 = aucun
    public int amount;           // dégâts, soin, n° de manche...
    public string text;          // Buff / Power : texte à afficher
    public override string ToString() => type + " " + source + "→" + target + " " + amount + (text != null ? " « " + text + " »" : "");
}

public class Fighter
{
    public int index, side, slot;          // side 0 = joueur, 1 = bot ; slot 0 = devant
    public CardDef card;
    public bool prismatic, hyper;
    public Role role;
    public int maxHp, hp;
    public float atk, spd;
    public bool Alive => hp > 0;
    public bool IsSupernova(string key) => card.key == key;
    // Force d'un pouvoir : valeur normale, ou valeur renforcée pour une Hyper Supernova
    public float P(float normal, float hyperValue) => hyper ? hyperValue : normal;
    // pour les pouvoirs
    public bool usedRevive, usedFirstStrike, usedFlare;
}

public class BattleResult
{
    public int winner;                     // 0 = joueur, 1 = bot
    public int rounds;
    public Fighter[] fighters;             // état final (index 0..4 joueur, 5..9 bot)
    public readonly List<BattleEvent> events = new List<BattleEvent>();
}

public static class Battle
{
    public const int MaxRounds = 40;
    public const int TeamSize = 5;

    // ---------- Chiffres d'équilibrage ----------
    const float GuardArmor = 0.75f;          // Gardien : dégâts reçus × 0,75
    const float DodgeChance = 0.20f;         // Éclair : 20 % de chances d'esquiver
    const int SwarmHits = 3;                 // Essaim : 3 coups...
    const float SwarmHit = 0.40f;            // ... de 40 % de l'attaque chacun
    const float HealPower = 1.5f;            // Pouponnière : soin = 1,5 × attaque
    const float BlazeSplash = 0.25f;         // Brasier (étoiles) : frappe la carte de devant, et brûle chacune des autres à 25 % de l'attaque
    const float GuideBuff = 0.10f;           // chaque Guide : +10 % d'attaque à toute l'équipe...
    const float GuideMax = 0.25f;            // ... mais +25 % au plus
    const float PilotBuff = 0.20f;           // chaque Pilote : +20 % attaque et vitesse aux Tireurs (engins)
    const float MeteorDamage = 0.12f;        // pouvoir du joueur : chaque ennemi perd 12 % de ses PV max
    const float ActionHeal = 0.20f;          // ... ou chaque allié vivant regagne 20 % de ses PV max
    const float ShieldArmor = 0.5f;          // ... ou dégâts reçus × 0,5 pendant la manche
    static readonly float[] TypeSynergy = { 0f, 0f, 0.05f, 0.10f, 0.15f, 0.20f };   // n cartes du même type : + PV et attaque
    static readonly float[] SetSynergy = { 0f, 0f, 0.04f, 0.08f, 0.12f, 0.15f };    // n cartes du même album : + PV et attaque (cumulé : +35 % au plus)
    public static float TypeBonus(int n) => TypeSynergy[Mathf.Clamp(n, 0, TypeSynergy.Length - 1)];
    public static float SetBonus(int n) => SetSynergy[Mathf.Clamp(n, 0, SetSynergy.Length - 1)];

    // ---------- Pouvoirs des Supernova (clé → nom, effet) ----------
    public static readonly Dictionary<string, string[]> Powers = new Dictionary<string, string[]>
    {
        { "star:sun",            new[] { "Explosion solaire", "Quand il est K.O., il explose et blesse toute l'équipe adverse." } },
        { "planet:earth",        new[] { "Berceau de la vie", "À la fin de chaque manche, soigne un peu toute son équipe." } },
        { "moon:moon",           new[] { "Marées", "Au début, ralentit toute l'équipe adverse." } },
        { "comet:halley",        new[] { "Retour", "La première fois qu'elle est K.O., elle revient avec la moitié de ses PV." } },
        { "constellation:uma",   new[] { "Boussole céleste", "Au début, + attaque et + vitesse pour toute son équipe." } },
        { "constellation:ori",   new[] { "Le Chasseur", "Vise toujours l'ennemi le plus fort et le frappe plus durement." } },
        { "messier:m31",         new[] { "Collision", "Ses coups touchent aussi la carte derrière sa cible." } },
        { "messier:m45",         new[] { "Sept Sœurs", "Frappe 7 fois au lieu de 3." } },
        { "caldwell:c63",        new[] { "Œil cosmique", "Soigne toute son équipe au lieu d'une seule carte." } },
        { "caldwell:c92",        new[] { "Renaissance", "Une fois par combat, ramène un allié K.O. avec un tiers de ses PV." } },
        { "ngc:292",             new[] { "Galaxie voisine", "Au début, + PV et + attaque pour toutes les galaxies de son équipe." } },
        { "ngc:3324",            new[] { "Pouponnière d'étoiles", "À la fin de chaque manche, + attaque pour toute son équipe." } },
        { "star:sirius",         new[] { "Éblouissante", "Au début, éblouit l'équipe adverse : - attaque pour toutes ses cartes." } },
        { "star:betelgeuse",     new[] { "Supernova imminente", "Plus elle est blessée, plus elle brûle fort (jusqu'à 2 fois plus de dégâts)." } },
        { "star:polaris",        new[] { "Étoile du Nord", "Au début, + vitesse pour toute son équipe, et + PV pour la carte de devant." } },
        { "explo:apollo-11",     new[] { "Un petit pas", "Sa première attaque fait 2 fois plus de dégâts." } },
        { "explo:iss",           new[] { "Équipage", "Au début, + PV pour toute son équipe, encore plus avec des astronautes." } },
        { "explo:hubble",        new[] { "Œil de l'espace", "Ses tirs ne ratent jamais et ignorent l'armure." } },
        { "astronaut:gagarin",   new[] { "Poyekhali !", "Au début, + vitesse et + attaque pour toute son équipe." } },
        { "astronaut:pesquet",   new[] { "Commandant de l'ISS", "Au début, + attaque pour toute son équipe, et + PV en plus si l'ISS est avec lui." } },
        { "astronaut:armstrong", new[] { "Premier pas", "Son bonus de Pilote compte double, et toute son équipe a + attaque." } },
        { "sky:total-solar-eclipse", new[] { "Nuit en plein jour", "Au début, - vitesse et - attaque pour toute l'équipe adverse." } },
        { "sky:aurora",          new[] { "Rideau de lumière", "Au début, + PV pour toute son équipe." } },
        { "sky:milky-way",       new[] { "Pluie d'étoiles", "Au début, + attaque pour toute son équipe." } },
        { "earth:blue-marble",   new[] { "Planète vivante", "Au début, + PV pour toute son équipe." } },
        { "earth:earthrise",     new[] { "Nouveau regard", "Au début, + vitesse et + attaque pour toute son équipe." } },
        { "earth:nile-night",    new[] { "Mille lumières", "Au début, - vitesse et - attaque pour toute l'équipe adverse." } },
        { "extreme:m87-shadow",  new[] { "Point de non-retour", "Au début, - vitesse et - attaque pour toute l'équipe adverse." } },
        { "extreme:cas-a",       new[] { "Onde de choc", "Au début, + attaque pour toute son équipe." } },
        { "extreme:cmb",         new[] { "Aube de l'Univers", "Au début, + PV pour toute son équipe." } },
    };

    // ---------- Combat ----------
    public static BattleResult Run(IList<TeamCard> player, IList<TeamCard> bot, int seed, float botPower = 1f,   // botPower : PV et attaque du bot (tour sans fin)
        BattleAction action = BattleAction.None, int actionRound = 0)   // tout ce qui précède actionRound est identique au combat sans pouvoir
    {
        var sim = new Sim(seed, botPower) { action = action, actionRound = actionRound };
        return sim.Run(player, bot);
    }

    class Sim
    {
        readonly System.Random rng;
        readonly BattleResult res = new BattleResult();
        readonly List<Fighter> all = new List<Fighter>();
        readonly bool[] reviveUsed = new bool[2];   // Renaissance (Nébuleuse de la Carène) : une fois par équipe

        readonly float botPower;
        public BattleAction action;
        public int actionRound;
        int round;

        public Sim(int seed, float botPower) { rng = new System.Random(seed); this.botPower = botPower; }

        float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        void Emit(BattleEventType t, int src, int dst, int amount = 0, string text = null) =>
            res.events.Add(new BattleEvent { type = t, source = src, target = dst, amount = amount, text = text });

        IEnumerable<Fighter> Team(int side) { foreach (var f in all) if (f.side == side) yield return f; }
        bool TeamAlive(int side) { foreach (var f in Team(side)) if (f.Alive) return true; return false; }
        Fighter Find(int side, string key) { foreach (var f in Team(side)) if (f.Alive && f.card.key == key) return f; return null; }

        Fighter Front(int side)
        {
            Fighter best = null;
            foreach (var f in Team(side)) if (f.Alive && (best == null || f.slot < best.slot)) best = f;
            return best;
        }

        public BattleResult Run(IList<TeamCard> player, IList<TeamCard> bot)
        {
            Add(player, 0);
            Add(bot, 1);
            res.fighters = all.ToArray();
            for (int side = 0; side < 2; side++) StartOfBattle(side);

            while (TeamAlive(0) && TeamAlive(1) && round < MaxRounds)
            {
                round++;
                Emit(BattleEventType.Round, -1, -1, round);
                if (round == actionRound)
                {
                    PlayerAction();
                    if (!TeamAlive(0) || !TeamAlive(1)) break;   // la météorite peut finir le combat
                }
                // Ordre : la plus rapide d'abord ; égalité tirée au sort
                var order = new List<Fighter>();
                foreach (var f in all) if (f.Alive) order.Add(f);
                var tie = new Dictionary<Fighter, double>();
                foreach (var f in order) tie[f] = rng.NextDouble();
                order.Sort((a, b) => a.spd != b.spd ? b.spd.CompareTo(a.spd) : tie[a].CompareTo(tie[b]));
                foreach (var f in order)
                {
                    if (!f.Alive) continue;
                    Act(f);
                    if (!TeamAlive(0) || !TeamAlive(1)) break;
                }
                for (int side = 0; side < 2; side++) EndOfRound(side);
            }

            res.rounds = round;
            if (TeamAlive(0) != TeamAlive(1)) res.winner = TeamAlive(0) ? 0 : 1;
            else res.winner = HpShare(0) >= HpShare(1) ? 0 : 1;   // fin des manches : le plus de PV restants
            Emit(BattleEventType.End, -1, -1, res.winner);
            return res;
        }

        void PlayerAction()
        {
            if (action == BattleAction.None) return;
            Emit(BattleEventType.Power, -1, -1, 0, Lang.T(action == BattleAction.Meteor ? "MÉTÉORE !" : action == BattleAction.Heal ? "SOIN !" : "BOUCLIER !"));
            if (action == BattleAction.Meteor)
                foreach (var f in new List<Fighter>(Team(1))) { if (f.Alive) Damage(null, f, Mathf.RoundToInt(f.maxHp * MeteorDamage)); }
            if (action == BattleAction.Heal)
                foreach (var f in Team(0)) if (f.Alive) Heal(f, f, Mathf.RoundToInt(f.maxHp * ActionHeal));
        }

        float HpShare(int side)
        {
            float hp = 0f, max = 0f;
            foreach (var f in Team(side)) { hp += f.hp; max += f.maxHp; }
            return max > 0f ? hp / max : 0f;
        }

        void Add(IList<TeamCard> team, int side)
        {
            for (int i = 0; i < team.Count && i < TeamSize; i++)
            {
                var s = BattleStats.For(team[i].card, team[i].prismatic, team[i].hyper);
                if (side == 1) { s.hp = Mathf.RoundToInt(s.hp * botPower); s.atk = Mathf.RoundToInt(s.atk * botPower); }
                all.Add(new Fighter
                {
                    index = side * TeamSize + i, side = side, slot = i, card = team[i].card, prismatic = team[i].prismatic, hyper = team[i].hyper,
                    role = s.role, maxHp = s.hp, hp = s.hp, atk = s.atk, spd = s.spd,
                });
            }
        }

        // ---------- Début du combat ----------
        void StartOfBattle(int side)
        {
            var team = new List<Fighter>(Team(side));
            if (team.Count == 0) return;

            // Synergies : même type, même album
            var byRole = new Dictionary<Role, List<Fighter>>();
            var bySet = new Dictionary<string, List<Fighter>>();
            foreach (var f in team)
            {
                if (!byRole.TryGetValue(f.role, out var l)) byRole[f.role] = l = new List<Fighter>();
                l.Add(f);
                if (!bySet.TryGetValue(f.card.set, out var s)) bySet[f.card.set] = s = new List<Fighter>();
                s.Add(f);
            }
            foreach (var kv in byRole)
                if (TypeSynergy[kv.Value.Count] > 0f)
                    Boost(kv.Value, TypeSynergy[kv.Value.Count], kv.Value.Count + " × " + BattleStats.RoleName(kv.Key).ToUpper());
            foreach (var kv in bySet)
                if (SetSynergy[kv.Value.Count] > 0f)
                    Boost(kv.Value, SetSynergy[kv.Value.Count], kv.Value.Count + " × " + CardDatabase.SetUpper(kv.Key));

            // Guides : + attaque pour toute l'équipe
            int guides = 0;
            foreach (var f in team) if (f.role == Role.Guide) guides++;
            if (guides > 0)
            {
                float g = Mathf.Min(GuideBuff * guides, GuideMax);
                foreach (var f in team) f.atk *= 1f + g;
                Emit(BattleEventType.Buff, team[0].index, -1, Mathf.RoundToInt(g * 100f), Lang.T("GUIDES : + ATTAQUE"));
            }

            // Pilotes : + attaque et vitesse pour les Tireurs (engins spatiaux)
            float pilots = 0f;
            foreach (var f in team) if (f.role == Role.Pilote) pilots += f.card.key == "astronaut:armstrong" ? f.P(2f, 3f) : 1f;
            if (pilots > 0f)
            {
                bool any = false;
                foreach (var f in team)
                    if (f.role == Role.Tireur) { f.atk *= 1f + PilotBuff * pilots; f.spd *= 1f + PilotBuff * pilots; any = true; }
                if (any) Emit(BattleEventType.Buff, team[0].index, -1, Mathf.RoundToInt(PilotBuff * pilots * 100f), Lang.T("PILOTES : ENGINS BOOSTÉS"));
            }

            // Pouvoirs de départ des Supernova
            Fighter p;
            if ((p = Find(side, "constellation:uma")) != null)
            {
                foreach (var f in team) { f.atk *= p.P(1.05f, 1.1f); f.spd *= p.P(1.1f, 1.2f); }
                Power(p);
            }
            if ((p = Find(side, "astronaut:gagarin")) != null)
            {
                foreach (var f in team) { f.spd *= p.P(1.3f, 1.5f); f.atk *= p.P(1.1f, 1.2f); }
                Power(p);
            }
            if ((p = Find(side, "explo:iss")) != null)
            {
                int astronauts = 0;
                foreach (var f in team) if (f.role == Role.Pilote) astronauts++;
                float k = p.P(1.05f, 1.1f) + p.P(0.1f, 0.15f) * astronauts;
                foreach (var f in team) { f.maxHp = Mathf.RoundToInt(f.maxHp * k); f.hp = f.maxHp; }
                Power(p);
            }
            if ((p = Find(side, "astronaut:pesquet")) != null)
            {
                bool iss = Find(side, "explo:iss") != null;
                foreach (var f in team)
                {
                    f.atk *= p.P(1.1f, 1.2f);
                    if (iss) { f.maxHp = Mathf.RoundToInt(f.maxHp * p.P(1.1f, 1.2f)); f.hp = f.maxHp; }
                }
                Power(p);
            }
            if ((p = Find(side, "astronaut:armstrong")) != null)
            {
                foreach (var f in team) f.atk *= p.P(1.1f, 1.2f);
                Power(p);
            }
            foreach (var key in new[] { "sky:total-solar-eclipse", "earth:nile-night", "extreme:m87-shadow" }) if ((p = Find(side, key)) != null)
            {
                foreach (var f in Team(1 - side)) { f.spd *= p.P(0.9f, 0.8f); f.atk *= p.P(0.93f, 0.87f); }
                Power(p);
            }
            foreach (var key in new[] { "sky:aurora", "earth:blue-marble", "extreme:cmb" }) if ((p = Find(side, key)) != null)
            {
                foreach (var f in team) { f.maxHp = Mathf.RoundToInt(f.maxHp * p.P(1.15f, 1.25f)); f.hp = f.maxHp; }
                Power(p);
            }
            if ((p = Find(side, "earth:earthrise")) != null)
            {
                foreach (var f in team) { f.spd *= p.P(1.1f, 1.2f); f.atk *= p.P(1.1f, 1.2f); }
                Power(p);
            }
            foreach (var key in new[] { "sky:milky-way", "extreme:cas-a" }) if ((p = Find(side, key)) != null)
            {
                foreach (var f in team) f.atk *= p.P(1.15f, 1.25f);
                Power(p);
            }
            if ((p = Find(side, "moon:moon")) != null)
            {
                foreach (var f in Team(1 - side)) f.spd *= p.P(0.8f, 0.65f);
                Power(p);
            }
            if ((p = Find(side, "star:sirius")) != null)   // Éblouissante : - attaque pour l'équipe adverse
            {
                foreach (var f in Team(1 - side)) f.atk *= p.P(0.92f, 0.85f);
                Power(p);
            }
            if ((p = Find(side, "star:polaris")) != null)   // Étoile du Nord : + vitesse pour l'équipe, + PV pour la carte de devant
            {
                foreach (var f in team) f.spd *= p.P(1.15f, 1.25f);
                var front = Front(side);
                front.maxHp = Mathf.RoundToInt(front.maxHp * p.P(1.25f, 1.5f)); front.hp = front.maxHp;
                Power(p);
            }
            if ((p = Find(side, "ngc:292")) != null)   // Galaxie voisine : les galaxies de l'équipe (elle comprise)
            {
                foreach (var f in team)
                    if (f.card.family.StartsWith("Galax")) { f.maxHp = Mathf.RoundToInt(f.maxHp * p.P(1.15f, 1.25f)); f.hp = f.maxHp; f.atk *= p.P(1.15f, 1.25f); }
                Power(p);
            }
        }

        void Boost(List<Fighter> fs, float k, string text)
        {
            foreach (var f in fs)
            {
                f.maxHp = Mathf.RoundToInt(f.maxHp * (1f + k)); f.hp = f.maxHp;
                f.atk *= 1f + k;
            }
            Emit(BattleEventType.Buff, fs[0].index, -1, Mathf.RoundToInt(k * 100f), text);
        }

        void Power(Fighter f) => Emit(BattleEventType.Power, f.index, -1, 0, Lang.T(Powers[f.card.key][0]));

        // ---------- Fin de manche ----------
        void EndOfRound(int side)
        {
            var cliffs = Find(side, "ngc:3324");   // Pouponnière d'étoiles : + attaque à chaque manche
            if (cliffs != null) { foreach (var f in Team(side)) if (f.Alive) f.atk *= cliffs.P(1.06f, 1.1f); Power(cliffs); }
            var earth = Find(side, "planet:earth");
            if (earth == null) return;
            bool any = false;
            foreach (var f in Team(side))
                if (f.Alive && f.hp < f.maxHp) { if (!any) Power(earth); any = true; Heal(earth, f, Mathf.Max(1, Mathf.RoundToInt(f.maxHp * earth.P(0.04f, 0.08f)))); }
        }

        // ---------- Tour d'une carte ----------
        void Act(Fighter f)
        {
            int foe = 1 - f.side;
            switch (f.role)
            {
                case Role.Pouponniere:
                    if (f.card.key == "caldwell:c63")   // Œil cosmique : soigne toute l'équipe
                    {
                        bool healed = false;
                        foreach (var a in Team(f.side))
                            if (a.Alive && a.hp < a.maxHp) { if (!healed) Power(f); healed = true; Heal(f, a, Mathf.RoundToInt(f.atk * HealPower * f.P(1f, 1.5f))); }
                        if (healed) return;
                    }
                    else
                    {
                        Fighter hurt = null;   // l'allié blessé le plus devant
                        foreach (var a in Team(f.side)) if (a.Alive && a.hp < a.maxHp && (hurt == null || a.slot < hurt.slot)) hurt = a;
                        if (hurt != null) { Heal(f, hurt, Mathf.RoundToInt(f.atk * HealPower)); return; }
                    }
                    Attack(f, Front(foe), 1f);   // personne à soigner : attaque
                    break;

                case Role.Essaim:
                    bool pleiades = f.card.key == "messier:m45";
                    int hits = pleiades ? 7 : SwarmHits;
                    if (pleiades) Power(f);
                    for (int i = 0; i < hits && TeamAlive(foe); i++) Attack(f, Front(foe), pleiades ? f.P(0.25f, 0.4f) : SwarmHit);
                    break;

                case Role.Brasier:   // frappe la carte de devant et brûle un peu toutes les autres
                    var first = Front(foe);
                    var others = new List<Fighter>();
                    foreach (var e in Team(foe)) if (e.Alive && e != first) others.Add(e);
                    Attack(f, first, 1f);
                    foreach (var e in others) if (e.Alive) Attack(f, e, BlazeSplash);
                    break;

                case Role.Tireur:
                    Fighter weak = null;   // l'ennemi qui a le moins de PV
                    foreach (var e in Team(foe)) if (e.Alive && (weak == null || e.hp < weak.hp)) weak = e;
                    Attack(f, weak, 1f);
                    break;

                default:
                    if (f.card.key == "constellation:ori")   // Le Chasseur : l'ennemi le plus fort, +40 %
                    {
                        Fighter strong = null;
                        foreach (var e in Team(foe)) if (e.Alive && (strong == null || e.atk > strong.atk)) strong = e;
                        Power(f);
                        Attack(f, strong, f.P(1.4f, 1.8f));
                        break;
                    }
                    var target = Front(foe);
                    Attack(f, target, 1f);
                    if (f.card.key == "messier:m31")   // Collision : touche aussi la carte derrière
                    {
                        Fighter behind = null;
                        foreach (var e in Team(foe)) if (e.Alive && e != target && (behind == null || e.slot < behind.slot)) behind = e;
                        if (behind != null) Attack(f, behind, f.P(0.35f, 0.7f));
                    }
                    break;
            }
        }

        void Attack(Fighter src, Fighter dst, float mult)
        {
            if (dst == null || !dst.Alive) return;
            if (src.card.key == "explo:apollo-11" && !src.usedFirstStrike) { src.usedFirstStrike = true; mult *= src.P(2f, 3f); Power(src); }
            if (src.card.key == "star:betelgeuse" && src.hp < src.maxHp)   // Supernova imminente : plus elle est blessée, plus elle frappe fort
            {
                float hurt = 1f - (float)src.hp / src.maxHp;
                mult *= 1f + hurt * src.P(1f, 1.6f);
                if (!src.usedFlare && hurt >= 0.5f) { src.usedFlare = true; Power(src); }   // annoncé une fois, à mi-vie
            }
            bool sure = src.card.key == "explo:hubble";   // ne rate jamais, ignore l'armure
            Emit(BattleEventType.Attack, src.index, dst.index);
            if (!sure && dst.role == Role.Eclair && rng.NextDouble() < DodgeChance) { Emit(BattleEventType.Dodge, src.index, dst.index); return; }
            if (sure) mult *= src.P(1f, 1.25f);   // Hubble Hyper : tirs encore plus précis
            float dmg = src.atk * mult * Rand(0.9f, 1.1f);
            if (!sure && dst.role == Role.Gardien) dmg *= GuardArmor;
            Damage(src, dst, Mathf.Max(1, Mathf.RoundToInt(dmg)));
        }

        void Damage(Fighter src, Fighter dst, int dmg)
        {
            if (action == BattleAction.Shield && round == actionRound && dst.side == 0) dmg = Mathf.Max(1, Mathf.RoundToInt(dmg * ShieldArmor));
            dmg = Mathf.Min(dmg, dst.hp);
            dst.hp -= dmg;
            Emit(BattleEventType.Hit, src != null ? src.index : -1, dst.index, dmg);
            if (dst.hp <= 0) KnockOut(dst);
        }

        void Heal(Fighter src, Fighter dst, int amount)
        {
            amount = Mathf.Min(amount, dst.maxHp - dst.hp);
            if (amount <= 0) return;
            dst.hp += amount;
            Emit(BattleEventType.Heal, src.index, dst.index, amount);
        }

        void KnockOut(Fighter f)
        {
            Emit(BattleEventType.KO, -1, f.index);
            if (f.card.key == "comet:halley" && !f.usedRevive)   // Retour : revient une fois
            {
                f.usedRevive = true;
                Power(f);
                Revive(f, f.P(0.5f, 1f));
                return;
            }
            if (f.card.key == "star:sun")   // Explosion solaire
            {
                Power(f);
                int boom = Mathf.RoundToInt(f.atk * f.P(3.5f, 7f));
                foreach (var e in new List<Fighter>(Team(1 - f.side))) if (e.Alive) Damage(f, e, boom);
            }
            var carina = Find(f.side, "caldwell:c92");   // Renaissance : une fois par combat
            if (carina != null && !reviveUsed[f.side])
            {
                reviveUsed[f.side] = true;
                Power(carina);
                Revive(f, carina.P(1f / 3f, 2f / 3f));
            }
        }

        void Revive(Fighter f, float share)
        {
            f.hp = Mathf.Max(1, Mathf.RoundToInt(f.maxHp * share));
            Emit(BattleEventType.Revive, -1, f.index, f.hp);
        }
    }
}
