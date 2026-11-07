using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ARBoardPlacement : MonoBehaviour
{
    [SerializeField] private ARRaycastManager raycastManager;
    [SerializeField] private GameObject boardPrefab;
    private GameObject placedBoard;
    private static readonly List<ARRaycastHit> Hits = new List<ARRaycastHit>();

    public event Action<GameObject> BoardPlaced;
    public GameObject PlacedBoard { get { return placedBoard; } }

    private void Awake()
    {
        if (raycastManager == null) raycastManager = FindAnyObjectByType<ARRaycastManager>();
        if (raycastManager == null) Debug.LogError("ARBoardPlacement needs an active ARRaycastManager.", this);
        if (boardPrefab == null) Debug.LogError("ARBoardPlacement needs a board prefab.", this);
    }

    private void Update()
    {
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
            Pose pose = Hits[0].pose;
            placedBoard = Instantiate(boardPrefab, pose.position, pose.rotation);
            Action<GameObject> handlers = BoardPlaced;
            if (handlers != null) handlers(placedBoard);
        }
    }
}
