using System;
using System.Collections.Generic;

// Missions du jour (3 par jour) et cadeau de connexion (7 jours, le 7e = booster rare).
// Tout change à minuit, heure du téléphone. Enregistré dans SaveData (day, streak, missions...).
public static class Daily
{
    public const int MissionCount = 3, StreakDays = 7;
    public const int MissionDust = 100, MissionPacks = 1;   // récompense de chaque mission
    const int GiftDustPerDay = 50;                          // jour 1 : 50, jour 2 : 100... jour 7 : booster rare

    // Type d'une mission (enregistré) ; KindBase + k = obtenir des cartes du type k (CardDatabase.Kinds)
    const int OpenPacks = 0, WinBattles = 1, GetStellar = 2, KindBase = 100;

    static int Today => (int)(DateTime.Now.Date.Ticks / TimeSpan.TicksPerDay);

    // Série après un changement de jour : +1 si on était là la veille, sinon on repart à 1
    public static int NextStreak(int day, int today, int streak) => today == day + 1 ? streak % StreakDays + 1 : 1;

    // Horloge reculée d'un jour (voyage vers l'ouest) : on ne change rien
    public static bool IsNewDay(int day, int today) => today > day || today < day - 1;

    // Prépare la journée si on a changé de jour (appelé à chaque image par l'accueil)
    public static void Check()
    {
        var d = Save.Data;
        int today = Today;
        if (SkyMap.InProgress)   // mission de combat tirée avant la fermeture : impossible à finir, on la remplace
        {
            int fight = Array.IndexOf(d.missions, WinBattles);
            if (fight >= 0 && !d.missionTaken[fight] && !CanTake(fight)) { d.missions[fight] = GetStellar; d.missionProgress[fight] = 0; }
        }
        for (int i = 0; i < d.missions.Length; i++)   // mission du jour sur un type qui n'a plus de carte (astronautes)
            if (d.missions[i] >= KindBase && !d.missionTaken[i] && !CanTake(i) && !HasKind(d.missions[i] - KindBase)) { d.missions[i] = KindBase + RandomKind(); d.missionProgress[i] = 0; }
        if (!IsNewDay(d.day, today)) return;
        d.streak = NextStreak(d.day, today, d.streak);
        d.day = today;
        d.giftTaken = false;
        d.quizDone = d.quizGood = 0;
        d.missions = new[]
        {
            OpenPacks,
            SkyMap.Unlocked && UnityEngine.Random.value < 0.7f ? WinBattles : GetStellar,
            KindBase + RandomKind(),
        };
        d.missionProgress = new int[MissionCount];
        d.missionTaken = new bool[MissionCount];
        Save.Write();
    }

    static bool HasKind(int kind) => CardDatabase.All.Exists(c => c.kind == kind);

    // Un type qui a des cartes (le 7, astronautes, n'en a plus)
    static int RandomKind()
    {
        int k;
        do k = UnityEngine.Random.Range(1, CardDatabase.Kinds.Length); while (!HasKind(k));
        return k;
    }

    // ---------- Progression (l'appelant enregistre la sauvegarde) ----------

    public static void OnBattleWon() { Check(); Add(WinBattles, 1); }

    public static void OnPackOpened(List<Pull> pulls)
    {
        Check();
        Add(OpenPacks, 1);
        foreach (var p in pulls)
        {
            if (p.card.rarity >= Rarity.Stellaire) Add(GetStellar, 1);
            Add(KindBase + p.card.kind, 1);
        }
    }

    static void Add(int type, int n)
    {
        var d = Save.Data;
        for (int i = 0; i < MissionCount; i++)
            if (d.missions[i] == type) d.missionProgress[i] = Math.Min(Goal(i), d.missionProgress[i] + n);
    }

    // ---------- Affichage ----------

    public static int Goal(int i)
    {
        int type = Save.Data.missions[i];
        return type == OpenPacks ? 5 : 2;
    }

    public static string Name(int i)
    {
        int type = Save.Data.missions[i];
        if (type == OpenPacks) return Lang.F("Ouvre {0} boosters", Goal(i));
        if (type == WinBattles) return Lang.F("Gagne {0} combats", Goal(i));
        if (type == GetStellar) return Lang.F("Obtiens {0} cartes Stellaire ou mieux", Goal(i));
        return Lang.F("Obtiens {0} cartes : {1}", Goal(i), CardDatabase.SetTitle(CardDatabase.Kinds[type - KindBase]));
    }

    public static string GiftText => Save.Data.streak == StreakDays ? Lang.T("1 booster rare") : Lang.F("+{0} poussière d'étoile", GiftDustPerDay * Save.Data.streak);

    // ---------- Récompenses ----------

    public static bool CanTake(int i) => !Save.Data.missionTaken[i] && Save.Data.missionProgress[i] >= Goal(i);

    // Nombre de récompenses qui attendent (missions finies + cadeau du jour)
    public static int Waiting
    {
        get
        {
            int n = Save.Data.giftTaken ? 0 : 1;
            for (int i = 0; i < MissionCount; i++) if (CanTake(i)) n++;
            return n;
        }
    }

    public static bool TakeMission(int i)
    {
        if (!CanTake(i)) return false;
        var d = Save.Data;
        d.missionTaken[i] = true;
        d.dust += MissionDust;
        d.packs += MissionPacks;   // peut dépasser la réserve de 10 : c'est un cadeau
        Save.Write();
        Stats.Log("recompense", ("type", "mission"));
        return true;
    }

    public static bool TakeGift()
    {
        var d = Save.Data;
        if (d.giftTaken) return false;
        d.giftTaken = true;
        if (d.streak == StreakDays) d.specialPacks.Add(Booster.SpecialRare);
        else d.dust += GiftDustPerDay * d.streak;
        Save.Write();
        Stats.Log("recompense", ("type", "cadeau_du_jour"));
        return true;
    }
}
