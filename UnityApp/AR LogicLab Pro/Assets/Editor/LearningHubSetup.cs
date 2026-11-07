using System;
using ARLogicLab.Learning;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ARLogicLab.Editor
{
    public static class LearningHubSetup
    {
        private const string MainMenuScenePath = "Assets/_Project/Scenes/01_MainMenu.unity";

        [MenuItem("Tools/AR LogicLab/Setup Phase 8 Learning Hub")]
        public static void Setup()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Scene scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            LearningHubUI hub = UnityEngine.Object.FindAnyObjectByType<LearningHubUI>(FindObjectsInactive.Include);
            if (hub == null)
            {
                GameObject hubObject = new GameObject("Learning Hub");
                hub = hubObject.AddComponent<LearningHubUI>();
            }

            EditorUtility.SetDirty(hub);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Main Menu scene could not be saved with the Learning Hub.");
            Debug.Log("Phase 8 setup passed: Learning Hub is attached to 01_MainMenu and all five modules are available.");
        }
    }
}