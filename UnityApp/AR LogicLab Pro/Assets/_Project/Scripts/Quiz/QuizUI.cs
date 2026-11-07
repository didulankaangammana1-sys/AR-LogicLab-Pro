using ARLogicLab.Learning;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ARLogicLab.Quiz
{
    [DisallowMultipleComponent]
    public sealed class QuizUI : MonoBehaviour
    {
        private QuizQuestionInfo[] questions;
        private int[] moduleCorrect;
        private int currentQuestionIndex;
        private int totalCorrect;
        private bool answered;

        private GameObject quizView;
        private GameObject resultsView;
        private Text counterText;
        private Text questionText;
        private Text feedbackText;
        private Text continueLabel;
        private Text scoreText;
        private Text breakdownText;
        private Button[] answerButtons;
        private Button continueButton;

        private void Start()
        {
            QuizUIFactory.EnsureInputSystemEventSystem();
            questions = QuizQuestionCatalog.GetAll();
            moduleCorrect = new int[LearningModuleCatalog.Count];
            BuildCanvas();
            ShowQuestion();
        }

        private void BuildCanvas()
        {
            Canvas canvas = QuizUIFactory.CreateCanvas(transform, "Quiz Canvas", 50);
            quizView = QuizUIFactory.CreateFullScreenView("Quiz View", canvas.transform);
            resultsView = QuizUIFactory.CreateFullScreenView("Quiz Results View", canvas.transform);
            BuildQuestionView();
            BuildResultsView();
            SetView(quizView);
        }

        private void BuildQuestionView()
        {
            QuizUIFactory.CreateText("Quiz Title", quizView.transform, "Logic Challenge", 54, FontStyle.Bold,
                new Vector2(140.0f, 820.0f), new Vector2(600.0f, 95.0f), TextAnchor.MiddleCenter);
            QuizUIFactory.CreateButton("Quiz Home", quizView.transform, "Learning Hub", 22,
                new Vector2(-365.0f, 820.0f), new Vector2(250.0f, 70.0f), ReturnToLearningHub, QuizUIFactory.Panel);
            counterText = QuizUIFactory.CreateText("Question Counter", quizView.transform, "", 26, FontStyle.Bold,
                new Vector2(0.0f, 700.0f), new Vector2(900.0f, 75.0f), TextAnchor.MiddleCenter);

            GameObject questionCard = QuizUIFactory.CreatePanel("Question Card", quizView.transform,
                new Vector2(0.0f, 465.0f), new Vector2(950.0f, 300.0f));
            questionText = QuizUIFactory.CreateText("Question Text", questionCard.transform, "", 38, FontStyle.Bold,
                Vector2.zero, new Vector2(850.0f, 230.0f), TextAnchor.MiddleCenter);

            answerButtons = new Button[4];
            for (int i = 0; i < answerButtons.Length; i++)
            {
                int answerIndex = i;
                float y = 200.0f - i * 140.0f;
                answerButtons[i] = QuizUIFactory.CreateButton("Answer " + (i + 1), quizView.transform, "", 26,
                    new Vector2(0.0f, y), new Vector2(900.0f, 108.0f),
                    delegate { ChooseAnswer(answerIndex); }, QuizUIFactory.Option);
            }

            GameObject feedbackCard = QuizUIFactory.CreatePanel("Answer Feedback Card", quizView.transform,
                new Vector2(0.0f, -445.0f), new Vector2(920.0f, 170.0f));
            feedbackText = QuizUIFactory.CreateText("Answer Feedback", feedbackCard.transform, "Choose the best answer.", 24, FontStyle.Normal,
                Vector2.zero, new Vector2(840.0f, 130.0f), TextAnchor.MiddleCenter);
            continueButton = QuizUIFactory.CreateButton("Continue Quiz", quizView.transform, "Continue", 28,
                new Vector2(0.0f, -600.0f), new Vector2(500.0f, 90.0f), MoveNext, QuizUIFactory.Accent);
            continueLabel = continueButton.GetComponentInChildren<Text>();
            continueButton.interactable = false;
            QuizUIFactory.CreateText("Quiz Hint", quizView.transform, "Answer all 15 questions to save your result.", 20, FontStyle.Normal,
                new Vector2(0.0f, -735.0f), new Vector2(850.0f, 52.0f), TextAnchor.MiddleCenter);
        }

        private void BuildResultsView()
        {
            QuizUIFactory.CreateText("Quiz Results Title", resultsView.transform, "Quiz Results", 58, FontStyle.Bold,
                new Vector2(0.0f, 815.0f), new Vector2(900.0f, 95.0f), TextAnchor.MiddleCenter);
            scoreText = QuizUIFactory.CreateText("Final Quiz Score", resultsView.transform, "", 46, FontStyle.Bold,
                new Vector2(0.0f, 610.0f), new Vector2(920.0f, 170.0f), TextAnchor.MiddleCenter,
                new Color(0.32f, 0.91f, 0.86f, 1.0f));

            GameObject breakdownCard = QuizUIFactory.CreatePanel("Module Score Card", resultsView.transform,
                new Vector2(0.0f, 80.0f), new Vector2(940.0f, 720.0f));
            breakdownText = QuizUIFactory.CreateText("Module Scores", breakdownCard.transform, "", 26, FontStyle.Normal,
                Vector2.zero, new Vector2(850.0f, 650.0f), TextAnchor.MiddleCenter);

            QuizUIFactory.CreateButton("Retake Quiz", resultsView.transform, "Try Again", 26,
                new Vector2(-245.0f, -440.0f), new Vector2(360.0f, 86.0f), RestartQuiz, QuizUIFactory.Option);
            QuizUIFactory.CreateButton("Results Progress", resultsView.transform, "Progress", 26,
                new Vector2(245.0f, -440.0f), new Vector2(360.0f, 86.0f), OpenProgress, QuizUIFactory.Accent);
            QuizUIFactory.CreateButton("Results Home", resultsView.transform, "Learning Hub", 26,
                new Vector2(0.0f, -590.0f), new Vector2(520.0f, 86.0f), ReturnToLearningHub, QuizUIFactory.Panel);
        }

        private void ShowQuestion()
        {
            QuizQuestionInfo question = questions[currentQuestionIndex];
            LearningModuleInfo module = LearningModuleCatalog.Get(question.ModuleId);
            counterText.text = "QUESTION " + (currentQuestionIndex + 1) + " / " + questions.Length + "   |   " + module.Title;
            questionText.text = question.Prompt;
            feedbackText.text = "Choose the best answer.";
            feedbackText.color = Color.white;
            continueLabel.text = currentQuestionIndex == questions.Length - 1 ? "See Results" : "Continue";
            continueButton.interactable = false;
            answered = false;

            for (int i = 0; i < answerButtons.Length; i++)
            {
                Text label = answerButtons[i].GetComponentInChildren<Text>();
                label.text = question.Answers[i];
                answerButtons[i].interactable = true;
                QuizUIFactory.SetButtonColor(answerButtons[i], QuizUIFactory.Option);
            }
        }

        private void ChooseAnswer(int answerIndex)
        {
            if (answered || answerIndex < 0 || answerIndex >= answerButtons.Length) return;
            answered = true;
            QuizQuestionInfo question = questions[currentQuestionIndex];
            bool isCorrect = answerIndex == question.CorrectAnswerIndex;
            if (isCorrect)
            {
                totalCorrect++;
                moduleCorrect[(int)question.ModuleId]++;
                feedbackText.text = "Correct. " + question.Explanation;
                feedbackText.color = new Color(0.45f, 1.0f, 0.72f, 1.0f);
            }
            else
            {
                feedbackText.text = "Not quite. Correct answer: " + question.Answers[question.CorrectAnswerIndex] + ". " + question.Explanation;
                feedbackText.color = new Color(1.0f, 0.65f, 0.62f, 1.0f);
            }

            for (int i = 0; i < answerButtons.Length; i++)
            {
                answerButtons[i].interactable = false;
                if (i == question.CorrectAnswerIndex)
                    QuizUIFactory.SetButtonColor(answerButtons[i], QuizUIFactory.Correct);
                else if (i == answerIndex && !isCorrect)
                    QuizUIFactory.SetButtonColor(answerButtons[i], QuizUIFactory.Incorrect);
            }

            continueButton.interactable = true;
        }

        private void MoveNext()
        {
            if (!answered) return;
            if (currentQuestionIndex < questions.Length - 1)
            {
                currentQuestionIndex++;
                ShowQuestion();
                return;
            }

            ShowResults();
        }

        private void ShowResults()
        {
            QuizProgressData progress = QuizProgressStore.RecordAttempt(moduleCorrect);
            int percentage = QuizProgressStore.GetPercentage(totalCorrect, questions.Length);
            scoreText.text = "TOTAL SCORE\n" + totalCorrect + " / " + questions.Length + "    |    " + percentage + "%";
            string summary = "MODULE RESULTS\n\n";
            LearningModuleInfo[] modules = LearningModuleCatalog.GetAll();
            for (int i = 0; i < modules.Length; i++)
            {
                summary += modules[i].Title + "\n" + moduleCorrect[i] + " / 3 correct";
                if (i < modules.Length - 1) summary += "\n\n";
            }
            summary += "\n\nPersonal best: " + progress.bestTotalCorrect + " / " + questions.Length;
            breakdownText.text = summary;
            SetView(resultsView);
        }

        private void RestartQuiz()
        {
            currentQuestionIndex = 0;
            totalCorrect = 0;
            moduleCorrect = new int[LearningModuleCatalog.Count];
            ShowQuestion();
            SetView(quizView);
        }

        private void OpenProgress()
        {
            SceneManager.LoadScene("05_Progress");
        }

        private void ReturnToLearningHub()
        {
            SceneManager.LoadScene("01_MainMenu");
        }

        private void SetView(GameObject activeView)
        {
            GameObject[] views = { quizView, resultsView };
            for (int i = 0; i < views.Length; i++)
            {
                bool active = views[i] == activeView;
                CanvasGroup group = views[i].GetComponent<CanvasGroup>();
                group.alpha = active ? 1.0f : 0.0f;
                group.interactable = active;
                group.blocksRaycasts = active;
                views[i].SetActive(active);
            }
        }
    }
}