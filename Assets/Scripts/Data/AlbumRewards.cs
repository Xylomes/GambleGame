using System.Collections.Generic;

// Cadeaux quand on complète un album : à 25, 50, 75 et 100 % de ses cartes.
// Le nombre de paliers déjà récupérés est enregistré dans SaveData.albumTiers (par nom d'album).
public static class AlbumRewards
{
    public static readonly int[] Tiers = { 25, 50, 75, 100 };
    const int FirstTierDust = 300;

    // Nombre de paliers atteints (0 à 4) avec owned cartes différentes sur total
    public static int Reached(int owned, int total)
    {
        int n = 0;
        while (n < Tiers.Length && total > 0 && owned * 100 >= Tiers[n] * total) n++;
        return n;
    }

    static int Reached(string set)
    {
        int owned = 0;
        var album = CardDatabase.InSet(set);
        foreach (var c in album) if (Save.Owned(c.id) > 0) owned++;
        return Reached(owned, album.Count);
    }

    static ZoneProgress Find(string set) => Save.Data.albumTiers.Find(a => a.set == set);

    public static int Claimed(string set) => Find(set)?.cleared ?? 0;
    public static bool Pending(string set) => Reached(set) > Claimed(set);

    // Index (dans CardDatabase.Sets) du premier album qui a un cadeau à prendre, -1 s'il n'y en a pas
    public static int FirstPending => CardDatabase.Sets.FindIndex(Pending);

    // Donne le prochain cadeau de l'album et renvoie le texte à afficher (null s'il n'y a rien à prendre)
    public static string Claim(string set)
    {
        if (!Pending(set)) return null;
        var d = Save.Data;
        var a = Find(set);
        if (a == null) { a = new ZoneProgress { set = set }; d.albumTiers.Add(a); }
        int tier = a.cleared++;
        string text;
        switch (tier)
        {
            case 0: d.dust += FirstTierDust; text = Lang.F("+{0} poussière d'étoile", FirstTierDust); break;
            case 1: d.specialPacks.Add(Booster.SpecialAlbum(set)); text = Lang.T("un booster de cet album"); break;
            case 2: d.specialPacks.Add(Booster.SpecialRare); text = Lang.T("un booster rare"); break;
            default: d.specialPacks.Add(Booster.SpecialRare); text = Lang.T("un booster rare et l'album maîtrisé"); break;
        }
        Save.Write();
        Stats.Log("recompense", ("type", "album"));
        return Lang.F("{0} % : {1} !", Tiers[tier], text);
    }
}
