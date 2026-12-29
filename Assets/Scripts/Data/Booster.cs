using System.Collections.Generic;
using UnityEngine;

// Une carte sortie d'un booster
public struct Pull
{
    public CardDef card;
    public bool prismatic;
    public bool hyper;   // Hyper Supernova (jamais prismatique en même temps)
    public bool isNew;   // première fois qu'on possède cette carte
    public int dust;     // poussière gagnée si doublon
}

public static class Booster
{
    public const int CardsPerPack = 5;
    public const int PityThreshold = 10; // au bout de 10 boosters sans Nébuleuse+, la dernière carte en est une

    // TEST : le prochain booster contient une Hyper Supernova (dernière carte). Remis à false après usage.
    public static bool ForceHyper;
    // TEST (console de debug) : rareté de la dernière carte du prochain booster, et version prismatique
    public static Rarity? ForceRarity;
    public static bool ForcePrism;

    // ---------- Boosters spéciaux (gagnés au combat, gardés dans SaveData.specialPacks) ----------
    // "album:<NOM DU SET>" : les 5 cartes viennent de cet album ; "rare" : au moins une Nébuleuse ou Supernova ;
    // "event:<clé de carte>" : contient cette carte (événements du ciel, SkyEvents).
    public const string SpecialRare = "rare";
    const string AlbumPrefix = "album:", EventPrefix = "event:";
    public static string SpecialEvent(string cardKey) => EventPrefix + cardKey;
    static CardDef EventCard(string special) => special.StartsWith(EventPrefix) ? CardDatabase.ByKey(special.Substring(EventPrefix.Length)) : null;
    public static string SpecialAlbum(string set) => AlbumPrefix + set;
    // Album d'un booster spécial (null s'il n'est pas lié à un album)
    public static string SpecialSet(string special) => special.StartsWith(AlbumPrefix) ? special.Substring(AlbumPrefix.Length) : null;
    // Dessin du sachet (Pack3DStudio.looks) : celui de l'album, sinon « rare » ou « event »
    public static string SpecialLook(string special) => SpecialSet(special) ?? (special == SpecialRare ? "rare" : "event");
    public static string SpecialName(string special) =>
        EventCard(special) != null ? Lang.F("BOOSTER ÉVÉNEMENT\nCarte garantie : {0}", EventCard(special).name) :
        special == SpecialRare ? Lang.T("BOOSTER RARE") : SpecialSet(special) != null ? Lang.F("BOOSTER {0}", CardDatabase.SetUpper(SpecialSet(special))) : special;

    // Booster gagné pour un album ou une carte qui n'est plus dans le jeu : devient un booster rare
    public static string Known(string special) =>
        (SpecialSet(special) != null && !CardDatabase.Sets.Contains(SpecialSet(special))) || (special.StartsWith(EventPrefix) && EventCard(special) == null) ? SpecialRare : special;

    // Ouvre le booster spécial n° index de la réserve (et le retire de la réserve)
    public static List<Pull> OpenSpecial(int index)
    {
        var list = Save.Data.specialPacks;
        if (index < 0 || index >= list.Count) return null;
        string s = list[index];
        list.RemoveAt(index);
        return s == SpecialRare ? Open(null, true) : Open(SpecialSet(s), false, 1f, EventCard(s));
    }

    // Album favori (choisi sur l'accueil) : chance que chaque carte d'un booster normal vienne de cet album
    public const float FavoriteChance = 0.5f;

    // onlySet : seulement les cartes de cet album (null ou "" = toutes) ; rare : la dernière carte est au moins Nébuleuse ;
    // setChance : chance que chaque carte vienne de onlySet ; star : carte garantie
    public static List<Pull> Open(string onlySet = null, bool rare = false, float setChance = 1f, CardDef star = null)
    {
        var d = Save.Data;

        // 1) Tirer les raretés : 4 cartes libres + 1 carte au moins Lunaire (au moins Nébuleuse pour un booster rare)
        var rarities = new List<Rarity>();
        for (int i = 0; i < CardsPerPack - 1; i++) rarities.Add(RarityInfo.Roll());
        rarities.Add(RarityInfo.Roll(rare ? Rarity.Nebuleuse : Rarity.Lunaire));

        if (star != null) rarities[0] = star.rarity;   // pas la dernière : la pitié peut la changer

        // 2) Compteur de pitié
        if (rarities.Exists(r => r >= Rarity.Nebuleuse)) d.pity = 0;
        else if (++d.pity >= PityThreshold) { rarities[CardsPerPack - 1] = Rarity.Nebuleuse; d.pity = 0; }

        bool forceHyper = ForceHyper, forcePrism = ForcePrism;
        ForceHyper = ForcePrism = false;
        if (ForceRarity.HasValue) rarities[CardsPerPack - 1] = ForceRarity.Value;
        ForceRarity = null;
        if (forceHyper) rarities[CardsPerPack - 1] = Rarity.Supernova;

        // 3) Trier : la meilleure carte est révélée en dernier (suspense)
        rarities.Sort();
        int starAt = star != null ? rarities.LastIndexOf(star.rarity) : -1;

        // 4) Choisir les cartes et les ajouter à la collection
        var pulls = new List<Pull>();
        for (int i = 0; i < rarities.Count; i++)
        {
            var r = rarities[i];
            var pool = CardDatabase.OfRarity(r);
            if (onlySet != null && Random.value <= setChance)
            {
                var inSet = pool.FindAll(c => c.set == onlySet);
                if (inSet.Count > 0) pool = inSet;   // album sans carte de cette rareté : on prend dans toutes
            }
            // Jamais deux fois la même carte dans un booster (sauf s'il ne reste aucune autre carte de cette rareté)
            var notYet = pool.FindAll(c => c != star && !pulls.Exists(p0 => p0.card == c));
            if (notYet.Count > 0) pool = notYet;
            var card = i == starAt ? star : pool[Random.Range(0, pool.Count)];
            bool hyper = r == Rarity.Supernova && (Random.value < RarityInfo.HyperChance || (forceHyper && i == rarities.Count - 1));
            bool prism = !hyper && (Random.value < RarityInfo.PrismaticChance || (forcePrism && i == rarities.Count - 1));

            var p = new Pull { card = card, prismatic = prism, hyper = hyper, isNew = Save.Owned(card.id) == 0 };
            bool alreadyHaveThisVersion = hyper ? d.hyperCounts[card.id] > 0 : prism ? d.prismCounts[card.id] > 0 : d.counts[card.id] > 0;
            if (alreadyHaveThisVersion)
                p.dust = RarityInfo.DustOnDuplicate[(int)r] * (hyper ? RarityInfo.HyperDustMultiplier : prism ? RarityInfo.PrismaticDustMultiplier : 1);

            if (hyper) d.hyperCounts[card.id]++; else if (prism) d.prismCounts[card.id]++; else d.counts[card.id]++;
            Save.MarkGot(card.id, i);
            d.dust += p.dust;
            pulls.Add(p);
        }

        d.packsOpened++;
        Daily.OnPackOpened(pulls);
        Save.Write();
        return pulls;
    }
}
