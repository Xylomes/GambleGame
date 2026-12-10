using System;
using UnityEngine;

[Serializable]
public class SaveData
{
    public int[] counts = new int[0];       // exemplaires normaux de chaque carte
    public int[] prismCounts = new int[0];  // exemplaires prismatiques
    public int dust;                        // poussière d'étoile (monnaie)
    public int packs = 3;                   // boosters disponibles
    public long nextPackTime;               // date (ticks UTC) du prochain booster gratuit
    public int pity;                        // boosters d'affilée sans Nébuleuse ou mieux
    public int packsOpened;
}

// Sauvegarde locale (PlayerPrefs) + recharge des boosters gratuits
public static class Save
{
    const string Key = "cielprofond_save_v1";
    public const int MaxPacks = 10;
    public static readonly TimeSpan PackInterval = TimeSpan.FromMinutes(10);

    static SaveData data;
    public static SaveData Data { get { if (data == null) Load(); return data; } }

    public static void Load()
    {
        string json = PlayerPrefs.GetString(Key, "");
        data = string.IsNullOrEmpty(json) ? new SaveData() : JsonUtility.FromJson<SaveData>(json);
        int n = CardDatabase.Count;
        if (data.counts == null) data.counts = new int[0];
        if (data.prismCounts == null) data.prismCounts = new int[0];
        if (data.counts.Length != n) Array.Resize(ref data.counts, n);
        if (data.prismCounts.Length != n) Array.Resize(ref data.prismCounts, n);
        UpdatePackTimer();
    }

    public static void Write()
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
        PlayerPrefs.Save();
    }

    public static void ResetAll()
    {
        PlayerPrefs.DeleteKey(Key);
        data = null;
        Load();
    }

    // Donne les boosters gratuits accumulés depuis la dernière fois
    public static void UpdatePackTimer()
    {
        long now = DateTime.UtcNow.Ticks;
        bool changed = false;
        if (data.packs >= MaxPacks)
        {
            if (data.nextPackTime != 0) { data.nextPackTime = 0; changed = true; }
        }
        else
        {
            if (data.nextPackTime == 0) { data.nextPackTime = now + PackInterval.Ticks; changed = true; }
            while (data.packs < MaxPacks && now >= data.nextPackTime)
            {
                data.packs++;
                data.nextPackTime += PackInterval.Ticks;
                changed = true;
            }
            if (data.packs >= MaxPacks) data.nextPackTime = 0;
        }
        if (changed) Write();
    }

    public static TimeSpan TimeToNextPack =>
        Data.nextPackTime == 0 ? TimeSpan.Zero : TimeSpan.FromTicks(Math.Max(0, Data.nextPackTime - DateTime.UtcNow.Ticks));

    public static int Owned(int id) => Data.counts[id] + Data.prismCounts[id];

    public static int UniqueOwned
    {
        get { int k = 0; for (int i = 0; i < CardDatabase.Count; i++) if (Owned(i) > 0) k++; return k; }
    }

    public static int UniqueOwnedOfRarity(Rarity r)
    {
        int k = 0;
        foreach (var c in CardDatabase.All) if (c.rarity == r && Owned(c.id) > 0) k++;
        return k;
    }

    public static bool Craft(CardDef c)
    {
        int cost = RarityInfo.CraftCost[(int)c.rarity];
        if (Data.dust < cost) return false;
        Data.dust -= cost;
        Data.counts[c.id]++;
        Write();
        return true;
    }
}
