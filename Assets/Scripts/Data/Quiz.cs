using System.Collections.Generic;

// Une question du quiz : 4 réponses, une seule bonne
public class QuizQuestion
{
    public CardDef card;        // la photo montrée
    public string text;
    public string[] answers;
    public int right;
}

// Quiz de l'espace : questions fabriquées avec les photos et les stats des cartes possédées.
// Quiz du jour : les 10 premières questions ; 7 bonnes réponses = 1 booster (pas de poussière : demande de l'utilisateur).
// Ensuite on joue pour le plaisir.
public static class Quiz
{
    public const int PerDay = 10, GoodToWin = 7, AnswerCount = 4;

    public static bool DayOver => Save.Data.quizDone >= PerDay;
    public static bool Won => Save.Data.quizGood >= GoodToWin;

    public static QuizQuestion Next(System.Random rng)
    {
        var pool = CardDatabase.All.FindAll(c => c.HasPhoto && Save.Owned(c.id) > 0);
        if (pool.Count == 0) pool = CardDatabase.All.FindAll(c => c.HasPhoto);
        while (true)
        {
            var card = pool[rng.Next(pool.Count)];
            // 1 question sur 3 porte sur une stat ; toujours pour une constellation : son nom est écrit sur la photo
            var q = Make(card, card.key.StartsWith("constellation:") || rng.Next(3) == 0, rng);
            if (q != null) return q;
        }
    }

    // null si on ne trouve pas assez de mauvaises réponses différentes (stat trop rare)
    public static QuizQuestion Make(CardDef card, bool onStat, System.Random rng)
    {
        var stat = onStat && card.stats.Length > 0 ? card.stats[rng.Next(card.stats.Length)] : null;
        if (onStat && stat == null) return null;
        string good = onStat ? stat.value : card.name;
        var wrong = new List<string>();
        // Mauvaises réponses : même album et même type d'abord, sinon le reste du jeu
        foreach (bool near in new[] { true, false })
        {
            var others = CardDatabase.All.FindAll(c => c != card && (c.set == card.set && c.kind == card.kind) == near);
            while (others.Count > 0 && wrong.Count < AnswerCount - 1)
            {
                int i = rng.Next(others.Count);
                string a = onStat ? StatValue(others[i], stat.label) : others[i].name;
                others.RemoveAt(i);
                if (!string.IsNullOrEmpty(a) && a != good && !wrong.Contains(a)) wrong.Add(a);
            }
        }
        if (wrong.Count < AnswerCount - 1) return null;
        int right = rng.Next(AnswerCount);
        wrong.Insert(right, good);
        if (onStat) for (int i = 0; i < wrong.Count; i++) wrong[i] = Lang.T(wrong[i]);
        return new QuizQuestion
        {
            card = card, right = right, answers = wrong.ToArray(),
            text = onStat ? card.name + "\n" + Lang.F("{0} ?", Lang.T(stat.label)) : Lang.T("Qu'est-ce qu'on voit sur cette photo ?"),
        };
    }

    static string StatValue(CardDef c, string label)
    {
        foreach (var s in c.stats) if (s.label == label) return s.value;
        return null;
    }

    // Enregistre une réponse ; true si elle fait gagner le booster du jour
    public static bool Answer(bool good)
    {
        if (DayOver) return false;
        var d = Save.Data;
        d.quizDone++;
        if (good) d.quizGood++;
        bool win = good && d.quizGood == GoodToWin;
        if (win) d.packs++;   // peut dépasser la réserve de 10 : c'est un cadeau
        Save.Write();
        if (win) Stats.Log("recompense", ("type", "quiz"));
        return win;
    }
}
