using System.Collections.Generic;
using UnityEngine;

// Tour sans fin : un étage après l'autre, de plus en plus dur, sans dernier étage.
// On garde son étage d'une partie à l'autre ; chaque étage ne donne sa récompense qu'une fois.
// Force des adversaires : ConquestFoes.Force.
public static class Tower
{
    public const int Zone = -1;             // « zone » de la tour pour DeckScreen et ConquestScreen
    public const int BossEvery = 10;
    const int PackEvery = 5;
    public static int Record => Save.Data.towerBest;
    public static int Next => Record + 1;
    public static bool IsBoss(int floor) => floor % BossEvery == 0;

    // Les albums se suivent d'un étage à l'autre, avec Shift crans de plus tous les 10 étages : sinon, avec 10 albums, tous les boss viendraient du même
    public static int Album(int floor) => (floor - 1 + (floor - 1) / BossEvery * Shift) % SkyMap.ZoneCount;
    // Le plus petit décalage qui fait passer tous les albums chez les boss, quel que soit leur nombre (10 albums : 1, 11 albums : 0)
    static int Shift { get { int s = 0; while (Gcd(BossEvery + s, SkyMap.ZoneCount) > 1) s++; return s; } }
    static int Gcd(int a, int b) => b == 0 ? a : Gcd(b, a % b);

    public static BattleReward Reward(int floor)
    {
        var r = new BattleReward { dust = 40 + 4 * floor, specialPacks = new List<string>() };
        if (IsBoss(floor)) r.specialPacks.Add(Booster.SpecialRare);
        else if (floor % PackEvery == 0) r.packs = 1;
        return r;
    }

    public static BattleReward Win(int floor)
    {
        var r = Reward(floor);
        Save.Data.towerBest = Mathf.Max(Record, floor);
        SkyMap.Give(r);
        return r;
    }
}
