using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Un lieu de Conquête : certaines cartes y gagnent des points de force
public class ConquestPlace
{
    public string name, hint, photo;   // photo = clé de la carte dont on montre la photo
    public int bonus = 3;
    public int[] kinds = { };          // types de cartes qui y gagnent le bonus (CardDatabase.Kinds) ; vide = cartes Poussière et Lunaire
    public bool Likes(CardDef c) => kinds.Length > 0 ? System.Array.IndexOf(kinds, c.kind) >= 0 : c.rarity <= Rarity.Lunaire;
}

// Pouvoir d'une carte, selon son type : même numéro que CardDatabase.Kinds
public enum ConquestPower { None, Gravity, Orbit, Expansion, Cradle, Cluster, Probe, Mission, Guide, Light, Flash, Horizon, Hunger }

// Règle spéciale d'un boss de la carte du ciel (voir ConquestFoes.RuleOf). Elle vaut pour les deux camps, sauf Nursery, Fog et Oracle, qui aident le boss.
public enum ConquestRule { None, Double, Night, Nova, Collision, Nursery, Fog, Oracle, Weightless, Storm, Spin, Hole }

// Une carte pendant une partie de Conquête
public class ConquestCard
{
    public TeamCard card;
    public int side;
    public int place = -1;   // -1 = dans la main ou dans la pioche
    public int turn;         // tour où elle a été posée
    public int extra;        // points gagnés en route (Mission, Berceau, Sonde, Orbite)
    public int movedTurn;    // dernier tour où elle a changé de lieu (Orbite)
    public bool exploded, free;   // free : petite carte offerte au boss (Pouponnière)
    public int Cost => free ? 0 : (int)card.card.rarity + 1;
    public int Power => Base + extra;
    public int Base => Conquest.RarityPower[(int)card.card.rarity] + (card.hyper ? 2 : card.prismatic ? 1 : 0);
    public ConquestPower Kind => (ConquestPower)card.card.kind;
}

public enum ConquestMove { Play, Orbit, Explode }

// Ce que fait un camp pendant son tour ; garde de quoi l'annuler
public class ConquestAction
{
    public ConquestMove type;
    public ConquestCard card;
    public int place;
    public int from, index, paid, gained;
    public bool discounted;
}

// Règles de Conquête (essai de refonte du combat, 23/12/2026) : 3 lieux, 5 tours, les deux camps posent leurs cartes en même temps.
// À la fin, celui qui a la plus grande force sur le plus de lieux gagne (égalité : la plus grande force totale).
// Chaque type de carte a un pouvoir (24/12/2026), et chaque camp peut faire exploser une de ses cartes, une fois par partie.
// L'ordinateur choisit tout son tour d'avance (Plan), sans voir celui du joueur ; ses actions sont faites ensuite, une par une (Do).
// Camp 0 = le joueur, camp 1 = l'adversaire. Aucun affichage ici : voir ConquestScreen.
public class Conquest
{
    public const int Turns = 5, Places = 3, MaxPerPlace = 3, StartHand = 4;
    public static readonly int[] RarityPower = { 2, 3, 5, 7, 10 };
    static readonly int[] DeckByRarity = { 2, 3, 2, 2, 1 };   // 10 cartes : assez de cartes pas chères pour les premiers tours
    public const int DeckSize = 10;

    // Noms et textes des pouvoirs, dans l'ordre de ConquestPower (en français : à traduire à l'affichage)
    // Réglés par simulation (menu Supernova TCG > Équilibre du nouveau combat) : à 3, déplacer ses comètes à chaque tour gagnerait 82 % des parties
    public const int MissionBonus = 3, OrbitBonus = 2, CradleDiscount = 1, CradleBonus = 2, ProbeBonus = 1, FlashBonus = 4, HungerBonus = 2, HungerCards = 2;
    public static readonly string[] PowerNames = { "", "Gravité", "Orbite", "Expansion", "Berceau", "Groupe", "Sonde", "Mission", "Guide", "Lumière", "Éphémère", "Horizon", "Appétit" };
    public static readonly string[] PowerTexts =
    {
        "", "-1 à chaque carte adverse ici", "Peut changer de lieu à chaque tour : +2 par voyage", "+1 à chaque tour", "Ta prochaine carte coûte 1 de moins et gagne +2", "+1 par autre carte à toi ici",
        "+1 aux cartes de ta main, et 1 carte de plus", "+3 si tu perds ici quand tu la poses", "+1 sur les 2 autres lieux", "+1 à tes autres cartes ici", "+4 au tour où tu la poses, puis 1 de moins à chaque tour",
        "+1 par autre lieu où tu as une carte", "+2 si l'adversaire a au moins 2 cartes ici",
    };

    // Règles des boss, dans l'ordre de ConquestRule
    public const int EventTurn = 3;   // Supernova, Collision et Trou noir : à la fin de ce tour
    public static readonly string[] RuleNames = { "", "Terrain connu", "Nuit noire", "Supernova", "Collision", "Pouponnière", "Brouillard", "Il voit tout", "Apesanteur", "Tempête solaire", "La Terre tourne", "Trou noir" };
    public static readonly string[] RuleTexts =
    {
        "", "Les bonus des lieux sont doublés.", "Un seul lieu est visible au début, puis un de plus à chaque tour.", "À la fin du tour 3, le lieu du milieu explose avec ses cartes.",
        "Au tour 4, les cartes du haut et du bas échangent leur place.", "Le boss reçoit une petite carte gratuite à chaque tour.", "Les cartes du boss restent cachées jusqu'au dernier tour.",
        "Le boss voit tes cartes avant de poser les siennes.", "Toutes les cartes peuvent changer de lieu, une fois par tour.",
        "Au dernier tour, les bonus des lieux s'éteignent.", "À chaque tour, les lieux descendent d'un cran. Celui du bas remonte en haut.", "À la fin du tour 3, un trou noir avale la carte la plus forte de chaque camp.",
    };

    public static readonly ConquestPlace[] AllPlaces =
    {
        new ConquestPlace { name = "Mars", hint = SkyMap.PublicBuild ? "Engins spatiaux" : "Engins et astronautes", photo = "planet:mars", kinds = SkyMap.PublicBuild ? new[] { 6 } : new[] { 6, 7 } },
        new ConquestPlace { name = "Système solaire", hint = "Planètes, lunes, astéroïdes et comètes", photo = "planet:saturn", kinds = new[] { 1, 2 } },
        new ConquestPlace { name = "Amas de la Vierge", hint = "Galaxies", photo = "messier:m87", kinds = new[] { 3 } },
        new ConquestPlace { name = "Nuage d'Orion", hint = "Nébuleuses et étoiles", photo = "messier:m42", kinds = new[] { 4, 9 } },
        new ConquestPlace { name = "Halo galactique", hint = "Amas d'étoiles", photo = "messier:m13", kinds = new[] { 5 } },
        new ConquestPlace { name = "Ciel étoilé", hint = "Constellations et étoiles", photo = "messier:m45", kinds = new[] { 8, 9 } },
        new ConquestPlace { name = "Disque de poussière", hint = "Cartes Poussière et Lunaire", photo = "star:fomalhaut", bonus = 2 },
        new ConquestPlace { name = "Nuit polaire", hint = "Phénomènes", photo = "sky:aurora", kinds = new[] { 10 } },
        new ConquestPlace { name = "Planète bleue", hint = "Paysages", photo = "earth:blue-marble", kinds = new[] { 11 } },
        new ConquestPlace { name = "Bord du trou noir", hint = "Extrêmes", photo = "extreme:m87-shadow", kinds = new[] { 12 } },
    };

    public readonly ConquestPlace[] places = new ConquestPlace[Places];
    public readonly List<ConquestCard>[] hand = { new List<ConquestCard>(), new List<ConquestCard>() };
    readonly List<ConquestCard>[] deck = new List<ConquestCard>[2];
    readonly List<ConquestCard>[,] board = new List<ConquestCard>[2, Places];
    public readonly int[] energy = new int[2];
    public readonly bool[] cheaper = new bool[2], usedExplosion = new bool[2];   // Berceau : la prochaine carte coûte moins cher
    readonly List<ConquestAction>[] log = { new List<ConquestAction>(), new List<ConquestAction>() };   // actions du tour en cours
    public int turn;
    public bool over;
    public readonly ConquestRule rule;
    readonly List<CardDef> gifts;   // Pouponnière : cartes Poussière à offrir au boss
    readonly System.Random rng;

    // first : lieu imposé dans la 1re colonne (le tuto parle de Mars) ; foeBoost : +1 point sur autant de cartes de l'adversaire (ConquestFoes)
    public Conquest(List<TeamCard> player, List<TeamCard> enemy, int seed, ConquestPlace first = null, int foeBoost = 0, ConquestRule rule = ConquestRule.None)
    {
        rng = new System.Random(seed);
        this.rule = rule;
        if (rule == ConquestRule.Nursery)
        {
            gifts = CardDatabase.InSet(enemy[0].card.set).FindAll(c => c.rarity == Rarity.Poussiere && !enemy.Exists(t => t.card == c));
            Shuffle(gifts, rng);
        }
        var pool = new List<ConquestPlace>(AllPlaces);
        for (int p = 0; p < Places; p++) { int i = rng.Next(pool.Count); places[p] = pool[i]; pool.RemoveAt(i); }
        if (first != null) { int i = System.Array.IndexOf(places, first); if (i > 0) places[i] = places[0]; places[0] = first; }
        for (int s = 0; s < 2; s++)
        {
            for (int p = 0; p < Places; p++) board[s, p] = new List<ConquestCard>();
            int side = s;
            deck[s] = (s == 0 ? player : enemy).ConvertAll(t => new ConquestCard { card = t, side = side });
            Shuffle(deck[s], rng);
            for (int i = 0; i < foeBoost && s == 1; i++) deck[s][i % deck[s].Count].extra++;
            // Toujours une carte jouable au 1er tour
            int cheap = deck[s].FindIndex(c => c.Cost <= EnergyAt(1));
            if (cheap >= StartHand) (deck[s][0], deck[s][cheap]) = (deck[s][cheap], deck[s][0]);
            for (int i = 0; i < StartHand; i++) Draw(s);
            hand[s].Sort((a, b) => a.Cost - b.Cost);   // la 1re carte est toujours jouable au 1er tour : le tuto la fait toucher
        }
        turn = 1;
        energy[0] = energy[1] = EnergyAt(1);
        Gift();
    }

    void Gift()
    {
        if (rule == ConquestRule.Nursery) hand[1].Add(new ConquestCard { card = new TeamCard(gifts[turn - 1]), side = 1, free = true });
    }

    public static int EnergyAt(int turn) => turn + 1;

    static void Shuffle<T>(List<T> l, System.Random rng) { for (int i = l.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (l[i], l[j]) = (l[j], l[i]); } }

    void Draw(int side)
    {
        if (deck[side].Count == 0) return;
        hand[side].Add(deck[side][0]);
        deck[side].RemoveAt(0);
    }

    public List<ConquestCard> Cards(int side, int place) => board[side, place];
    public bool Visible(int place) => rule != ConquestRule.Night || turn > place;   // Nuit noire : le bonus d'un lieu ne compte (et ne se voit) que quand il apparaît
    bool planning;   // Tempête solaire et La Terre tourne : l'ordinateur choisit en pensant déjà au dernier tour
    ConquestPlace PlaceAt(int place) => places[planning && rule == ConquestRule.Spin ? (place + (Places - 1) * (Turns - turn)) % Places : place];
    public int BonusAt(int place) => !Visible(place) || rule == ConquestRule.Storm && (planning || turn >= Turns) ? 0 : PlaceAt(place).bonus * (rule == ConquestRule.Double ? 2 : 1);
    public int Bonus(ConquestCard c, int place) => PlaceAt(place).Likes(c.card.card) ? BonusAt(place) : 0;
    // Brouillard : le joueur ne voit pas les cartes du boss avant le dernier tour
    public bool Foggy => rule == ConquestRule.Fog && turn < Turns;
    public bool Hidden(ConquestCard c) => Foggy && c.side == 1;

    int FlashLeft(ConquestCard c) => Mathf.Max(0, FlashBonus - (turn - c.turn));

    // Points d'une carte posée. hide = cartes qu'on ne compte pas (celles que ce camp ne peut pas encore voir)
    public int Points(ConquestCard c, System.Predicate<ConquestCard> hide = null)
    {
        int n = c.Power + Bonus(c, c.place);
        if (c.Kind == ConquestPower.Expansion) n += turn - c.turn;
        if (c.Kind == ConquestPower.Flash) n += FlashLeft(c);
        if (c.Kind == ConquestPower.Horizon)
            for (int p = 0; p < Places; p++) if (p != c.place) foreach (var o in board[c.side, p]) if (hide == null || !hide(o)) { n++; break; }
        foreach (var o in board[c.side, c.place])
        {
            if (o == c || hide != null && hide(o)) continue;
            if (c.Kind == ConquestPower.Cluster) n++;
            if (o.Kind == ConquestPower.Light) n++;
        }
        int foes = 0;
        foreach (var o in board[1 - c.side, c.place])
        {
            if (hide != null && hide(o)) continue;
            if (o.Kind == ConquestPower.Gravity) n--;
            foes++;
        }
        if (c.Kind == ConquestPower.Hunger && foes >= HungerCards) n += HungerBonus;
        return Mathf.Max(0, n) * (c.exploded ? 2 : 1);
    }

    public int Total(int side, int place, System.Predicate<ConquestCard> hide = null)
    {
        int n = 0;
        for (int p = 0; p < Places; p++)
            foreach (var c in board[side, p])
            {
                if (hide != null && hide(c)) continue;
                if (p == place) n += Points(c, hide);
                else if (c.Kind == ConquestPower.Guide) n++;
            }
        return n;
    }

    // Carte posée la plus forte d'un camp : celle que le Trou noir avale (à égalité, la première posée en partant du haut)
    public ConquestCard Strongest(int side, System.Predicate<ConquestCard> hide = null)
    {
        ConquestCard best = null; int most = -1;
        for (int p = 0; p < Places; p++)
            foreach (var c in board[side, p])
                if ((hide == null || !hide(c)) && Points(c, hide) > most) { most = Points(c, hide); best = c; }
        return best;
    }

    // Cartes posées ce tour-ci par l'autre camp : on joue sans les voir
    System.Predicate<ConquestCard> HiddenFrom(int side) => c => c.side != side && c.turn == turn && (rule != ConquestRule.Oracle || side == 0);

    // ---------- Actions d'un camp ----------

    public int CostOf(ConquestCard c) => Mathf.Max(0, c.Cost - (cheaper[c.side] ? CradleDiscount : 0));
    bool Open(int side, int place) => board[side, place].Count < MaxPerPlace && !board[side, place].Exists(c => c.exploded);
    public bool CanPlay(ConquestCard c, int place) => !over && c.place < 0 && hand[c.side].Contains(c) && CostOf(c) <= energy[c.side] && Open(c.side, place);
    public bool CanOrbit(ConquestCard c) => !over && (c.Kind == ConquestPower.Orbit || rule == ConquestRule.Weightless) && c.place >= 0 && c.turn < turn && c.movedTurn < turn && !c.exploded;
    public bool CanGo(ConquestCard c, int place) => c.place < 0 ? CanPlay(c, place) : CanOrbit(c) && c.place != place && Open(c.side, place);
    public bool CanExplode(ConquestCard c) => !over && c.place >= 0 && !usedExplosion[c.side];

    static int TripBonus(ConquestCard c) => c.Kind == ConquestPower.Orbit ? OrbitBonus : 0;   // Apesanteur : les autres cartes voyagent sans rien gagner

    // Pose la carte, ou la change de lieu si elle est déjà posée (Orbite)
    public bool Go(ConquestCard c, int place) => Do(new ConquestAction { type = c.place < 0 ? ConquestMove.Play : ConquestMove.Orbit, card = c, place = place });
    public bool Explode(ConquestCard c) => Do(new ConquestAction { type = ConquestMove.Explode, card = c, place = c.place });

    public bool Do(ConquestAction a)
    {
        var c = a.card;
        int s = c.side;
        if (a.type == ConquestMove.Explode ? !CanExplode(c) : (a.type == ConquestMove.Play) != (c.place < 0) || !CanGo(c, a.place)) return false;
        switch (a.type)
        {
            case ConquestMove.Play:
                a.index = hand[s].IndexOf(c); a.paid = CostOf(c); a.discounted = cheaper[s];
                var hide = HiddenFrom(s);
                a.gained = (c.Kind == ConquestPower.Mission && Total(s, a.place, hide) < Total(1 - s, a.place, hide) ? MissionBonus : 0) + (cheaper[s] ? CradleBonus : 0);
                c.extra += a.gained;
                energy[s] -= a.paid;
                cheaper[s] = c.Kind == ConquestPower.Cradle;
                hand[s].RemoveAt(a.index);
                if (c.Kind == ConquestPower.Probe) foreach (var h in hand[s]) h.extra += ProbeBonus;
                c.place = a.place; c.turn = turn;
                board[s, a.place].Add(c);
                break;
            case ConquestMove.Orbit:
                a.from = c.place; a.index = board[s, c.place].IndexOf(c);
                board[s, c.place].RemoveAt(a.index);
                a.gained = c.movedTurn;
                c.place = a.place; c.movedTurn = turn; c.extra += TripBonus(c);
                board[s, a.place].Add(c);
                break;
            default:
                a.place = c.place; c.exploded = usedExplosion[s] = true;
                break;
        }
        log[s].Add(a);
        return true;
    }

    void Undo(int s)
    {
        var a = log[s][log[s].Count - 1];
        var c = a.card;
        log[s].RemoveAt(log[s].Count - 1);
        switch (a.type)
        {
            case ConquestMove.Play:
                board[s, c.place].Remove(c);
                c.place = -1; c.extra -= a.gained;
                if (c.Kind == ConquestPower.Probe) foreach (var h in hand[s]) h.extra -= ProbeBonus;
                hand[s].Insert(a.index, c);
                energy[s] += a.paid; cheaper[s] = a.discounted;
                break;
            case ConquestMove.Orbit:
                board[s, c.place].Remove(c);
                c.place = a.from; c.movedTurn = a.gained; c.extra -= TripBonus(c);
                board[s, a.from].Insert(a.index, c);
                break;
            default:
                c.exploded = usedExplosion[s] = false;
                break;
        }
    }

    public bool CanTakeBack(ConquestCard c) => !over && log[c.side].Exists(a => a.card == c);

    // Annule la dernière action de cette carte pendant ce tour. Les suivantes sont refaites sans elle : une carte payée moins cher grâce à elle peut revenir en main.
    public bool TakeBack(ConquestCard c)
    {
        var l = log[c.side];
        int i = l.FindLastIndex(a => a.card == c);
        if (over || i < 0) return false;
        var later = l.GetRange(i + 1, l.Count - i - 1);
        while (l.Count > i) Undo(c.side);
        foreach (var a in later) Do(a);
        return true;
    }

    // Ce que la carte changerait aux deux scores de ce lieu, tels que le joueur les voit, si on la posait là
    public void Preview(ConquestCard c, int place, out int mine, out int foe)
    {
        mine = -Total(c.side, place, Hidden); foe = -Total(1 - c.side, place, Hidden);
        bool done = Go(c, place);
        mine += Total(c.side, place, Hidden); foe += Total(1 - c.side, place, Hidden);
        if (done) Undo(c.side);
    }

    // ---------- L'ordinateur ----------

    // Choisit tout le tour d'un camp sans rien changer à la partie : à faire ensuite avec Do, dans l'ordre
    public List<ConquestAction> Plan(int side)
    {
        while (true)
        {
            ConquestAction best = null;
            double now = Judge(side), bestGain = 0.05;
            void Try(ConquestAction a, double price)
            {
                if (!Do(a)) return;
                double gain = Judge(side) - now - price + rng.NextDouble() * 0.6;
                Undo(side);
                if (gain > bestGain) { bestGain = gain; best = a; }
            }
            foreach (var c in hand[side].ToArray()) for (int p = 0; p < Places; p++) Try(new ConquestAction { card = c, place = p }, 0);
            for (int from = 0; from < Places; from++)
                foreach (var c in board[side, from].ToArray())
                {
                    for (int p = 0; p < Places; p++) Try(new ConquestAction { type = ConquestMove.Orbit, card = c, place = p }, c.Kind == ConquestPower.Orbit ? -3 : 0);   // l'ordinateur aime voyager : ses points restent
                    if (turn >= 3) Try(new ConquestAction { type = ConquestMove.Explode, card = c, place = from }, 1 + (Turns - turn) * 3);   // plutôt vers la fin
                }
            if (best == null) break;
            Do(best);
        }
        var plan = new List<ConquestAction>(log[side]);
        while (log[side].Count > 0) Undo(side);
        return plan;
    }

    // Note de la partie pour un camp : être devant compte beaucoup, l'être de loin presque pas
    double Judge(int side)
    {
        var unseen = HiddenFrom(side);
        bool nova = rule == ConquestRule.Nova && turn <= EventTurn, swap = rule == ConquestRule.Collision && turn <= EventTurn;
        bool hole = rule == ConquestRule.Hole && turn <= EventTurn;   // Trou noir : la plus forte carte de chaque camp va disparaître
        ConquestCard lost = hole ? Strongest(side) : null, foeLost = hole ? Strongest(1 - side, unseen) : null;
        System.Predicate<ConquestCard> hide = c => unseen(c) || side == 0 && Hidden(c) || nova && c.place == 1 || hole && (c == lost || c == foeLost);   // Supernova : ce qui est au milieu va disparaître
        planning = true;
        if (swap) Collide();   // Collision : on juge la partie comme elle sera après l'échange
        double n = 0;
        for (int p = 0; p < Places; p++)
        {
            double lead = Total(side, p, hide) - Total(1 - side, p, hide);
            n += 10 * System.Math.Tanh(lead / 6) + 0.15 * lead;
            foreach (var c in board[side, p])
                if (!hide(c)) n += c.Kind == ConquestPower.Expansion ? 0.6 * (Turns - turn) : c.Kind == ConquestPower.Flash ? -0.6 * Mathf.Min(FlashLeft(c), Turns - turn) : 0;
        }
        if (swap) Collide();
        planning = false;
        if (turn < Turns)
            foreach (var a in log[side])
                if (a.type == ConquestMove.Play) n += a.card.Kind == ConquestPower.Probe ? 1 + 0.5 * hand[side].Count : a.card.Kind == ConquestPower.Cradle ? 1 : 0;
        return n;
    }

    // Les cartes du haut et du bas échangent leur place (le refaire remet tout comme avant)
    void Collide()
    {
        for (int s = 0; s < 2; s++)
        {
            (board[s, 0], board[s, 2]) = (board[s, 2], board[s, 0]);
            for (int p = 0; p < Places; p += 2) foreach (var c in board[s, p]) c.place = p;
        }
    }

    public void EndTurn()
    {
        if (over) return;
        bool last = turn >= Turns;
        if (turn == EventTurn && rule == ConquestRule.Collision) Collide();
        if (turn == EventTurn && rule == ConquestRule.Nova) for (int s = 0; s < 2; s++) board[s, 1].Clear();
        if (turn == EventTurn && rule == ConquestRule.Hole)
        {
            ConquestCard a = Strongest(0), b = Strongest(1);   // choisies ensemble : avaler l'une peut changer les points de l'autre
            if (a != null) board[0, a.place].Remove(a);
            if (b != null) board[1, b.place].Remove(b);
        }
        for (int s = 0; s < 2 && !last; s++)
        {
            Draw(s);
            foreach (var a in log[s]) if (a.type == ConquestMove.Play && a.card.Kind == ConquestPower.Probe) Draw(s);
        }
        log[0].Clear(); log[1].Clear();
        if (last) { over = true; return; }
        if (rule == ConquestRule.Spin) (places[0], places[1], places[2]) = (places[2], places[0], places[1]);   // ce qui était en haut passe au milieu
        turn++;
        energy[0] = energy[1] = EnergyAt(turn);
        Gift();
    }

    public int PlacesWon(int side)
    {
        int n = 0;
        for (int p = 0; p < Places; p++) if (Total(side, p) > Total(1 - side, p)) n++;
        return n;
    }

    // 1 = le joueur gagne, -1 = il perd, 0 = égalité parfaite
    public int Result()
    {
        int d = PlacesWon(0) - PlacesWon(1);
        if (d == 0) for (int p = 0; p < Places; p++) d += Total(0, p) - Total(1, p);
        return System.Math.Sign(d);
    }

    // 10 cartes au hasard parmi celles-ci, avec un peu de chaque rareté (complété avec ce qu'il y a s'il en manque)
    // best : prend d'abord les versions Hyper et prismatiques (paquet conseillé au joueur)
    public static List<TeamCard> RandomDeck(List<TeamCard> from, System.Random rng, bool best = false)
    {
        var pool = new List<TeamCard>(from);
        Shuffle(pool, rng);
        if (best) pool = pool.OrderByDescending(t => t.hyper ? 2 : t.prismatic ? 1 : 0).ToList();
        var d = new List<TeamCard>();
        for (int r = 0; r < DeckByRarity.Length; r++)
            for (int n = 0; n < DeckByRarity[r]; n++)
            {
                int i = pool.FindIndex(t => (int)t.card.rarity == r);
                if (i < 0) break;
                d.Add(pool[i]); pool.RemoveAt(i);
            }
        while (d.Count < DeckSize && pool.Count > 0) { d.Add(pool[0]); pool.RemoveAt(0); }
        return d;
    }
}
