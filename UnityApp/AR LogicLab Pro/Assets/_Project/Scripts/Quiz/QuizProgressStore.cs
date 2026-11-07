using System;
using ARLogicLab.Learning;
using UnityEngine;

namespace ARLogicLab.Quiz
{
    [Serializable]
    public sealed class ModuleQuizProgress
    {
        public string moduleId;
        public int attempts;
        public int bestCorrect;
        public int lastCorrect;
    }

    [Serializable]
    public sealed class QuizProgressData
    {
        public int totalAttempts;
        public int totalQuestions;
        public int bestTotalCorrect;
        public int lastTotalCorrect;
        public ModuleQuizProgress[] modules;
    }

    public static class QuizProgressStore
    {
        private const string SaveKey = "ARLogicLab.QuizProgress.v1";

        public static QuizProgressData Load()
        {
            string json = PlayerPrefs.GetString(SaveKey, String.Empty);
            if (String.IsNullOrEmpty(json))
                return CreateEmpty();

            QuizProgressData data;
            try
            {
                data = JsonUtility.FromJson<QuizProgressData>(json);
            }
            catch (ArgumentException)
            {
                return CreateEmpty();
            }

            if (!IsValid(data))
                return CreateEmpty();
            return data;
        }

        public static QuizProgressData CreateEmpty()
        {
            LearningModuleInfo[] modules = LearningModuleCatalog.GetAll();
            ModuleQuizProgress[] entries = new ModuleQuizProgress[modules.Length];
            for (int i = 0; i < modules.Length; i++)
            {
                entries[i] = new ModuleQuizProgress
                {
                    moduleId = modules[i].Id.ToString(),
                    attempts = 0,
                    bestCorrect = 0,
                    lastCorrect = 0
                };
            }

            return new QuizProgressData
            {
                totalAttempts = 0,
                totalQuestions = QuizQuestionCatalog.Count,
                bestTotalCorrect = 0,
                lastTotalCorrect = 0,
                modules = entries
            };
        }

        public static QuizProgressData ApplyAttempt(QuizProgressData data, int[] moduleCorrect)
        {
            LearningModuleInfo[] modules = LearningModuleCatalog.GetAll();
            if (moduleCorrect == null || moduleCorrect.Length != modules.Length)
                throw new ArgumentException("There must be one score for every learning module.", "moduleCorrect");

            if (!IsValid(data))
                data = CreateEmpty();

            int totalCorrect = 0;
            for (int i = 0; i < modules.Length; i++)
            {
                int score = moduleCorrect[i];
                if (score < 0 || score > 3)
                    throw new ArgumentOutOfRangeException("moduleCorrect", "Each module score must be between 0 and 3.");

                totalCorrect += score;
                ModuleQuizProgress entry = data.modules[i];
                entry.attempts++;
                entry.lastCorrect = score;
                entry.bestCorrect = Math.Max(entry.bestCorrect, score);
            }

            data.totalAttempts++;
            data.totalQuestions = QuizQuestionCatalog.Count;
            data.lastTotalCorrect = totalCorrect;
            data.bestTotalCorrect = Math.Max(data.bestTotalCorrect, totalCorrect);
            return data;
        }

        public static QuizProgressData RecordAttempt(int[] moduleCorrect)
        {
            QuizProgressData data = ApplyAttempt(Load(), moduleCorrect);
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
            return data;
        }

        public static int GetPercentage(int correct, int total)
        {
            if (total <= 0) return 0;
            return Mathf.RoundToInt(correct * 100.0f / total);
        }

        private static bool IsValid(QuizProgressData data)
        {
            if (data == null || data.modules == null || data.modules.Length != LearningModuleCatalog.Count)
                return false;

            LearningModuleInfo[] modules = LearningModuleCatalog.GetAll();
            for (int i = 0; i < modules.Length; i++)
            {
                if (data.modules[i] == null || data.modules[i].moduleId != modules[i].Id.ToString())
                    return false;
            }
            return true;
        }
    }
}