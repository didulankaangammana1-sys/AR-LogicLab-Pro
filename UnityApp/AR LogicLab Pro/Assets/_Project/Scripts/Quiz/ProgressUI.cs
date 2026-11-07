using System.Text;
using ARLogicLab.Learning;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ARLogicLab.Quiz
{
    [DisallowMultipleComponent]
    public sealed class ProgressUI : MonoBehaviour
    {
        private void Start()
        {
            QuizUIFactory.EnsureInputSystemEventSystem();
            BuildScreen();
        }

        private void BuildScreen()
        {
            Canvas canvas = QuizUIFactory.CreateCanvas(transform, "Progress Canvas", 50);
            GameObject view = QuizUIFactory.CreateFullScreenView("Progress View", canvas.transform);

            QuizUIFactory.CreateText("Progress Title", view.transform, "Learning Progress", 52, FontStyle.Bold,
                new Vector2(0.0f, 815.0f), new Vector2(960.0f, 95.0f), TextAnchor.MiddleCenter);

            QuizProgressData data = QuizProgressStore.Load();
            string overall;
            if (data.totalAttempts == 0)
            {
                overall = "No quiz attempts yet.\nComplete the logic quiz to start tracking your scores.";
            }
            else
            {
                overall = "Quizzes completed: " + data.totalAttempts
                    + "\nBest score: " + data.bestTotalCorrect + " / " + data.totalQuestions
                    + " (" + QuizProgressStore.GetPercentage(data.bestTotalCorrect, data.totalQuestions) + "%)"
                    + "\nLast score: " + data.lastTotalCorrect + " / " + data.totalQuestions
                    + " (" + QuizProgressStore.GetPercentage(data.lastTotalCorrect, data.totalQuestions) + "%)";
            }

            GameObject overallCard = QuizUIFactory.CreatePanel("Overall Progress Card", view.transform,
                new Vector2(0.0f, 570.0f), new Vector2(930.0f, 230.0f));
            QuizUIFactory.CreateText("Overall Progress Text", overallCard.transform, overall, 28, FontStyle.Bold,
                Vector2.zero, new Vector2(850.0f, 180.0f), TextAnchor.MiddleCenter);

            GameObject moduleCard = QuizUIFactory.CreatePanel("Module Progress Card", view.transform,
                new Vector2(0.0f, -20.0f), new Vector2(930.0f, 820.0f));
            QuizUIFactory.CreateText("Module Progress Heading", moduleCard.transform, "BY LEARNING MODULE", 30, FontStyle.Bold,
                new Vector2(0.0f, 340.0f), new Vector2(850.0f, 70.0f), TextAnchor.MiddleCenter);
            QuizUIFactory.CreateText("Module Progress Details", moduleCard.transform, BuildModuleSummary(data), 25, FontStyle.Normal,
                new Vector2(0.0f, -20.0f), new Vector2(840.0f, 620.0f), TextAnchor.MiddleCenter);

            QuizUIFactory.CreateButton("Start Quiz", view.transform, "Take Quiz", 26,
                new Vector2(-235.0f, -570.0f), new Vector2(360.0f, 86.0f),
                delegate { SceneManager.LoadScene("04_Quiz"); }, QuizUIFactory.Accent);
            QuizUIFactory.CreateButton("Progress Home", view.transform, "Learning Hub", 26,
                new Vector2(235.0f, -570.0f), new Vector2(360.0f, 86.0f),
                delegate { SceneManager.LoadScene("01_MainMenu"); }, QuizUIFactory.Panel);
        }

        private string BuildModuleSummary(QuizProgressData data)
        {
            LearningModuleInfo[] modules = LearningModuleCatalog.GetAll();
            StringBuilder summary = new StringBuilder();
            for (int i = 0; i < modules.Length; i++)
            {
                ModuleQuizProgress item = data.modules[i];
                summary.Append(modules[i].Title).Append('\n');
                if (item.attempts == 0)
                {
                    summary.Append("Not attempted yet");
                }
                else
                {
                    summary.Append("Attempts: ").Append(item.attempts)
                        .Append("   Best: ").Append(item.bestCorrect).Append(" / 3")
                        .Append("   Last: ").Append(item.lastCorrect).Append(" / 3");
                }

                if (i < modules.Length - 1)
                    summary.Append("\n\n");
            }
            return summary.ToString();
        }
    }
}