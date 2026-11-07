using System;
using System.Linq;
using ARLogicLab.Core;
using ARLogicLab.Learning;
using UnityEditor;
using UnityEngine;

namespace ARLogicLab.Editor
{
    public static class LearningModuleValidation
    {
        private const string MainMenuScenePath = "Assets/_Project/Scenes/01_MainMenu.unity";

        [MenuItem("Tools/AR LogicLab/Validate Phase 8 Learning Modules")]
        public static void Validate()
        {
            LearningModuleInfo[] modules = LearningModuleCatalog.GetAll();
            if (modules.Length != 5)
                throw new InvalidOperationException("Expected five learning modules, found " + modules.Length + ".");

            for (int i = 0; i < modules.Length; i++)
            {
                LearningModuleInfo module = modules[i];
                if (module.PageTitles == null || module.PageBodies == null || module.PageTitles.Length != 3 || module.PageBodies.Length != 3)
                    throw new InvalidOperationException(module.Title + " must have exactly three lesson pages.");
                for (int page = 0; page < 3; page++)
                {
                    if (String.IsNullOrWhiteSpace(module.PageTitles[page]) || String.IsNullOrWhiteSpace(module.PageBodies[page]))
                        throw new InvalidOperationException(module.Title + " has an empty lesson page.");
                }
            }

            ValidateBinaryModule(LearningModuleCatalog.Get(LearningModuleId.BinaryBasics));
            ValidateGateModule(LearningModuleCatalog.Get(LearningModuleId.BasicGates));
            ValidateGateModule(LearningModuleCatalog.Get(LearningModuleId.UniversalGates));
            ValidateGateModule(LearningModuleCatalog.Get(LearningModuleId.ExclusiveGates));
            ValidateHalfAdderModule(LearningModuleCatalog.Get(LearningModuleId.HalfAdder));

            bool mainMenuEnabled = EditorBuildSettings.scenes.Any(scene => scene.enabled && scene.path == MainMenuScenePath);
            if (!mainMenuEnabled)
                throw new InvalidOperationException("01_MainMenu is missing or disabled in Build Settings.");

            Debug.Log("Phase 8 validation passed: five modules, 15 lesson pages, and all interactive input combinations were checked.");
        }

        private static void ValidateBinaryModule(LearningModuleInfo module)
        {
            for (int combo = 0; combo < 4; combo++)
            {
                bool a = (combo & 2) != 0;
                bool b = (combo & 1) != 0;
                int expected = (a ? 2 : 0) + (b ? 1 : 0);
                LearningPracticeResult result = LearningModuleEvaluator.Evaluate(module, 0, a, b);
                if (result.PrimaryValue != ((a ? "1" : "0") + (b ? "1" : "0")) || result.SecondaryValue != expected.ToString())
                    throw new InvalidOperationException("Binary explorer failed for inputs " + (a ? 1 : 0) + (b ? 1 : 0) + ".");
            }
        }

        private static void ValidateGateModule(LearningModuleInfo module)
        {
            if (module.PracticeGates == null || module.PracticeGates.Length == 0)
                throw new InvalidOperationException(module.Title + " has no practice gates.");

            for (int gateIndex = 0; gateIndex < module.PracticeGates.Length; gateIndex++)
            {
                LogicGateType gateType = module.PracticeGates[gateIndex];
                for (int combo = 0; combo < 4; combo++)
                {
                    bool a = (combo & 2) != 0;
                    bool b = (combo & 1) != 0;
                    bool expected = gateType == LogicGateType.NOT
                        ? LogicGateEvaluator.Evaluate(gateType, a)
                        : LogicGateEvaluator.Evaluate(gateType, a, b);
                    LearningPracticeResult result = LearningModuleEvaluator.Evaluate(module, gateIndex, a, b);
                    string expectedText = expected ? "1" : "0";
                    if (result.PrimaryValue != expectedText)
                        throw new InvalidOperationException(module.Title + " explorer failed for " + gateType + " with inputs " + (a ? 1 : 0) + (b ? 1 : 0) + ".");
                }
            }
        }

        private static void ValidateHalfAdderModule(LearningModuleInfo module)
        {
            for (int combo = 0; combo < 4; combo++)
            {
                bool a = (combo & 2) != 0;
                bool b = (combo & 1) != 0;
                bool expectedSum;
                bool expectedCarry;
                HalfAdderEvaluator.Evaluate(a, b, out expectedSum, out expectedCarry);
                LearningPracticeResult result = LearningModuleEvaluator.Evaluate(module, 0, a, b);
                if (result.PrimaryValue != (expectedSum ? "1" : "0") || result.SecondaryValue != (expectedCarry ? "1" : "0"))
                    throw new InvalidOperationException("Half-adder explorer failed for inputs " + (a ? 1 : 0) + (b ? 1 : 0) + ".");
            }
        }
    }
}