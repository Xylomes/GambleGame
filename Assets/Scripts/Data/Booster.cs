using System.Collections.Generic;
using UnityEngine;

// Une carte sortie d'un booster
public struct Pull
{
    public CardDef card;
    public bool prismatic;
    public bool isNew;   // première fois qu'on possède cette carte
    public int dust;     // poussière gagnée si doublon
}

public static class Booster
{
    public const int CardsPerPack = 5;
    public const int PityThreshold = 10; // au bout de 10 boosters sans Nébuleuse+, la dernière carte en est une

    public static List<Pull> Open()
    {
        var d = Save.Data;

        // 1) Tirer les raretés : 4 cartes libres + 1 carte au moins Lunaire
        var rarities = new List<Rarity>();
        for (int i = 0; i < CardsPerPack - 1; i++) rarities.Add(RarityInfo.Roll());
        rarities.Add(RarityInfo.Roll(Rarity.Lunaire));

        // 2) Compteur de pitié
        if (rarities.Exists(r => r >= Rarity.Nebuleuse)) d.pity = 0;
        else if (++d.pity >= PityThreshold) { rarities[CardsPerPack - 1] = Rarity.Nebuleuse; d.pity = 0; }

        // 3) Trier : la meilleure carte est révélée en dernier (suspense)
        rarities.Sort();

        // 4) Choisir les cartes et les ajouter à la collection
        var pulls = new List<Pull>();
        foreach (var r in rarities)
        {
            var pool = CardDatabase.OfRarity(r);
            var card = pool[Random.Range(0, pool.Count)];
            bool prism = Random.value < RarityInfo.PrismaticChance;

            var p = new Pull { card = card, prismatic = prism, isNew = Save.Owned(card.id) == 0 };
            bool alreadyHaveThisVersion = prism ? d.prismCounts[card.id] > 0 : d.counts[card.id] > 0;
            if (alreadyHaveThisVersion)
                p.dust = RarityInfo.DustOnDuplicate[(int)r] * (prism ? RarityInfo.PrismaticDustMultiplier : 1);

            if (prism) d.prismCounts[card.id]++; else d.counts[card.id]++;
            d.dust += p.dust;
            pulls.Add(p);
        }

        d.packsOpened++;
        Save.Write();
        return pulls;
    }
}
