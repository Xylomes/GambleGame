using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

// Progression du combat dans une zone de la carte du ciel (repérée par le nom de l'album)
[Serializable]
public class ZoneProgress
{
    public string set;
    public int cleared;   // niveaux battus (0 à SkyMap.LevelsPerZone)
}

[Serializable]
public class SaveData
{
    // Les trois tableaux vont ensemble : keys[i] est l'identifiant stable de la carte (ex. "planet:mars").
    // Pendant la partie, counts[id] et prismCounts[id] suivent l'ordre de CardDatabase.All ;
    // au chargement, on les remet dans cet ordre grâce aux clés (ajouter des cartes ne décale donc rien).
    // Après les cartes du jeu : celles que cette version ne connaît pas (ex. les astronautes, retirés le 25/12/2026), gardées telles quelles.
    public string[] keys = new string[0];
    public int[] counts = new int[0];       // exemplaires normaux de chaque carte
    public int[] prismCounts = new int[0];  // exemplaires prismatiques
    public int[] hyperCounts = new int[0];  // exemplaires Hyper Supernova (ajouté le 15/12/2026)
    public long[] gotAt = new long[0];      // date (ticks UTC) du dernier exemplaire obtenu ; 0 = inconnue (ajouté le 18/12/2026)
    public int dust;                        // poussière d'étoile (monnaie)
    public int packs = 3;                   // boosters disponibles
    public long nextPackTime;               // date (ticks UTC) du prochain booster gratuit
    public int pity;                        // boosters d'affilée sans Nébuleuse ou mieux
    public int packsOpened;
    // Combat (ajouté le 15/12/2026 ; absent des anciennes sauvegardes → listes vides)
    public List<ZoneProgress> zones = new List<ZoneProgress>();
    public List<string> titles = new List<string>();          // titres gagnés contre les boss
    public List<string> specialPacks = new List<string>();    // boosters spéciaux en réserve (Booster.SpecialAlbum / SpecialRare)
    public int battlesWon, battlesLost;
    public List<string> deck = new List<string>();            // paquet de Conquête (clés de 10 cartes, voir DeckScreen ; 23/12/2026)
    // Cadeaux d'album, album favori et missions du jour (ajoutés le 23/12/2026)
    public List<ZoneProgress> albumTiers = new List<ZoneProgress>();   // cleared = paliers récupérés (AlbumRewards)
    public string boosterSet = "";          // album favori des boosters normaux ("" = tous)
    public int day, streak;                 // dernier jour joué, jour de la série (1 à 7) : voir Daily
    public bool giftTaken;
    public int[] missions = new int[0], missionProgress = new int[0];
    public bool[] missionTaken = new bool[0];
    public List<string> showcase = new List<string>();   // vitrine de l'accueil (clés des cartes)
    public int quizDone, quizGood;          // quiz du jour : questions répondues, bonnes réponses (remis à 0 par Daily)
    public string eventTaken = "";          // dernier événement du ciel récupéré (année:carte, voir SkyEvents)
    public int towerBest;                   // dernier étage battu de la tour sans fin (23/12/2026)
    public int tutorial = -1;               // étape du tuto (voir Tutorial) ; -1 = partie d'avant le tuto
    public int tutorialVersion;             // numérotation des étapes (Tutorial.Version) ; absent = 0
}

// Sauvegarde locale (PlayerPrefs) + recharge des boosters gratuits
public static class Save
{
    // v2 (10/12/2026) : cartes réelles + identifiants stables. L'ancienne sauvegarde v1 (cartes inventées) est ignorée.
    public const string Key = "cielprofond_save_v2";
    const string BackupKey = Key + "_secours";   // copie de la dernière partie bien lue, si la principale est abîmée
    const string UndoKey = Key + "_avant";       // partie d'avant un /reset ou une récupération par code (commande /annuler)
    public const int MaxPacks = 10;
    public static readonly TimeSpan PackInterval = TimeSpan.FromMinutes(10);

    static SaveData data;
    public static SaveData Data { get { if (data == null) Load(); return data; } }

    public static void Load()
    {
        string json = PlayerPrefs.GetString(Key, "");
        data = new SaveData();
        if (json != "")
        {
            var read = Parse(json);
            if (read != null) PlayerPrefs.SetString(BackupKey, json);
            data = read ?? Parse(PlayerPrefs.GetString(BackupKey, "")) ?? data;
        }
        if (data.zones == null) data.zones = new List<ZoneProgress>();
        if (data.titles == null) data.titles = new List<string>();
        if (data.specialPacks == null) data.specialPacks = new List<string>();
        data.specialPacks = data.specialPacks.ConvertAll(Booster.Known);
        if (data.albumTiers == null) data.albumTiers = new List<ZoneProgress>();

        // Remet les exemplaires dans l'ordre actuel des cartes, grâce aux clés
        var keys = data.keys ?? new string[0];
        var unknown = Array.FindAll(keys, k => CardDatabase.ByKey(k) == null);
        int n = CardDatabase.Count + unknown.Length, extra = CardDatabase.Count;
        var counts = new int[n];
        var prism = new int[n];
        var hyper = new int[n];
        var got = new long[n];
        for (int i = 0; i < keys.Length; i++)
        {
            var card = CardDatabase.ByKey(keys[i]);
            int id = card != null ? card.id : extra++;
            if (data.counts != null && i < data.counts.Length) counts[id] = data.counts[i];
            if (data.prismCounts != null && i < data.prismCounts.Length) prism[id] = data.prismCounts[i];
            if (data.hyperCounts != null && i < data.hyperCounts.Length) hyper[id] = data.hyperCounts[i];
            if (data.gotAt != null && i < data.gotAt.Length) got[id] = data.gotAt[i];
        }
        data.counts = counts;
        data.prismCounts = prism;
        data.hyperCounts = hyper;
        data.gotAt = got;
        data.keys = CurrentKeys(unknown);
        if (data.tutorialVersion < Tutorial.Version)
        {
            data.tutorial = Tutorial.Renumber(data.tutorial, data);
            data.tutorialVersion = Tutorial.Version;
        }
        if (data.tutorial < 0) data.tutorial = Tutorial.FirstStep(data);
        UpdatePackTimer();
    }

    static SaveData Parse(string json)
    {
        try { return JsonUtility.FromJson<SaveData>(json); }   // null si le texte est vide
        catch (ArgumentException) { Debug.LogWarning("Sauvegarde illisible"); return null; }
    }

    static string[] CurrentKeys(string[] unknown)
    {
        var k = new string[CardDatabase.Count + unknown.Length];
        for (int i = 0; i < CardDatabase.Count; i++) k[i] = CardDatabase.All[i].key;
        unknown.CopyTo(k, CardDatabase.Count);
        return k;
    }

    public static void Write()
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
        PlayerPrefs.Save();
    }

    public static void ResetAll() => Replace("");

    // Met une autre partie à la place (texte vide = partie neuve) ; l'actuelle est gardée pour /annuler
    public static void Replace(string json)
    {
        Write();
        PlayerPrefs.SetString(UndoKey, PlayerPrefs.GetString(Key));
        PlayerPrefs.DeleteKey(BackupKey);
        PlayerPrefs.SetString(Key, json);
        Load();
        Write();
    }

    public static bool Undo()
    {
        string old = PlayerPrefs.GetString(UndoKey, "");
        if (old == "") return false;
        Replace(old);
        return true;
    }

    // ---------- Code de sauvegarde (Réglages) : toute la partie dans un texte à garder ailleurs que sur le téléphone ----------

    const string CodePrefix = "SUPERNOVA1:";

    public static string ToCode()
    {
        Write();
        using (var mem = new MemoryStream())
        {
            using (var zip = new GZipStream(mem, System.IO.Compression.CompressionLevel.Optimal))
            {
                var bytes = Encoding.UTF8.GetBytes(PlayerPrefs.GetString(Key));
                zip.Write(bytes, 0, bytes.Length);
            }
            return CodePrefix + Convert.ToBase64String(mem.ToArray());
        }
    }

    // La partie contenue dans un code (null si le texte n'en contient pas, ou s'il est incomplet) ; ne change rien
    public static string FromCode(string text, out SaveData found)
    {
        found = null;
        int at = (text ?? "").IndexOf(CodePrefix, StringComparison.Ordinal);
        if (at < 0) return null;
        try
        {
            // Convert ignore les espaces et retours à la ligne ajoutés par une messagerie
            using (var zip = new GZipStream(new MemoryStream(Convert.FromBase64String(text.Substring(at + CodePrefix.Length))), CompressionMode.Decompress))
            using (var reader = new StreamReader(zip, Encoding.UTF8))
            {
                string json = reader.ReadToEnd();
                found = Parse(json);
                if (found == null || found.keys == null || found.keys.Length == 0) { found = null; return null; }
                return json;
            }
        }
        catch (Exception e) when (e is FormatException || e is IOException || e is InvalidDataException) { return null; }
    }

    // Cartes différentes d'une partie lue dans un code (ses tableaux suivent ses propres clés)
    // (sans les cartes cachées, qui ne sont plus dans le jeu : les astronautes)
    public static int CountCards(SaveData d)
    {
        int n = 0;
        for (int i = 0; i < d.keys.Length; i++) if (CardDatabase.ByKey(d.keys[i]) != null && At(d.counts, i) + At(d.prismCounts, i) + At(d.hyperCounts, i) > 0) n++;
        return n;
    }

    static int At(int[] a, int i) => a != null && i < a.Length ? a[i] : 0;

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

    public static int Owned(int id) => Data.counts[id] + Data.prismCounts[id] + Data.hyperCounts[id];
    // Retient le moment où on vient d'obtenir un exemplaire (tri « RÉCENTES » de la collection).
    // order : rang dans le booster, pour que la dernière carte révélée soit la plus récente.
    public static void MarkGot(int id, int order = 0) => Data.gotAt[id] = DateTime.UtcNow.Ticks + order;

    public const int MasterCount = 5;    // exemplaires pour le cadre doré (décoratif : la force de la carte ne change pas)
    public static bool Mastered(int id) => Owned(id) >= MasterCount;
    public const int ShowcaseSize = 6;

    public static bool OwnsHyper(int id) => Data.hyperCounts[id] > 0;
    public static bool OwnsNormal(int id) => Data.counts[id] + Data.prismCounts[id] > 0;   // normale ou prismatique, sans compter la Hyper

    // Nombre de cartes différentes possédées en version Hyper (0 = l'album HYPER est encore secret)
    public static int UniqueHyper
    {
        get { int k = 0; for (int i = 0; i < CardDatabase.Count; i++) if (OwnsHyper(i)) k++; return k; }
    }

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
        MarkGot(c.id);
        Write();
        Stats.Log("carte_fabriquee", ("rarete", c.rarity.ToString()));
        return true;
    }
}
