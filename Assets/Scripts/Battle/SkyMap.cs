using System.Collections.Generic;
using UnityEngine;

// Ce qu'on gagne en battant un niveau
public struct BattleReward
{
    public bool firstClear;      // 1er passage de ce niveau
    public int dust;             // poussière d'étoile
    public int packs;            // boosters normaux
    public List<string> specialPacks;   // boosters spéciaux (voir Booster.Special*)
    public string title;         // titre gagné (boss), sinon null
}

// La carte du ciel (progression contre les bots) : une zone par album (dans l'ordre des albums),
// 10 niveaux par zone, le 10e est un boss (une Supernova de l'album).
// On débloque les niveaux un par un, et la zone suivante en battant le boss.
// Progression enregistrée dans SaveData.zones (par nom d'album : ajouter des albums ne décale rien).
public static class SkyMap
{
    public const int LevelsPerZone = 10;
    public const int CardsToUnlock = 50;   // cartes différentes à posséder pour pouvoir jouer au combat (demande de l'utilisateur)
    public static bool Unlocked => Save.UniqueOwned >= CardsToUnlock;
    static readonly int[] PackLevels = { 3, 6, 9 };   // 1er passage : un booster normal

    // Titres gagnés en battant le boss d'une zone (sinon « Champion : <album> »)
    static readonly Dictionary<string, string> Titles = new Dictionary<string, string>
    {
        { "SYSTÈME SOLAIRE", "Gardien du Système solaire" },
        { "CONSTELLATIONS", "Maître des constellations" },
        { "ÉTOILES CÉLÈBRES", "Navigateur des étoiles" },
        { "CIEL PROFOND", "Explorateur du ciel profond" },
        { "CALDWELL", "Chasseur du ciel austral" },
        { "NGC", "Cartographe des galaxies" },
        { "EXPLORATION", "Commandant de mission" },
        { "ASTRONAUTES", "Légende de l'espace" },
    };

    public static int ZoneCount => CardDatabase.Sets.Count;
    public static string ZoneSet(int zone) => CardDatabase.Sets[zone];
    public static string Title(int zone) => Titles.TryGetValue(ZoneSet(zone), out var t) ? t : "Champion : " + ZoneSet(zone);

    // Boss de la zone : une Supernova de l'album (toujours la même), sinon la carte la plus rare
    public static CardDef Boss(int zone)
    {
        var album = CardDatabase.InSet(ZoneSet(zone));
        var novas = album.FindAll(c => c.rarity == Rarity.Supernova);
        if (novas.Count == 0) { novas = new List<CardDef>(album); novas.Sort((a, b) => b.rarity.CompareTo(a.rarity)); novas = novas.GetRange(0, 1); }
        return novas[(int)(BattleStats.StableHash(ZoneSet(zone)) % (uint)novas.Count)];
    }

    // ---------- Progression ----------

    // Nombre de niveaux battus dans la zone (0 à 10)
    public static int Cleared(int zone)
    {
        var z = Find(ZoneSet(zone));
        return z != null ? z.cleared : 0;
    }

    // Cleared(zone) > 0 : une zone déjà commencée reste ouverte si un nouvel album est inséré avant elle
    public static bool ZoneUnlocked(int zone) => zone == 0 || Cleared(zone - 1) >= LevelsPerZone || Cleared(zone) > 0;
    public static bool LevelUnlocked(int zone, int level) => ZoneUnlocked(zone) && level <= Cleared(zone) + 1;

    static ZoneProgress Find(string set)
    {
        foreach (var z in Save.Data.zones) if (z.set == set) return z;
        return null;
    }

    // À appeler quand le joueur gagne un niveau : enregistre la progression, donne et renvoie les récompenses
    public static BattleReward Win(int zone, int level)
    {
        var d = Save.Data;
        string set = ZoneSet(zone);
        var z = Find(set);
        if (z == null) { z = new ZoneProgress { set = set }; d.zones.Add(z); }

        int difficulty = zone * LevelsPerZone + level;   // 1 à 60
        var r = new BattleReward { firstClear = level > z.cleared, specialPacks = new List<string>() };
        r.dust = 10 + 2 * difficulty;
        if (r.firstClear)
        {
            r.dust *= 3;
            z.cleared = Mathf.Max(z.cleared, level);
            if (System.Array.IndexOf(PackLevels, level) >= 0) r.packs = 1;
            if (level == LevelsPerZone)
            {
                r.title = Title(zone);
                if (!d.titles.Contains(r.title)) d.titles.Add(r.title);
                r.specialPacks.Add(Booster.SpecialAlbum(set));
                r.specialPacks.Add(Booster.SpecialRare);
            }
        }

        d.dust += r.dust;
        d.packs += r.packs;   // peut dépasser la réserve de 10 : ce sont des cadeaux
        d.specialPacks.AddRange(r.specialPacks);
        d.battlesWon++;
        Daily.OnBattleWon();
        Save.Write();
        return r;
    }

    public static void Lose()
    {
        Save.Data.battlesLost++;
        Save.Write();
    }
}
