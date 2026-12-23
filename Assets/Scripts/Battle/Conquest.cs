using System.Collections.Generic;
using UnityEngine;

// Un lieu de Conquête : certaines cartes y gagnent des points de force
public class ConquestPlace
{
    public string name, hint, photo;   // photo = clé de la carte dont on montre la photo
    public int bonus = 3;
    public System.Func<CardDef, bool> likes;
}

// Une carte pendant une partie de Conquête
public class ConquestCard
{
    public TeamCard card;
    public int place = -1;   // -1 = dans la main ou dans la pioche
    public int turn;         // tour où elle a été posée
    public int Cost => (int)card.card.rarity + 1;
    public int Power => Conquest.RarityPower[(int)card.card.rarity] + (card.hyper ? 2 : card.prismatic ? 1 : 0);
}

// Règles de Conquête (essai de refonte du combat, 23/12/2026) : 3 lieux, 5 tours, les deux camps posent leurs cartes en même temps.
// À la fin, celui qui a la plus grande force sur le plus de lieux gagne (égalité : la plus grande force totale).
// Camp 0 = le joueur, camp 1 = l'adversaire. Aucun affichage ici : voir ConquestScreen.
public class Conquest
{
    public const int Turns = 5, Places = 3, MaxPerPlace = 3, StartHand = 4;
    public static readonly int[] RarityPower = { 2, 3, 5, 7, 10 };
    static readonly int[] DeckByRarity = { 2, 3, 2, 2, 1 };   // 10 cartes : assez de cartes pas chères pour les premiers tours
    public const int DeckSize = 10;

    static bool Kind(CardDef c, params int[] kinds) => System.Array.IndexOf(kinds, c.kind) >= 0;   // voir CardDatabase.Kinds
    public static readonly ConquestPlace[] AllPlaces =
    {
        new ConquestPlace { name = "Mars", hint = "Engins et astronautes", photo = "planet:mars", likes = c => Kind(c, 6, 7) },
        new ConquestPlace { name = "Système solaire", hint = "Planètes, lunes, astéroïdes et comètes", photo = "planet:saturn", likes = c => Kind(c, 1, 2) },
        new ConquestPlace { name = "Amas de la Vierge", hint = "Galaxies", photo = "messier:m87", likes = c => Kind(c, 3) },
        new ConquestPlace { name = "Nuage d'Orion", hint = "Nébuleuses et étoiles", photo = "messier:m42", likes = c => Kind(c, 4, 9) },
        new ConquestPlace { name = "Halo galactique", hint = "Amas d'étoiles", photo = "messier:m13", likes = c => Kind(c, 5) },
        new ConquestPlace { name = "Ciel étoilé", hint = "Constellations et étoiles", photo = "messier:m45", likes = c => Kind(c, 8, 9) },
        new ConquestPlace { name = "Disque de poussière", hint = "Cartes Poussière et Lunaire", photo = "star:fomalhaut", bonus = 2, likes = c => c.rarity <= Rarity.Lunaire },
    };

    public readonly ConquestPlace[] places = new ConquestPlace[Places];
    public readonly List<ConquestCard>[] hand = { new List<ConquestCard>(), new List<ConquestCard>() };
    readonly List<ConquestCard>[] deck = new List<ConquestCard>[2];
    readonly List<ConquestCard>[,] board = new List<ConquestCard>[2, Places];
    public readonly int[] energy = new int[2];
    public int turn;
    public bool over;
    readonly System.Random rng;

    public Conquest(List<TeamCard> player, List<TeamCard> enemy, int seed)
    {
        rng = new System.Random(seed);
        var pool = new List<ConquestPlace>(AllPlaces);
        for (int p = 0; p < Places; p++) { int i = rng.Next(pool.Count); places[p] = pool[i]; pool.RemoveAt(i); }
        for (int s = 0; s < 2; s++)
        {
            for (int p = 0; p < Places; p++) board[s, p] = new List<ConquestCard>();
            deck[s] = (s == 0 ? player : enemy).ConvertAll(t => new ConquestCard { card = t });
            Shuffle(deck[s], rng);
            // Toujours une carte jouable au 1er tour
            int cheap = deck[s].FindIndex(c => c.Cost <= EnergyAt(1));
            if (cheap >= StartHand) (deck[s][0], deck[s][cheap]) = (deck[s][cheap], deck[s][0]);
            for (int i = 0; i < StartHand; i++) Draw(s);
            hand[s].Sort((a, b) => a.Cost - b.Cost);   // la 1re carte est toujours jouable au 1er tour : le tuto la fait toucher
        }
        turn = 1;
        energy[0] = energy[1] = EnergyAt(1);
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
    public int PowerAt(ConquestCard c, int place) => c.Power + (places[place].likes(c.card.card) ? places[place].bonus : 0);

    // Force d'un camp sur un lieu ; beforeTurn : sans les cartes posées ce tour-ci (ce que l'autre camp peut voir)
    public int Total(int side, int place, bool beforeTurn = false)
    {
        int n = 0;
        foreach (var c in board[side, place]) if (!beforeTurn || c.turn < turn) n += PowerAt(c, place);
        return n;
    }

    public bool CanPlay(int side, ConquestCard c, int place) => !over && hand[side].Contains(c) && c.Cost <= energy[side] && board[side, place].Count < MaxPerPlace;

    public bool Play(int side, ConquestCard c, int place)
    {
        if (!CanPlay(side, c, place)) return false;
        energy[side] -= c.Cost;
        hand[side].Remove(c);
        c.place = place; c.turn = turn;
        board[side, place].Add(c);
        return true;
    }

    // Reprend la dernière carte posée ce tour-ci sur ce lieu
    public bool TakeBack(int side, int place)
    {
        var l = board[side, place];
        if (over || l.Count == 0 || l[l.Count - 1].turn != turn) return false;
        var c = l[l.Count - 1];
        l.RemoveAt(l.Count - 1);
        c.place = -1;
        energy[side] += c.Cost;
        hand[side].Add(c);
        return true;
    }

    // L'ordinateur joue pour un camp, sans regarder ce que l'autre pose ce tour-ci. Renvoie les cartes posées.
    public List<ConquestCard> BotTurn(int side)
    {
        var played = new List<ConquestCard>();
        while (true)
        {
            ConquestCard best = null; int bestPlace = 0; double bestScore = double.MinValue;
            foreach (var c in hand[side])
                for (int p = 0; p < Places; p++)
                {
                    if (!CanPlay(side, c, p)) continue;
                    int v = PowerAt(c, p), lead = Total(side, p) - Total(1 - side, p, true);
                    double score = v + (lead <= 0 && lead + v > 0 ? 5 : 0) - (lead > 9 ? 6 : 0) + rng.NextDouble();   // prendre la tête vaut plus ; inutile d'en rajouter où il gagne déjà
                    if (score > bestScore) { bestScore = score; best = c; bestPlace = p; }
                }
            if (best == null) return played;
            Play(side, best, bestPlace);
            played.Add(best);
        }
    }

    public void EndTurn()
    {
        if (over) return;
        if (turn >= Turns) { over = true; return; }
        turn++;
        for (int s = 0; s < 2; s++) { energy[s] = EnergyAt(turn); Draw(s); }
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
    public static List<TeamCard> RandomDeck(List<TeamCard> from, System.Random rng)
    {
        var pool = new List<TeamCard>(from);
        Shuffle(pool, rng);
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
