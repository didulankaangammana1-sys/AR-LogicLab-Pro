using System;
using ARLogicLab.Learning;
using UnityEditor;
using UnityEngine;

namespace ARLogicLab.Editor
{
    public static class Phase9UiExperienceValidation
    {
        [MenuItem("Tools/AR LogicLab/Validate Phase 9 UI Experience")]
        public static void Validate()
        {
            LearningModuleInfo[] modules = LearningModuleCatalog.GetAll();
            int clipCount = 0;

            for (int moduleIndex = 0; moduleIndex < modules.Length; moduleIndex++)
            {
                LearningModuleInfo module = modules[moduleIndex];
                if (module.PageTitles == null || module.PageTitles.Length != 3)
                    throw new InvalidOperationException(module.Title + " must contain three narrated lesson pages.");

                for (int pageIndex = 0; pageIndex < module.PageTitles.Length; pageIndex++)
                {
                    string clipName = module.Id + "_" + (pageIndex + 1).ToString("00");
                    AudioClip clip = Resources.Load<AudioClip>("Narration/" + clipName);
                    if (clip == null)
                        throw new InvalidOperationException("Missing narration clip: Resources/Narration/" + clipName + ".");
                    if (clip.length <= 0.5f || clip.samples <= 0)
                        throw new InvalidOperationException("Narration clip is empty or too short: " + clipName + ".");
                    clipCount++;
                }
            }

            if (clipCount != 15)
                throw new InvalidOperationException("Expected 15 narrated lesson clips, found " + clipCount + ".");

            Debug.Log("Phase 9 validation passed: 15 lesson narration clips load and contain audio.");
        }
    }
}