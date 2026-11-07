using System;
using ARLogicLab.Quiz;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ARLogicLab.Editor
{
    public static class Phase10Setup
    {
        private const string QuizScenePath = "Assets/_Project/Scenes/04_Quiz.unity";
        private const string ProgressScenePath = "Assets/_Project/Scenes/05_Progress.unity";

        [MenuItem("Tools/AR LogicLab/Setup Phase 10 Quiz and Progress")]
        public static void Setup()
        {
            SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            try
            {
                SetupScene<QuizUI>(QuizScenePath, "Quiz Controller");
                SetupScene<ProgressUI>(ProgressScenePath, "Progress Controller");
                Debug.Log("Phase 10 setup passed: Quiz and Progress screens are attached to their scenes.");
            }
            finally
            {
                if (previousSetup != null && previousSetup.Length > 0)
                    EditorSceneManager.RestoreSceneManagerSetup(previousSetup);
            }
        }

        private static void SetupScene<T>(string scenePath, string objectName) where T : MonoBehaviour
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            T screen = UnityEngine.Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
            if (screen == null)
            {
                GameObject screenObject = new GameObject(objectName);
                screen = screenObject.AddComponent<T>();
            }

            EditorUtility.SetDirty(screen);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save Phase 10 scene: " + scenePath);
        }
    }
}