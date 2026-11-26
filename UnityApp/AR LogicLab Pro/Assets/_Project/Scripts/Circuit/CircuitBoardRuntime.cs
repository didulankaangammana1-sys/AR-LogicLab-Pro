using System;
using System.Collections.Generic;
using ARLogicLab.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ARLogicLab.Circuit
{
    public enum CircuitPlaceableKind { LogicGate, HalfAdder, InputSwitch, OutputLed, ConnectionSocket }

    [Serializable]
    public sealed class CircuitPlaceableDefinition
    {
        public string displayName;
        public CircuitPlaceableKind kind;
        public LogicGateType gateType;
        public GameObject prefab;
    }

    [DisallowMultipleComponent]
    public sealed class CircuitBoardRuntime : MonoBehaviour
    {
        [SerializeField] private ARBoardPlacement boardPlacement;
        [SerializeField] private List<CircuitPlaceableDefinition> paletteItems = new List<CircuitPlaceableDefinition>();
        [SerializeField] private float componentHeightOffset = 0.022f;
        [SerializeField, Range(0.05f, 1f)] private float componentScale = 0.2f;
        [SerializeField, Min(0f)] private float minimumPortRadius = 0.2f;
        [SerializeField, Min(0f)] private float componentEdgeMargin = 0.12f;

        private readonly List<GameObject> placedComponents = new List<GameObject>();
        private readonly List<CircuitWire> wires = new List<CircuitWire>();
        private readonly List<RaycastResult> uiRaycastResults = new List<RaycastResult>();
        private GameObject boardRoot;
        private Collider boardSurfaceCollider;
        private CircuitPlaceableDefinition selectedPlaceable;
        private CircuitPort selectedPort;
        private CircuitPaletteUI palette;
        private EventSystem eventSystem;
        private bool wireMode;

        public int PlacedComponentCount
        {
            get
            {
                return placedComponents.Count;
            }
        }

        private void Awake()
        {
            if (boardPlacement == null) boardPlacement = FindAnyObjectByType<ARBoardPlacement>();
            if (boardPlacement == null)
            {
                Debug.LogError("CircuitBoardRuntime needs an ARBoardPlacement component.", this);
                enabled = false;
                return;
            }
            boardPlacement.BoardPlaced += HandleBoardPlaced;
            if (boardPlacement.PlacedBoard != null) HandleBoardPlaced(boardPlacement.PlacedBoard);
        }

        private void OnDestroy()
        {
            if (boardPlacement != null) boardPlacement.BoardPlaced -= HandleBoardPlaced;
        }

        private void Update()
        {
            for (int i = 0; i < wires.Count; i++) wires[i].RefreshSignal();
            if (boardRoot == null) return;
            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen == null) return;
            var touch = touchscreen.primaryTouch;
            if (touch.press.wasPressedThisFrame) HandleTouch(touch.position.ReadValue());
        }

        private void HandleBoardPlaced(GameObject placedBoard)
        {
            if (placedBoard == null || boardRoot != null) return;
            boardRoot = placedBoard;
            boardSurfaceCollider = FindBoardSurfaceCollider();
            palette = new GameObject("Circuit Palette UI").AddComponent<CircuitPaletteUI>();
            palette.Build(paletteItems);
            palette.PlaceRequested += SelectPlaceable;
            palette.WireRequested += WireButtonPressed;
            palette.ResetRequested += ResetCircuit;
            SetStatus("Select a part, then tap any clear spot on the board.");
            if (boardSurfaceCollider == null)
                Debug.LogError("Circuit board needs a non-trigger surface collider for free placement.", placedBoard);
        }

        private Collider FindBoardSurfaceCollider()
        {
            Collider rootCollider = boardRoot.GetComponent<Collider>();
            if (rootCollider != null && !rootCollider.isTrigger) return rootCollider;

            Collider[] candidates = boardRoot.GetComponentsInChildren<Collider>(true);
            Collider best = null;
            float largestFootprint = 0f;
            for (int i = 0; i < candidates.Length; i++)
            {
                Collider candidate = candidates[i];
                if (candidate == null || candidate.isTrigger) continue;
                Vector3 size = candidate.bounds.size;
                float footprint = size.x * size.z;
                if (footprint <= largestFootprint) continue;
                largestFootprint = footprint;
                best = candidate;
            }
            return best;
        }

        private void SelectPlaceable(CircuitPlaceableDefinition definition)
        {
            selectedPlaceable = definition;
            selectedPort = null;
            wireMode = false;
            SetStatus("Tap a clear spot on the board to place " + definition.displayName + ".");
        }

        private void WireButtonPressed()
        {
            wireMode = !wireMode;
            selectedPlaceable = null;
            selectedPort = null;
            SetStatus(wireMode ? "Tap an output port, then an input port." : "Select a part, then tap any clear board spot.");
        }

        private void ResetCircuit()
        {
            for (int i = 0; i < wires.Count; i++) if (wires[i] != null) Destroy(wires[i].gameObject);
            wires.Clear();
            for (int i = 0; i < placedComponents.Count; i++)
            {
                if (placedComponents[i] != null) Destroy(placedComponents[i]);
            }
            placedComponents.Clear();
            selectedPlaceable = null;
            selectedPort = null;
            wireMode = false;
            SetStatus("Circuit cleared. Select a part, then tap any clear board spot.");
        }

        private void HandleTouch(Vector2 screenPosition)
        {
            if (PointerIsOverUi(screenPosition)) return;
            Camera arCamera = Camera.main;
            if (arCamera == null) { SetStatus("AR camera was not found."); return; }
            Ray ray = arCamera.ScreenPointToRay(screenPosition);
            RaycastHit[] hits = Physics.RaycastAll(ray, 100.0f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            Array.Sort(hits, delegate(RaycastHit a, RaycastHit b) { return a.distance.CompareTo(b.distance); });

            for (int i = 0; i < hits.Length; i++)
            {
                Collider collider = hits[i].collider;
                CircuitPort port = collider.GetComponent<CircuitPort>();
                if (port != null && wireMode) { HandlePortTap(port); return; }

                if (selectedPlaceable != null)
                {
                    if (IsPlacedComponentCollider(collider))
                    {
                        SetStatus("That spot is occupied. Tap a clear area of the board.");
                        return;
                    }
                    if (IsBoardSurfaceHit(hits[i]))
                    {
                        PlaceSelectedComponent(hits[i].point);
                        return;
                    }
                    continue;
                }

                CircuitInputSwitch inputSwitch = collider.GetComponentInParent<CircuitInputSwitch>();
                if (inputSwitch != null && !wireMode && selectedPlaceable == null)
                {
                    inputSwitch.Toggle();
                    SetStatus("Input switch is " + (inputSwitch.Value ? "ON (1)." : "OFF (0)."));
                    return;
                }
                if (port != null) { SetStatus("Tap Wire, then connect an output port to an input port."); return; }
            }

            if (selectedPlaceable != null)
                SetStatus("Tap a clear spot on the board to place " + selectedPlaceable.displayName + ".");
            else if (wireMode)
                SetStatus(selectedPort == null ? "Tap an output port, then an input port." : "Tap the matching input or output port.");
        }

        private bool IsBoardSurfaceHit(RaycastHit hit)
        {
            if (boardSurfaceCollider == null || hit.collider != boardSurfaceCollider || boardRoot == null) return false;
            if (Vector3.Dot(hit.normal, boardRoot.transform.up) < 0.65f) return false;

            BoxCollider box = boardSurfaceCollider as BoxCollider;
            if (box == null) return true;
            Vector3 localPoint = box.transform.InverseTransformPoint(hit.point);
            Vector3 halfSize = box.size * 0.5f;
            float edgeMargin = Mathf.Max(componentEdgeMargin, componentScale * 0.5f);
            return Mathf.Abs(localPoint.x - box.center.x) <= halfSize.x - edgeMargin
                && Mathf.Abs(localPoint.z - box.center.z) <= halfSize.z - edgeMargin;
        }

        private bool IsPlacedComponentCollider(Collider collider)
        {
            if (collider == null) return false;
            for (int i = 0; i < placedComponents.Count; i++)
            {
                GameObject component = placedComponents[i];
                if (component == null) continue;
                Transform componentTransform = component.transform;
                if (collider.transform == componentTransform || collider.transform.IsChildOf(componentTransform)) return true;
            }
            return false;
        }

        private bool PointerIsOverUi(Vector2 screenPosition)
        {
            if (eventSystem == null) eventSystem = EventSystem.current;
            if (eventSystem == null) return false;
            PointerEventData pointerData = new PointerEventData(eventSystem);
            pointerData.position = screenPosition;
            uiRaycastResults.Clear();
            eventSystem.RaycastAll(pointerData, uiRaycastResults);
            return uiRaycastResults.Count > 0;
        }

        private void PlaceSelectedComponent(Vector3 surfacePoint)
        {
            if (selectedPlaceable == null || selectedPlaceable.prefab == null || boardRoot == null) return;
            Vector3 position = surfacePoint + boardRoot.transform.up * componentHeightOffset;
            GameObject instance = Instantiate(selectedPlaceable.prefab, position, boardRoot.transform.rotation, boardRoot.transform);
            instance.transform.localScale = Vector3.one * componentScale;
            instance.name = selectedPlaceable.displayName;
            ConfigureComponent(instance, selectedPlaceable);
            placedComponents.Add(instance);
            int portCount = AttachPorts(instance);
            selectedPlaceable = null;
            if (portCount == 0 && instance.GetComponent<CircuitInputSwitch>() == null)
                Debug.LogWarning(instance.name + " has no discoverable signal ports.", instance);
            SetStatus(instance.name + " placed. Tap a switch to toggle it, or choose Wire.");
        }

        private void ConfigureComponent(GameObject instance, CircuitPlaceableDefinition definition)
        {
            switch (definition.kind)
            {
                case CircuitPlaceableKind.LogicGate:
                    LogicGateBehaviour gate = instance.GetComponent<LogicGateBehaviour>();
                    if (gate == null) gate = instance.AddComponent<LogicGateBehaviour>();
                    gate.SetGateType(definition.gateType);
                    break;
                case CircuitPlaceableKind.HalfAdder:
                    if (instance.GetComponent<HalfAdderBehaviour>() == null) instance.AddComponent<HalfAdderBehaviour>();
                    break;
                case CircuitPlaceableKind.InputSwitch:
                    if (instance.GetComponent<CircuitInputSwitch>() == null) instance.AddComponent<CircuitInputSwitch>();
                    break;
                case CircuitPlaceableKind.OutputLed:
                    if (instance.GetComponent<CircuitOutputLed>() == null) instance.AddComponent<CircuitOutputLed>();
                    break;
                case CircuitPlaceableKind.ConnectionSocket:
                    if (instance.GetComponent<CircuitSignalRelay>() == null) instance.AddComponent<CircuitSignalRelay>();
                    break;
            }
        }

        private int AttachPorts(GameObject instance)
        {
            int count = 0;
            Transform[] children = instance.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                Transform child = children[i];
                if (!child.name.StartsWith("PORT_", StringComparison.Ordinal)) continue;
                SphereCollider sphere = child.GetComponent<SphereCollider>();
                if (sphere == null || !sphere.isTrigger) continue;
                sphere.radius = Mathf.Max(sphere.radius, minimumPortRadius);
                CircuitPort port = child.GetComponent<CircuitPort>();
                if (port == null) port = child.gameObject.AddComponent<CircuitPort>();
                port.Initialize(instance, child.name);
                count++;
            }
            return count;
        }

        private void HandlePortTap(CircuitPort port)
        {
            if (selectedPort == null)
            {
                selectedPort = port;
                SetStatus(port.Direction == CircuitPortDirection.Output
                    ? "Output selected. Now tap a free input port."
                    : "Input selected. Now tap an output port.");
                return;
            }
            if (selectedPort == port) { selectedPort = null; SetStatus("Port selection cleared."); return; }

            CircuitPort source = selectedPort.Direction == CircuitPortDirection.Output ? selectedPort : port;
            CircuitPort target = selectedPort.Direction == CircuitPortDirection.Input ? selectedPort : port;
            if (source.Direction != CircuitPortDirection.Output || target.Direction != CircuitPortDirection.Input)
            {
                selectedPort = port;
                SetStatus(port.Direction == CircuitPortDirection.Output
                    ? "Output selected. Now tap a free input port."
                    : "Input selected. Now tap an output port.");
                return;
            }
            if (source.OwnerObject == target.OwnerObject) { selectedPort = null; SetStatus("Choose ports on two different parts."); return; }
            for (int i = 0; i < wires.Count; i++)
            {
                if (wires[i] != null && wires[i].Target == target)
                { selectedPort = null; SetStatus("That input already has a wire. Use Reset to clear the circuit."); return; }
            }

            GameObject wireObject = new GameObject("Signal Wire " + (wires.Count + 1));
            wireObject.transform.SetParent(boardRoot.transform, false);
            CircuitWire wire = wireObject.AddComponent<CircuitWire>();
            wire.Initialize(source, target);
            wires.Add(wire);
            selectedPort = null;
            wireMode = false;
            SetStatus("Ports connected. Wire color shows the signal state.");
        }

        private void SetStatus(string message)
        {
            if (palette != null) palette.SetStatus(message);
        }
    }
}
