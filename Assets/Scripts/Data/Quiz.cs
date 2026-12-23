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
// Les premières réponses de la journée rapportent de la poussière (SaveData.quizDone).
public static class Quiz
{
    public const int PaidPerDay = 10, Dust = 15, AnswerCount = 4;

    public static int PaidLeft => System.Math.Max(0, PaidPerDay - Save.Data.quizDone);

    public static QuizQuestion Next(System.Random rng)
    {
        var pool = CardDatabase.All.FindAll(c => c.HasPhoto && Save.Owned(c.id) > 0);
        if (pool.Count == 0) pool = CardDatabase.All.FindAll(c => c.HasPhoto);
        while (true)
        {
            var q = Make(pool[rng.Next(pool.Count)], rng.Next(3) == 0, rng);   // 1 question sur 3 porte sur une stat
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

    // Enregistre une réponse et renvoie la poussière gagnée
    public static int Answer(bool good)
    {
        if (PaidLeft == 0) return 0;
        Save.Data.quizDone++;
        int dust = good ? Dust : 0;
        Save.Data.dust += dust;
        Save.Write();
        return dust;
    }
}
