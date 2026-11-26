using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ARLogicLab.Editor
{
    public static class ARScenePlacementRepair
    {
        private const string ScenePath = "Assets/_Project/Scenes/03_ARLab.unity";
        private const string BoardPrefabPath = "Assets/_Project/Prefabs/Boards/CircuitBoard.prefab";

        [MenuItem("Tools/AR LogicLab/Repair AR Scene and Board Placement")]
        public static void Repair()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            ARSession[] sessions = Object.FindObjectsByType<ARSession>(
                FindObjectsInactive.Include);
            ARSession primarySession = sessions.FirstOrDefault(item => item.gameObject.name == "AR Session")
                ?? sessions.FirstOrDefault();
            if (primarySession == null)
                primarySession = new GameObject("AR Session").AddComponent<ARSession>();

            primarySession.gameObject.SetActive(true);
            foreach (ARSession duplicate in sessions)
            {
                if (duplicate != primarySession)
                    duplicate.gameObject.SetActive(false);
            }

            if (primarySession.GetComponent<ARInputManager>() == null)
                primarySession.gameObject.AddComponent<ARInputManager>();
            primarySession.attemptUpdate = true;

            XROrigin[] origins = Object.FindObjectsByType<XROrigin>(
                FindObjectsInactive.Include);
            XROrigin primaryOrigin = origins.FirstOrDefault(item => item.gameObject.name == "XR Origin (Mobile AR)")
                ?? origins.FirstOrDefault();
            if (primaryOrigin == null)
                primaryOrigin = new GameObject("XR Origin (Mobile AR)").AddComponent<XROrigin>();

            primaryOrigin.gameObject.SetActive(true);
            foreach (XROrigin duplicate in origins)
            {
                if (duplicate != primaryOrigin)
                    duplicate.gameObject.SetActive(false);
            }

            GameObject cameraOffset = primaryOrigin.CameraFloorOffsetObject;
            if (cameraOffset == null)
            {
                Transform existingOffset = primaryOrigin.transform.Find("Camera Offset");
                cameraOffset = existingOffset != null
                    ? existingOffset.gameObject
                    : new GameObject("Camera Offset");
            }

            cameraOffset.transform.SetParent(primaryOrigin.transform, false);
            cameraOffset.transform.localPosition = Vector3.zero;
            cameraOffset.transform.localRotation = Quaternion.identity;
            cameraOffset.transform.localScale = Vector3.one;

            Camera arCamera = primaryOrigin.Camera;
            if (arCamera == null)
            {
                arCamera = Object.FindObjectsByType<Camera>(
                    FindObjectsInactive.Include)
                    .FirstOrDefault(camera => camera.CompareTag("MainCamera")
                        && camera.gameObject.activeInHierarchy);
            }
            if (arCamera == null)
                arCamera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();

            arCamera.transform.SetParent(cameraOffset.transform, false);
            arCamera.transform.localPosition = Vector3.zero;
            arCamera.transform.localRotation = Quaternion.identity;
            arCamera.transform.localScale = Vector3.one;
            arCamera.tag = "MainCamera";
            arCamera.clearFlags = CameraClearFlags.Color;
            arCamera.backgroundColor = Color.black;
            arCamera.nearClipPlane = 0.1f;
            arCamera.farClipPlane = 20.0f;

            if (arCamera.GetComponent<AudioListener>() == null)
                arCamera.gameObject.AddComponent<AudioListener>();
            if (arCamera.GetComponent<ARCameraManager>() == null)
                arCamera.gameObject.AddComponent<ARCameraManager>();
            if (arCamera.GetComponent<ARCameraBackground>() == null)
                arCamera.gameObject.AddComponent<ARCameraBackground>();

            TrackedPoseDriver poseDriver = arCamera.GetComponent<TrackedPoseDriver>();
            if (poseDriver == null)
                poseDriver = arCamera.gameObject.AddComponent<TrackedPoseDriver>();
            if (poseDriver.positionInput.action == null || poseDriver.rotationInput.action == null)
            {
                var positionAction = new InputAction(
                    "Position", binding: "<XRHMD>/centerEyePosition", expectedControlType: "Vector3");
                positionAction.AddBinding("<HandheldARInputDevice>/devicePosition");
                var rotationAction = new InputAction(
                    "Rotation", binding: "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion");
                rotationAction.AddBinding("<HandheldARInputDevice>/deviceRotation");
                poseDriver.positionInput = new InputActionProperty(positionAction);
                poseDriver.rotationInput = new InputActionProperty(rotationAction);
            }

            primaryOrigin.CameraFloorOffsetObject = cameraOffset;
            primaryOrigin.Camera = arCamera;

            ARPlaneManager planeManager = primaryOrigin.GetComponent<ARPlaneManager>();
            if (planeManager == null)
                planeManager = primaryOrigin.gameObject.AddComponent<ARPlaneManager>();
            planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal;

            ARRaycastManager raycastManager = primaryOrigin.GetComponent<ARRaycastManager>();
            if (raycastManager == null)
                raycastManager = primaryOrigin.gameObject.AddComponent<ARRaycastManager>();

            GameObject placementObject = scene.GetRootGameObjects()
                .FirstOrDefault(item => item.name == "ARPlacementManager");
            if (placementObject == null)
                placementObject = new GameObject("ARPlacementManager");
            ARBoardPlacement placement = placementObject.GetComponent<ARBoardPlacement>();
            if (placement == null)
                placement = placementObject.AddComponent<ARBoardPlacement>();

            GameObject boardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoardPrefabPath);
            if (boardPrefab == null)
                throw new System.InvalidOperationException("CircuitBoard prefab is missing: " + BoardPrefabPath);

            var serializedPlacement = new SerializedObject(placement);
            SerializedProperty raycastProperty = serializedPlacement.FindProperty("raycastManager");
            SerializedProperty boardProperty = serializedPlacement.FindProperty("boardPrefab");
            if (raycastProperty == null || boardProperty == null)
                throw new System.InvalidOperationException("ARBoardPlacement fields could not be serialized.");
            raycastProperty.objectReferenceValue = raycastManager;
            boardProperty.objectReferenceValue = boardPrefab;
            serializedPlacement.ApplyModifiedPropertiesWithoutUndo();

            GameObject temporaryBoard = scene.GetRootGameObjects()
                .FirstOrDefault(item => item.name == "BoardRoot");
            if (temporaryBoard != null)
                temporaryBoard.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new System.InvalidOperationException("AR Lab scene could not be saved.");

            Validate(scene, primarySession, primaryOrigin, arCamera, placement, raycastManager, boardPrefab);
            Debug.Log("AR scene repaired: one active AR Session and XR Origin remain; board placement is wired to the CircuitBoard prefab. Duplicate test objects are retained inactive.");
        }

        private static void Validate(
            Scene scene,
            ARSession session,
            XROrigin origin,
            Camera arCamera,
            ARBoardPlacement placement,
            ARRaycastManager raycastManager,
            GameObject boardPrefab)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                throw new System.InvalidOperationException("AR Lab scene did not stay loaded.");
            if (Object.FindObjectsByType<ARSession>(FindObjectsInactive.Exclude).Length != 1)
                throw new System.InvalidOperationException("Expected exactly one active AR Session.");
            if (Object.FindObjectsByType<XROrigin>(FindObjectsInactive.Exclude).Length != 1)
                throw new System.InvalidOperationException("Expected exactly one active XR Origin.");
            if (Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude)
                    .Count(camera => camera.CompareTag("MainCamera")) != 1)
                throw new System.InvalidOperationException("Expected exactly one active Main Camera.");
            if (session == null || origin == null || arCamera == null
                || origin.GetComponent<ARPlaneManager>() == null
                || origin.GetComponent<ARPlaneManager>().requestedDetectionMode != PlaneDetectionMode.Horizontal
                || origin.GetComponent<ARRaycastManager>() != raycastManager
                || arCamera.GetComponent<ARCameraManager>() == null
                || arCamera.GetComponent<ARCameraBackground>() == null)
                throw new System.InvalidOperationException("AR camera or plane setup is incomplete.");

            var serializedPlacement = new SerializedObject(placement);
            if (serializedPlacement.FindProperty("raycastManager").objectReferenceValue != raycastManager
                || serializedPlacement.FindProperty("boardPrefab").objectReferenceValue != boardPrefab)
                throw new System.InvalidOperationException("Board placement references were not saved.");
        }
    }
}
