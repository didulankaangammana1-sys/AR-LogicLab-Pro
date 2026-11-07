using System;
using System.Linq;
using ARLogicLab.Learning;
using ARLogicLab.Quiz;
using UnityEditor;
using UnityEngine;

namespace ARLogicLab.Editor
{
    public static class Phase10Validation
    {
        private const string QuizScenePath = "Assets/_Project/Scenes/04_Quiz.unity";
        private const string ProgressScenePath = "Assets/_Project/Scenes/05_Progress.unity";

        [MenuItem("Tools/AR LogicLab/Validate Phase 10 Quiz and Progress")]
        public static void Validate()
        {
            ValidateQuestionCatalog();
            ValidateProgressUpdates();
            ValidateBuildScenes();
            Debug.Log("Phase 10 validation passed: 15 quiz questions, progress calculations, and both build scenes are ready.");
        }

        private static void ValidateQuestionCatalog()
        {
            QuizQuestionInfo[] questions = QuizQuestionCatalog.GetAll();
            if (questions.Length != 15)
                throw new InvalidOperationException("Expected 15 quiz questions, found " + questions.Length + ".");

            int[] questionsPerModule = new int[LearningModuleCatalog.Count];
            for (int i = 0; i < questions.Length; i++)
            {
                QuizQuestionInfo question = questions[i];
                int moduleIndex = (int)question.ModuleId;
                if (moduleIndex < 0 || moduleIndex >= questionsPerModule.Length)
                    throw new InvalidOperationException("Question " + (i + 1) + " uses an unknown module.");
                questionsPerModule[moduleIndex]++;

                if (String.IsNullOrWhiteSpace(question.Prompt) || String.IsNullOrWhiteSpace(question.Explanation))
                    throw new InvalidOperationException("Question " + (i + 1) + " is missing its prompt or explanation.");
                if (question.Answers == null || question.Answers.Length != 4)
                    throw new InvalidOperationException("Question " + (i + 1) + " must have four answer choices.");
                if (question.CorrectAnswerIndex < 0 || question.CorrectAnswerIndex >= question.Answers.Length)
                    throw new InvalidOperationException("Question " + (i + 1) + " has an invalid correct answer index.");

                for (int answer = 0; answer < question.Answers.Length; answer++)
                {
                    if (String.IsNullOrWhiteSpace(question.Answers[answer]))
                        throw new InvalidOperationException("Question " + (i + 1) + " contains an empty answer.");
                    for (int other = answer + 1; other < question.Answers.Length; other++)
                        if (String.Equals(question.Answers[answer], question.Answers[other], StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("Question " + (i + 1) + " repeats an answer choice.");
                }
            }

            for (int module = 0; module < questionsPerModule.Length; module++)
                if (questionsPerModule[module] != 3)
                    throw new InvalidOperationException("Expected three questions for " + ((LearningModuleId)module) + ".");
        }

        private static void ValidateProgressUpdates()
        {
            QuizProgressData progress = QuizProgressStore.CreateEmpty();
            progress = QuizProgressStore.ApplyAttempt(progress, new[] { 1, 2, 3, 0, 1 });
            if (progress.totalAttempts != 1 || progress.lastTotalCorrect != 7 || progress.bestTotalCorrect != 7)
                throw new InvalidOperationException("The first quiz attempt was not recorded correctly.");

            progress = QuizProgressStore.ApplyAttempt(progress, new[] { 3, 3, 3, 3, 3 });
            progress = QuizProgressStore.ApplyAttempt(progress, new[] { 0, 0, 0, 0, 0 });
            if (progress.totalAttempts != 3 || progress.bestTotalCorrect != 15 || progress.lastTotalCorrect != 0)
                throw new InvalidOperationException("Progress did not preserve the best result and latest result.");

            for (int i = 0; i < progress.modules.Length; i++)
                if (progress.modules[i].attempts != 3 || progress.modules[i].bestCorrect != 3 || progress.modules[i].lastCorrect != 0)
                    throw new InvalidOperationException("Module progress was not updated correctly for " + progress.modules[i].moduleId + ".");

            QuizProgressData restored = JsonUtility.FromJson<QuizProgressData>(JsonUtility.ToJson(progress));
            if (restored == null || restored.modules == null || restored.totalAttempts != 3 || restored.modules.Length != progress.modules.Length)
                throw new InvalidOperationException("Saved quiz progress could not be serialized and restored.");
        }

        private static void ValidateBuildScenes()
        {
            bool quizEnabled = EditorBuildSettings.scenes.Any(scene => scene.enabled && scene.path == QuizScenePath);
            bool progressEnabled = EditorBuildSettings.scenes.Any(scene => scene.enabled && scene.path == ProgressScenePath);
            if (!quizEnabled) throw new InvalidOperationException("04_Quiz is missing or disabled in Build Settings.");
            if (!progressEnabled) throw new InvalidOperationException("05_Progress is missing or disabled in Build Settings.");
        }
    }
}