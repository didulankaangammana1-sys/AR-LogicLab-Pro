using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ARBoardPlacement : MonoBehaviour
{
    [SerializeField] private ARRaycastManager raycastManager;
    [SerializeField] private GameObject boardPrefab;
    [SerializeField, Min(0.1f)] private float boardScale = 0.3f;
    [SerializeField] private Vector2 minimumPlaneSize = new Vector2(0.6f, 0.6f);
    [SerializeField, Min(0f)] private float minimumPlaneArea = 0.36f;
    [SerializeField, Min(0.5f)] private float maximumPlaneDistance = 4.0f;

    private GameObject placedBoard;
    private Text placementHint;
    private float hintResetTime;
    private static readonly List<ARRaycastHit> Hits = new List<ARRaycastHit>();
    private const string ScanHint = "Move your phone slowly over a flat, well-lit surface, then tap to place the board.";
    private const string NoSurfaceHint = "No stable tabletop found. Scan a larger, flat surface and tap again.";

    public event Action<GameObject> BoardPlaced;
    public GameObject PlacedBoard { get { return placedBoard; } }

    private void Awake()
    {
        if (raycastManager == null) raycastManager = FindAnyObjectByType<ARRaycastManager>();
        if (raycastManager == null) Debug.LogError("ARBoardPlacement needs an active ARRaycastManager.", this);
        if (boardPrefab == null) Debug.LogError("ARBoardPlacement needs a board prefab.", this);
        CreatePlacementHint();
    }

    private void Update()
    {
        if (placementHint != null && hintResetTime > 0f && Time.unscaledTime >= hintResetTime)
        {
            placementHint.text = ScanHint;
            hintResetTime = 0f;
        }

        if (placedBoard != null || raycastManager == null || boardPrefab == null) return;
        Touchscreen touchscreen = Touchscreen.current;
        if (touchscreen == null) return;
        var touch = touchscreen.primaryTouch;
        if (!touch.press.wasPressedThisFrame) return;

        int pointerId = touch.touchId.ReadValue();
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(pointerId)) return;
        Vector2 screenPosition = touch.position.ReadValue();
        if (raycastManager.Raycast(screenPosition, Hits, TrackableType.PlaneWithinPolygon))
        {
            Camera arCamera = Camera.main;
            for (int i = 0; i < Hits.Count; i++)
            {
                ARPlane plane = Hits[i].trackable as ARPlane;
                if (!IsUsablePlacementPlane(plane)) continue;
                if (arCamera != null && Vector3.Distance(arCamera.transform.position, Hits[i].pose.position) > maximumPlaneDistance)
                    continue;

                PlaceBoard(Hits[i].pose);
                return;
            }
        }

        ShowNoSurfaceHint();
    }

    private bool IsUsablePlacementPlane(ARPlane plane)
    {
        if (plane == null || plane.trackingState != TrackingState.Tracking
            || plane.alignment != PlaneAlignment.HorizontalUp || plane.subsumedBy != null)
            return false;

        Vector2 size = plane.size;
        return size.x >= minimumPlaneSize.x && size.y >= minimumPlaneSize.y
            && size.x * size.y >= minimumPlaneArea;
    }

    private void PlaceBoard(Pose pose)
    {
        placedBoard = Instantiate(boardPrefab, pose.position, pose.rotation);
        placedBoard.transform.localScale = Vector3.one * boardScale;
        if (placementHint != null) Destroy(placementHint.canvas.gameObject);

        Action<GameObject> handlers = BoardPlaced;
        if (handlers != null) handlers(placedBoard);
    }

    private void ShowNoSurfaceHint()
    {
        if (placementHint == null) return;
        placementHint.text = NoSurfaceHint;
        hintResetTime = Time.unscaledTime + 4f;
    }

    private void CreatePlacementHint()
    {
        GameObject canvasObject = new GameObject("AR Placement Guidance", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panel = new GameObject("Placement Hint Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.06f, 1f);
        panelRect.anchorMax = new Vector2(0.94f, 1f);
        panelRect.pivot = new Vector2(0.5f, 1f);
        panelRect.sizeDelta = new Vector2(0f, 108f);
        panelRect.anchoredPosition = new Vector2(0f, -72f);
        Image panelImage = panel.GetComponent<Image>();
        panelImage.color = new Color(0.015f, 0.035f, 0.075f, 0.88f);
        panelImage.raycastTarget = false;

        GameObject textObject = new GameObject("Placement Hint", typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(panel.transform, false);
        placementHint = textObject.GetComponent<Text>();
        placementHint.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        placementHint.fontSize = 24;
        placementHint.alignment = TextAnchor.MiddleCenter;
        placementHint.color = Color.white;
        placementHint.horizontalOverflow = HorizontalWrapMode.Wrap;
        placementHint.verticalOverflow = VerticalWrapMode.Truncate;
        placementHint.raycastTarget = false;
        placementHint.text = ScanHint;

        RectTransform textRect = placementHint.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(18f, 10f);
        textRect.offsetMax = new Vector2(-18f, -10f);
    }
}
