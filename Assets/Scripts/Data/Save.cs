using System;
using UnityEngine;

[Serializable]
public class SaveData
{
    // Les trois tableaux vont ensemble : keys[i] est l'identifiant stable de la carte (ex. "planet:mars").
    // Pendant la partie, counts[id] et prismCounts[id] suivent l'ordre de CardDatabase.All ;
    // au chargement, on les remet dans cet ordre grâce aux clés (ajouter des cartes ne décale donc rien).
    public string[] keys = new string[0];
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
    // v2 (10/12/2026) : cartes réelles + identifiants stables. L'ancienne sauvegarde v1 (cartes inventées) est ignorée.
    const string Key = "cielprofond_save_v2";
    public const int MaxPacks = 10;
    public static readonly TimeSpan PackInterval = TimeSpan.FromMinutes(10);

    static SaveData data;
    public static SaveData Data { get { if (data == null) Load(); return data; } }

    public static void Load()
    {
        string json = PlayerPrefs.GetString(Key, "");
        data = string.IsNullOrEmpty(json) ? new SaveData() : JsonUtility.FromJson<SaveData>(json);

        // Remet les exemplaires dans l'ordre actuel des cartes, grâce aux clés
        int n = CardDatabase.Count;
        var counts = new int[n];
        var prism = new int[n];
        var keys = data.keys ?? new string[0];
        for (int i = 0; i < keys.Length; i++)
        {
            var card = CardDatabase.ByKey(keys[i]);
            if (card == null) continue; // carte qui n'existe plus : ignorée
            if (data.counts != null && i < data.counts.Length) counts[card.id] = data.counts[i];
            if (data.prismCounts != null && i < data.prismCounts.Length) prism[card.id] = data.prismCounts[i];
        }
        data.counts = counts;
        data.prismCounts = prism;
        data.keys = CurrentKeys();
        UpdatePackTimer();
    }

    static string[] CurrentKeys()
    {
        var k = new string[CardDatabase.Count];
        for (int i = 0; i < k.Length; i++) k[i] = CardDatabase.All[i].key;
        return k;
    }

    public static void Write()
    {
        Data.keys = CurrentKeys();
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
