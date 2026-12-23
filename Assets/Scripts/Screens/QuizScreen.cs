using UnityEngine;
using UnityEngine.UI;

// Quiz de l'espace : une photo, une question, 4 réponses. Règles dans Quiz.
// Mise en page : objet Canvas/World/SafeArea/Screens/QuizScreen de la scène.
public class QuizScreen : GameScreen
{
    [SerializeField] Text statusText, questionText, resultText;
    [Tooltip("La photo entière, puis la même en grand et sombre derrière")]
    [SerializeField] RawImage[] photos;
    [SerializeField] JuicyButton[] answerBtns = new JuicyButton[Quiz.AnswerCount];   // On Pressed → Answer(0 à 3)
    [SerializeField] JuicyButton nextBtn;

    static readonly Color Good = new Color(0.2f, 0.7f, 0.35f), Bad = new Color(0.85f, 0.25f, 0.35f);
    readonly System.Random rng = new System.Random();
    QuizQuestion question;

    protected override void OnShow()
    {
        Daily.Check();
        Next();
    }

    // Bouton SUIVANTE
    public void Next()
    {
        question = Quiz.Next(rng);
        var tex = Proc.Photo(question.card);
        foreach (var p in photos)
        {
            p.texture = tex;
            if (tex != null) p.GetComponent<AspectRatioFitter>().aspectRatio = tex.width / (float)tex.height;
        }
        questionText.text = question.text;
        resultText.text = "";
        nextBtn.gameObject.SetActive(false);
        for (int i = 0; i < answerBtns.Length; i++)
        {
            answerBtns[i].label.text = question.answers[i];
            answerBtns[i].SetColor(Gui.Surface);
            answerBtns[i].interactable = true;
        }
        RefreshStatus();
    }

    void RefreshStatus()
    {
        var d = Save.Data;
        int number = d.quizDone + (nextBtn.gameObject.activeSelf ? 0 : 1);   // la question reste affichée après la réponse
        statusText.text = Quiz.Won ? Lang.T("Booster du jour gagné ! Tu joues pour le plaisir")
            : Quiz.DayOver ? Lang.T("Quiz du jour fini : retente ta chance demain")
            : Lang.F("Question {0} / {1}   ·   Booster : {2} / {3} bonnes réponses", number, Quiz.PerDay, d.quizGood, Quiz.GoodToWin);
    }

    public void Answer(int i)
    {
        bool good = i == question.right;
        bool win = Quiz.Answer(good);
        foreach (var b in answerBtns) { b.interactable = false; b.SetColor(Gui.Grey); }
        answerBtns[question.right].SetColor(Good);
        if (!good) answerBtns[i].SetColor(Bad);
        resultText.text = (good ? "<color=#7CFF9A>" + Lang.T("Bravo !") + (win ? "  " + Lang.T("+1 booster") : "") + "</color>" : "<color=#FF8A70>" + Lang.T("Raté !") + "</color>")
                          + "  " + question.card.flavor;
        if (good) { Sfx.Ding(); Juice.Burst(answerBtns[i].RT.position, Gui.Gold, 30, 900f, 0.7f, 32f, -500f); }
        else { Sfx.Error(); Juice.Shake(0.1f); }
        nextBtn.gameObject.SetActive(true);
        RefreshStatus();
    }

    public void Back() => GameManager.I.Show<HomeScreen>();
}
