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
    // APK pour un ami (demande de l'utilisateur, 23/12/2026) : pas de cheat mode, et Conquête à la place de l'ancien combat.
    // VERSION_AMI est ajouté seulement pendant la fabrication de cette APK (voir Docs/Architecture.md) : le jeu normal ne change pas.
#if VERSION_AMI
    public static readonly bool FriendBuild = true;
#else
    public static readonly bool FriendBuild = false;
#endif
    // Version publique (24/12/2026, voir Docs/Sortie.md) : pas de cheat mode, pas d'astronautes (droit à l'image), et Conquête à la place de l'ancien combat.
    // VERSION_PUBLIQUE est ajouté seulement par Assets/Editor/PublicBuild.cs : le jeu normal ne change pas.
#if VERSION_PUBLIQUE
    public static readonly bool PublicBuild = true;
#else
    public static readonly bool PublicBuild = false;
#endif
    public static bool NewCombat => FriendBuild || PublicBuild;
    public static int CardsToUnlock => NewCombat ? Conquest.DeckSize : 50;   // cartes différentes à posséder pour pouvoir jouer au combat (demande de l'utilisateur)
    public static bool InProgress => false;   // true = combats fermés (« Work in progress ») ; rouverts le 23/12/2026 en attendant la refonte
    public static bool Unlocked => !InProgress && !NewCombat && Save.UniqueOwned >= CardsToUnlock;
    // Essai de refonte « Conquête », caché : en cheat mode, la commande /combat <mot de passe> met ce combat à la place de l'ancien (et inversement)
    const string ConquestPref = "conquest_on";
    public static bool ConquestOpen => (NewCombat || SettingsScreen.CheatMode && PlayerPrefs.GetInt(ConquestPref, 0) == 1) && Save.UniqueOwned >= Conquest.DeckSize;
    public static bool ToggleConquest() { bool on = PlayerPrefs.GetInt(ConquestPref, 0) == 0; PlayerPrefs.SetInt(ConquestPref, on ? 1 : 0); PlayerPrefs.Save(); return on; }
    static readonly int[] PackLevels = { 3, 6, 9 };   // 1er passage : un booster normal

    // En français, comme dans la sauvegarde : à traduire (Lang.T) seulement à l'affichage.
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
        { "MERVEILLES DU CIEL", "Chasseur d'aurores" },
        { "LA TERRE VUE DE L'ESPACE", "Veilleur de la Terre" },
        { "UNIVERS EXTRÊME", "Dompteur de trous noirs" },
    };

    public static int ZoneCount => CardDatabase.Sets.Count;
    public static string ZoneSet(int zone) => CardDatabase.Sets[zone];
    public static string Title(int zone) => Titles.TryGetValue(ZoneSet(zone), out var t) ? t : "Champion : " + ZoneSet(zone);

    // Force des ennemis (PV et attaque), pour que la difficulté monte sans à-coups : certains albums sont plus forts que d'autres à raretés égales.
    // Par zone : niveau 1, niveau 9, boss (entre les deux : progressif). Réglé avec BattleBalance le 23/12/2026.
    static readonly float[][] ZonePower =
    {
        new[] { 1.00f, 1.00f, 0.96f }, new[] { 1.00f, 0.95f, 1.00f }, new[] { 0.95f, 1.00f, 0.97f }, new[] { 1.16f, 1.12f, 1.21f },
        new[] { 1.16f, 1.07f, 1.25f }, new[] { 0.88f, 0.93f, 1.10f }, new[] { 0.88f, 0.88f, 1.02f }, new[] { 0.87f, 0.92f, 1.20f }, new[] { 0.84f, 0.89f, 1.08f },
        new[] { 0.84f, 0.84f, 1.10f }, new[] { 0.84f, 0.84f, 1.10f },
    };
    public static float Power(int zone, int level)
    {
        if (zone >= ZonePower.Length) return 1f;   // nouvel album : à régler
        var p = ZonePower[zone];
        return level >= LevelsPerZone ? p[2] : Mathf.Lerp(p[0], p[1], (level - 1) / (LevelsPerZone - 2f));
    }

    // Boss de la zone : une Supernova de l'album (toujours la même), sinon la carte la plus rare
    public static CardDef Boss(int zone)
    {
        var hole = ZoneSet(zone) == "UNIVERS EXTRÊME" ? CardDatabase.ByKey("extreme:m87-shadow") : null;   // sa règle est « Trou noir »
        if (hole != null) return hole;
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

        int difficulty = zone * LevelsPerZone + level;   // 1 à 80
        var r = new BattleReward { firstClear = level > z.cleared, specialPacks = new List<string>() };
        r.dust = 5 + difficulty / 8;   // rejouer un niveau battu : presque rien, sinon refaire le dernier rapporte plus que les boosters
        if (r.firstClear)
        {
            r.dust = 3 * (10 + 2 * difficulty);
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

        Give(r);
        return r;
    }

    // Une ligne par récompense, pour l'écran de victoire (combat déjà enregistré par Win)
    public static string Describe(BattleReward r, int zone, int level)
    {
        var lines = new List<string> { Lang.F("+{0} poussière d'étoile", r.dust) + (r.firstClear ? "   " + Lang.T("(1er passage ×3)") : "") };
        if (r.packs > 0) lines.Add(Lang.F("+{0} booster", r.packs));
        foreach (var s in r.specialPacks) lines.Add("+ " + Booster.SpecialName(s));
        if (zone == Tower.Zone) lines.Add("\n" + Lang.F("Nouveau record : étage {0} !", level));
        if (r.title != null) lines.Add("\n" + Lang.F("Nouveau titre :\n<color=#FFD24D>« {0} »</color>", Lang.T(r.title)).Replace("#FFD24D", Gui.GoldHex));
        if (r.firstClear && level == LevelsPerZone && zone + 1 < ZoneCount) lines.Add("\n" + Lang.F("Nouvelle zone : {0} !", CardDatabase.SetUpper(ZoneSet(zone + 1))));
        return string.Join("\n", lines);
    }

    // Va préparer un combat de la carte du ciel, ou de la tour (zone = Tower.Zone)
    public static void Enter(int zone, int level)
    {
        if (ConquestOpen) { ConquestScreen.Prepare(zone, level); GameManager.I.Show<DeckScreen>(); }
        else { TeamScreen.Prepare(zone, level); GameManager.I.Show<TeamScreen>(); }
    }

    // Donne les récompenses d'une victoire et enregistre (carte du ciel et tour sans fin)
    public static void Give(BattleReward r)
    {
        var d = Save.Data;
        d.dust += r.dust;
        d.packs += r.packs;   // peut dépasser la réserve de 10 : ce sont des cadeaux
        d.specialPacks.AddRange(r.specialPacks);
        d.battlesWon++;
        Daily.OnBattleWon();
        Save.Write();
    }

    public static void Lose()
    {
        Save.Data.battlesLost++;
        Save.Write();
    }
}
