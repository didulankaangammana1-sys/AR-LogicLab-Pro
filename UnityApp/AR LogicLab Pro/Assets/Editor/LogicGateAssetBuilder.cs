using System;
using System.Collections.Generic;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARCore;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;

namespace ARLogicLab.Editor
{
    /// <summary>
    /// Reproducible editor actions for the Phase 3 AR scene repair and the premium gate prefab imports.
    /// </summary>
    public static class LogicGateAssetBuilder
    {
        private const string ArScenePath = "Assets/_Project/Scenes/03_ARLab.unity";
        private const string MobileRendererPath = "Assets/Settings/Mobile_Renderer.asset";
        private const string ModelFolder = "Assets/_Project/Art/Models/Gates";
        private const string MaterialsFolder = "Assets/_Project/Art/Materials";
        private const string PrefabFolder = "Assets/_Project/Prefabs/Gates";
        private static readonly string[] GateNames = { "AND", "OR", "NOT", "NAND", "NOR", "XOR", "XNOR" };

        [MenuItem("Tools/AR LogicLab/Repair Phase 3 AR Setup")]
        public static void RepairPhase3ArSetup()
        {
            ConfigureAndroidXrStartup();
            EnsureArBackgroundRendererFeature();
            PrepareArLabScene();
            AssetDatabase.SaveAssets();
            ValidatePhase3Setup();
            Debug.Log("AR LogicLab Phase 3 repair complete: Android ARCore starts automatically, the mobile URP camera background is enabled, and 03_ARLab has an AR Session, XR Origin, tracked camera, plane detection, and raycasting.");
        }

        [MenuItem("Tools/AR LogicLab/Build Premium Gate Prefabs")]
        public static void BuildPremiumGatePrefabs()
        {
            EnsureAssetFolder(ModelFolder);
            EnsureAssetFolder(MaterialsFolder);
            EnsureAssetFolder(PrefabFolder);
            var materials = CreateGateMaterials();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var reports = new List<string>();
            foreach (string gate in GateNames)
            {
                string modelPath = ModelFolder + "/Gate_" + gate + ".fbx";
                string prefabPath = PrefabFolder + "/Gate_" + gate + ".prefab";
                AssetDatabase.ImportAsset(modelPath, ImportAssetOptions.ForceSynchronousImport);

                var importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
                if (importer == null)
                    throw new InvalidOperationException("Missing FBX model: " + modelPath);

                importer.globalScale = 1.0f;
                importer.isReadable = false;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.importAnimation = false;
                importer.SaveAndReimport();
                AssetDatabase.ImportAsset(modelPath, ImportAssetOptions.ForceSynchronousImport);

                var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                if (model == null)
                    throw new InvalidOperationException("Unity could not import FBX: " + modelPath);

                var modelInstance = PrefabUtility.InstantiatePrefab(model) as GameObject;
                if (modelInstance == null)
                    throw new InvalidOperationException("Unity could not instantiate FBX: " + modelPath);

                var instance = new GameObject("Gate_" + gate, typeof(BoxCollider));
                modelInstance.transform.SetParent(instance.transform, false);
                try
                {
                    ApplyGateMaterials(instance, materials);
                    AddGateColliders(instance, gate == "NOT" ? 1 : 2);
                    var prefab = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
                    if (prefab == null)
                        throw new InvalidOperationException("Unity could not save prefab: " + prefabPath);

                    ValidateGatePrefab(prefab, gate == "NOT" ? 1 : 2);
                    int triangles = prefab.GetComponentsInChildren<MeshFilter>(true)
                        .Where(filter => filter.sharedMesh != null)
                        .Sum(filter => filter.sharedMesh.triangles.Length / 3);
                    reports.Add(gate + ": " + (gate == "NOT" ? 1 : 2) + " inputs, 1 output, " + triangles + " triangles");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(instance);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Premium LogicLab gate prefabs created and validated:\n" + string.Join("\n", reports));
        }

        private static void ConfigureAndroidXrStartup()
        {
            XRGeneralSettings settings = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
            if (settings == null || settings.Manager == null)
                throw new InvalidOperationException("Android XR Plug-in Management settings or manager are missing.");

            bool hasArCore = settings.Manager.activeLoaders.Any(loader => loader is ARCoreLoader);
            if (!hasArCore)
                throw new InvalidOperationException("The existing Android XR manager does not contain the ARCore loader; no loader was replaced or removed.");

            settings.Manager.automaticLoading = true;
            settings.Manager.automaticRunning = true;
            EditorUtility.SetDirty(settings.Manager);
            EditorUtility.SetDirty(settings);
        }

        private static void EnsureArBackgroundRendererFeature()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(MobileRendererPath);
            if (renderer == null)
                throw new InvalidOperationException("Mobile URP renderer data is missing: " + MobileRendererPath);

            if (!renderer.rendererFeatures.Any(feature => feature is ARBackgroundRendererFeature))
            {
                var feature = ScriptableObject.CreateInstance<ARBackgroundRendererFeature>();
                feature.name = "AR Camera Background";
                AssetDatabase.AddObjectToAsset(feature, renderer);
                renderer.rendererFeatures.Add(feature);
                EditorUtility.SetDirty(feature);
                EditorUtility.SetDirty(renderer);
            }
        }

        private static void PrepareArLabScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                throw new InvalidOperationException("Scene repair was cancelled because another open scene has unsaved changes.");

            Scene scene = EditorSceneManager.OpenScene(ArScenePath, OpenSceneMode.Single);
            var session = UnityEngine.Object.FindObjectsByType<ARSession>(FindObjectsInactive.Exclude).FirstOrDefault();
            if (session == null)
                session = new GameObject("AR Session").AddComponent<ARSession>();
            session.attemptUpdate = true;

            Camera arCamera = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude)
                .FirstOrDefault(camera => camera.CompareTag("MainCamera"));
            if (arCamera == null)
            {
                var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                arCamera = cameraObject.GetComponent<Camera>();
            }

            XROrigin origin = UnityEngine.Object.FindObjectsByType<XROrigin>(FindObjectsInactive.Exclude).FirstOrDefault();
            if (origin == null)
                origin = new GameObject("XR Origin (Mobile AR)").AddComponent<XROrigin>();

            GameObject cameraOffset = origin.CameraFloorOffsetObject;
            if (cameraOffset == null)
            {
                Transform existingOffset = origin.transform.Find("Camera Offset");
                cameraOffset = existingOffset != null ? existingOffset.gameObject : new GameObject("Camera Offset");
            }

            cameraOffset.transform.SetParent(origin.transform, false);
            cameraOffset.transform.localPosition = Vector3.zero;
            cameraOffset.transform.localRotation = Quaternion.identity;
            cameraOffset.transform.localScale = Vector3.one;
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

            var poseDriver = arCamera.GetComponent<TrackedPoseDriver>() ?? arCamera.gameObject.AddComponent<TrackedPoseDriver>();
            var positionAction = new InputAction("Position", binding: "<XRHMD>/centerEyePosition", expectedControlType: "Vector3");
            positionAction.AddBinding("<HandheldARInputDevice>/devicePosition");
            var rotationAction = new InputAction("Rotation", binding: "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion");
            rotationAction.AddBinding("<HandheldARInputDevice>/deviceRotation");
            poseDriver.positionInput = new InputActionProperty(positionAction);
            poseDriver.rotationInput = new InputActionProperty(rotationAction);

            origin.CameraFloorOffsetObject = cameraOffset;
            origin.Camera = arCamera;

            var planeManager = origin.GetComponent<ARPlaneManager>() ?? origin.gameObject.AddComponent<ARPlaneManager>();
            planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal | PlaneDetectionMode.Vertical;
            if (origin.GetComponent<ARRaycastManager>() == null)
                origin.gameObject.AddComponent<ARRaycastManager>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static Dictionary<string, Material> CreateGateMaterials()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                throw new InvalidOperationException("Universal Render Pipeline/Lit shader is unavailable.");

            return new Dictionary<string, Material>
            {
                ["frame"] = CreateMaterial("LogicLab_DeepFrame", "#071827", 0.72f, 0.70f, null, shader),
                ["body"] = CreateMaterial("LogicLab_NavyTitanium", "#163A5A", 0.66f, 0.72f, null, shader),
                ["input"] = CreateMaterial("LogicLab_CyanSignal", "#12D9FF", 0.34f, 0.76f, "#00BCEB", shader),
                ["output"] = CreateMaterial("LogicLab_OutputBlue", "#72EEFF", 0.38f, 0.78f, "#1CAEFF", shader),
                ["glyph"] = CreateMaterial("LogicLab_EngravedGlyph", "#E2F7FF", 0.16f, 0.72f, "#4CB3D5", shader),
                ["socket"] = CreateMaterial("LogicLab_RecessedSocket", "#030B13", 0.26f, 0.58f, null, shader),
            };
        }

        private static Material CreateMaterial(string name, string baseHex, float metallic, float smoothness, string emissionHex, Shader shader)
        {
            string path = MaterialsFolder + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.name = name;
            mat.SetColor("_BaseColor", ParseColor(baseHex));
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Surface", 0.0f);
            if (!string.IsNullOrEmpty(emissionHex))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", ParseColor(emissionHex) * 1.5f);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Color ParseColor(string html)
        {
            if (!ColorUtility.TryParseHtmlString(html, out Color color))
                throw new ArgumentException("Invalid material color: " + html);
            return color;
        }

        private static void ApplyGateMaterials(GameObject root, Dictionary<string, Material> materials)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                Material[] original = renderer.sharedMaterials;
                if (original == null || original.Length == 0)
                {
                    renderer.sharedMaterial = materials["body"];
                    continue;
                }

                var replacement = new Material[original.Length];
                for (int i = 0; i < original.Length; i++)
                {
                    string materialName = original[i] != null ? original[i].name.ToLowerInvariant() : renderer.gameObject.name.ToLowerInvariant();
                    if (materialName.Contains("frame")) replacement[i] = materials["frame"];
                    else if (materialName.Contains("body") || materialName.Contains("titanium") || materialName.Contains("navy")) replacement[i] = materials["body"];
                    else if (materialName.Contains("output")) replacement[i] = materials["output"];
                    else if (materialName.Contains("input") || materialName.Contains("cyan") || materialName.Contains("signal")) replacement[i] = materials["input"];
                    else if (materialName.Contains("glyph") || materialName.Contains("label") || materialName.Contains("engraving")) replacement[i] = materials["glyph"];
                    else if (materialName.Contains("socket") || materialName.Contains("recess")) replacement[i] = materials["socket"];
                    else replacement[i] = materials["body"];
                }
                renderer.sharedMaterials = replacement;
            }
        }

        private static void AddGateColliders(GameObject root, int inputCount)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                throw new InvalidOperationException(root.name + " has no visible renderers.");

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            var bodyCollider = root.GetComponent<BoxCollider>();
            if (bodyCollider == null)
                throw new InvalidOperationException(root.name + " root BoxCollider was not created.");
            bodyCollider.center = root.transform.InverseTransformPoint(bounds.center);
            Vector3 localSize = root.transform.InverseTransformVector(bounds.size);
            bodyCollider.size = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));

            AddPortCollider(root, "PORT_IN_A");
            if (inputCount == 2)
                AddPortCollider(root, "PORT_IN_B");
            AddPortCollider(root, "PORT_OUT_Y");
        }

        private static void AddPortCollider(GameObject root, string portName)
        {
            var visualAnchor = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(transform => transform.name == portName);
            if (visualAnchor == null)
                throw new InvalidOperationException(root.name + " is missing connector transform " + portName + ".");

            Vector3 worldPosition = visualAnchor.position;
            Quaternion worldRotation = visualAnchor.rotation;
            visualAnchor.name = portName + "_VisualAnchor";

            var portObject = new GameObject(portName, typeof(SphereCollider));
            portObject.transform.SetParent(root.transform, false);
            portObject.transform.SetPositionAndRotation(worldPosition, worldRotation);
            var collider = portObject.GetComponent<SphereCollider>();
            if (collider == null)
                throw new InvalidOperationException(root.name + " port collider was not created for " + portName + ".");
            collider.center = Vector3.zero;
            collider.radius = 0.072f;
            collider.isTrigger = true;
        }

        private static void ValidateGatePrefab(GameObject prefab, int inputCount)
        {
            if (prefab.GetComponent<BoxCollider>() == null)
                throw new InvalidOperationException(prefab.name + " has no body collider.");
            if (prefab.GetComponentsInChildren<SphereCollider>(true).Length != inputCount + 1)
                throw new InvalidOperationException(prefab.name + " has an incorrect number of port colliders.");
            if (prefab.GetComponentsInChildren<MeshRenderer>(true).Length == 0)
                throw new InvalidOperationException(prefab.name + " has no visible mesh renderers.");
        }

        private static void EnsureAssetFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
                return;

            string parent = System.IO.Path.GetDirectoryName(folder)?.Replace('\\', '/');
            string name = System.IO.Path.GetFileName(folder);
            if (string.IsNullOrEmpty(parent) || !AssetDatabase.IsValidFolder(parent))
                throw new InvalidOperationException("Parent asset folder is missing: " + parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        private static void ValidatePhase3Setup()
        {
            var settings = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
            if (settings == null || settings.Manager == null || !settings.Manager.automaticLoading || !settings.Manager.automaticRunning)
                throw new InvalidOperationException("Android XR startup validation failed.");
            if (!settings.Manager.activeLoaders.Any(loader => loader is ARCoreLoader))
                throw new InvalidOperationException("ARCore loader validation failed.");

            var renderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(MobileRendererPath);
            if (renderer == null || !renderer.rendererFeatures.Any(feature => feature is ARBackgroundRendererFeature))
                throw new InvalidOperationException("Mobile URP AR background feature validation failed.");

            Scene scene = SceneManager.GetSceneByPath(ArScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
                throw new InvalidOperationException("AR Lab scene is not open for validation.");
            if (UnityEngine.Object.FindObjectsByType<ARSession>(FindObjectsInactive.Exclude).Length != 1)
                throw new InvalidOperationException("AR Session scene validation failed.");
            var origin = UnityEngine.Object.FindObjectsByType<XROrigin>(FindObjectsInactive.Exclude).SingleOrDefault();
            if (origin == null || origin.Camera == null || origin.GetComponent<ARPlaneManager>() == null || origin.GetComponent<ARRaycastManager>() == null)
                throw new InvalidOperationException("XR Origin component validation failed.");

            int enabledScenes = EditorBuildSettings.scenes.Count(buildScene => buildScene.enabled);
            if (enabledScenes != 5)
                throw new InvalidOperationException("Expected five enabled project scenes, found " + enabledScenes + ".");
        }
    }
}
