using System;
using System.Linq;
using ARLogicLab.Core;
using ARLogicLab.Circuit;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ARLogicLab.Editor
{
    public static class CircuitGameplaySetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/03_ARLab.unity";

        private sealed class CatalogItem
        {
            public string Label;
            public CircuitPlaceableKind Kind;
            public LogicGateType GateType;
            public string PrefabPath;
            public string[] Ports;

            public CatalogItem(string label, CircuitPlaceableKind kind, LogicGateType gateType, string path, params string[] ports)
            { Label = label; Kind = kind; GateType = gateType; PrefabPath = path; Ports = ports; }
        }

        private static readonly CatalogItem[] Items =
        {
            new CatalogItem("AND", CircuitPlaceableKind.LogicGate, LogicGateType.AND, "Assets/_Project/Prefabs/Gates/Gate_AND.prefab", "PORT_IN_A", "PORT_IN_B", "PORT_OUT_Y"),
            new CatalogItem("OR", CircuitPlaceableKind.LogicGate, LogicGateType.OR, "Assets/_Project/Prefabs/Gates/Gate_OR.prefab", "PORT_IN_A", "PORT_IN_B", "PORT_OUT_Y"),
            new CatalogItem("NOT", CircuitPlaceableKind.LogicGate, LogicGateType.NOT, "Assets/_Project/Prefabs/Gates/Gate_NOT.prefab", "PORT_IN_A", "PORT_OUT_Y"),
            new CatalogItem("NAND", CircuitPlaceableKind.LogicGate, LogicGateType.NAND, "Assets/_Project/Prefabs/Gates/Gate_NAND.prefab", "PORT_IN_A", "PORT_IN_B", "PORT_OUT_Y"),
            new CatalogItem("NOR", CircuitPlaceableKind.LogicGate, LogicGateType.NOR, "Assets/_Project/Prefabs/Gates/Gate_NOR.prefab", "PORT_IN_A", "PORT_IN_B", "PORT_OUT_Y"),
            new CatalogItem("XOR", CircuitPlaceableKind.LogicGate, LogicGateType.XOR, "Assets/_Project/Prefabs/Gates/Gate_XOR.prefab", "PORT_IN_A", "PORT_IN_B", "PORT_OUT_Y"),
            new CatalogItem("XNOR", CircuitPlaceableKind.LogicGate, LogicGateType.XNOR, "Assets/_Project/Prefabs/Gates/Gate_XNOR.prefab", "PORT_IN_A", "PORT_IN_B", "PORT_OUT_Y"),
            new CatalogItem("Half Adder", CircuitPlaceableKind.HalfAdder, LogicGateType.XOR, "Assets/_Project/Prefabs/Gates/HalfAdder.prefab", "PORT_IN_A", "PORT_IN_B", "PORT_OUT_SUM", "PORT_OUT_CARRY"),
            new CatalogItem("Input Switch", CircuitPlaceableKind.InputSwitch, LogicGateType.AND, "Assets/_Project/Prefabs/Components/InputSwitch.prefab", "PORT_OUT_A"),
            new CatalogItem("Output LED", CircuitPlaceableKind.OutputLed, LogicGateType.AND, "Assets/_Project/Prefabs/Components/OutputLED.prefab", "PORT_IN_LED"),
            new CatalogItem("Connection Socket", CircuitPlaceableKind.ConnectionSocket, LogicGateType.AND, "Assets/_Project/Prefabs/Components/ConnectionSocket.prefab", "PORT_IN", "PORT_OUT")
        };

        [MenuItem("Tools/AR LogicLab/Setup Circuit Gameplay")]
        public static void Setup()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            foreach (CatalogItem item in Items) ValidateItem(item);

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ARBoardPlacement placement = UnityEngine.Object.FindAnyObjectByType<ARBoardPlacement>(FindObjectsInactive.Include);
            if (placement == null) throw new InvalidOperationException("AR Lab scene is missing ARBoardPlacement.");
            CircuitBoardRuntime runtime = placement.GetComponent<CircuitBoardRuntime>();
            if (runtime == null) runtime = placement.gameObject.AddComponent<CircuitBoardRuntime>();

            var serialized = new SerializedObject(runtime);
            SerializedProperty placementProperty = serialized.FindProperty("boardPlacement");
            SerializedProperty itemsProperty = serialized.FindProperty("paletteItems");
            if (placementProperty == null || itemsProperty == null)
                throw new InvalidOperationException("Circuit runtime setup fields could not be serialized.");
            placementProperty.objectReferenceValue = placement;
            itemsProperty.arraySize = Items.Length;
            for (int i = 0; i < Items.Length; i++)
            {
                CatalogItem item = Items[i];
                SerializedProperty entry = itemsProperty.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("displayName").stringValue = item.Label;
                entry.FindPropertyRelative("kind").enumValueIndex = (int)item.Kind;
                entry.FindPropertyRelative("gateType").enumValueIndex = (int)item.GateType;
                entry.FindPropertyRelative("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(item.PrefabPath);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(runtime);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("AR Lab scene could not be saved with circuit gameplay setup.");
            Debug.Log("Circuit gameplay setup passed: 11 palette prefabs and all expected signal ports were verified.");
        }

        private static void ValidateItem(CatalogItem item)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(item.PrefabPath);
            if (prefab == null) throw new InvalidOperationException("Missing circuit prefab: " + item.PrefabPath);
            Transform[] transforms = prefab.GetComponentsInChildren<Transform>(true);
            foreach (string portName in item.Ports)
            {
                Transform port = transforms.FirstOrDefault(transform => transform.name == portName);
                if (port == null || port.GetComponent<SphereCollider>() == null)
                    throw new InvalidOperationException(item.Label + " is missing trigger port " + portName + ".");
            }
        }
    }
}

