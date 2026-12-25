using System.Collections.Generic;

// Une carte emmenée en combat, dans la version choisie (normale, prismatique ou Hyper)
public struct TeamCard
{
    public CardDef card;
    public bool prismatic;
    public bool hyper;
    public UnityEngine.Color Color => hyper ? RarityInfo.HyperColor : RarityInfo.GetColor(card.rarity);
    public TeamCard(CardDef card, bool prismatic = false, bool hyper = false) { this.card = card; this.prismatic = prismatic; this.hyper = hyper; }

    // Toutes les cartes du joueur, dans la meilleure version qu'il possède
    public static List<TeamCard> Owned()
    {
        var list = new List<TeamCard>();
        var d = Save.Data;
        foreach (var c in CardDatabase.All)
            if (Save.Owned(c.id) > 0)
            {
                bool hyper = d.hyperCounts[c.id] > 0;
                list.Add(new TeamCard(c, !hyper && d.prismCounts[c.id] > 0, hyper));
            }
        return list;
    }
}
