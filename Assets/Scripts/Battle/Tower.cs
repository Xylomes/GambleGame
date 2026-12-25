using System.Collections.Generic;
using UnityEngine;

// Tour sans fin : un étage après l'autre, de plus en plus dur, sans dernier étage.
// On garde son étage d'une partie à l'autre ; chaque étage ne donne sa récompense qu'une fois.
// Tous les chiffres d'équilibrage de la tour sont ici.
public static class Tower
{
    public const int Zone = -1;             // « zone » de la tour pour TeamScreen et BattleScreen
    public const int BossEvery = 10;
    const int PackEvery = 5;
    const int StartPoints = 4;              // points du 1er étage (voir BattleBots), +1 tous les 3 étages
    const int MaxPoints = 20;               // 5 Supernova
    const int PowerFrom = 40;               // après cet étage, les ennemis gagnent des PV et de l'attaque...
    const float PowerPerFloor = 0.01f;      // ... +1 % par étage

    const float BossPower = 1.05f;
    // À raretés égales, certains albums sont plus forts : corrigé ici (ordre des albums), pour ne pas bloquer sur un étage plus dur que les suivants
    static readonly float[] AlbumPower = { 1f, 1f, 0.94f, 1.18f, 1.17f, 1.04f, 0.88f, 0.98f, 0.95f, 0.95f, 0.95f };

    public static int Record => Save.Data.towerBest;
    public static int Next => Record + 1;
    public static bool IsBoss(int floor) => floor % BossEvery == 0;
    public static int Points(int floor) => Mathf.Min(MaxPoints, StartPoints + floor / 3);
    public static float Growth(int floor) => 1f + PowerPerFloor * Mathf.Max(0, floor - PowerFrom);
    public static float Power(int floor)
    {
        int album = Album(floor);
        return Growth(floor) * (IsBoss(floor) ? BossPower : 1f) * (album < AlbumPower.Length ? AlbumPower[album] : 1f);
    }

    // Les albums se suivent d'un étage à l'autre, avec Shift crans de plus tous les 10 étages : sinon, avec 10 albums, tous les boss viendraient du même
    public static int Album(int floor) => (floor - 1 + (floor - 1) / BossEvery * Shift) % SkyMap.ZoneCount;
    // Le plus petit décalage qui fait passer tous les albums chez les boss, quel que soit leur nombre (10 albums : 1, 11 albums : 0)
    static int Shift { get { int s = 0; while (Gcd(BossEvery + s, SkyMap.ZoneCount) > 1) s++; return s; } }
    static int Gcd(int a, int b) => b == 0 ? a : Gcd(b, a % b);
    public static List<TeamCard> TeamFor(int floor) =>
        BattleBots.Build(Album(floor), Points(floor), IsBoss(floor), 1000 + floor);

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
