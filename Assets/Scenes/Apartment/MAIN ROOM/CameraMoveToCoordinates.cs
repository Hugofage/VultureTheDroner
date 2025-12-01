using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class CameraMoveToCoordinates : MonoBehaviour
{
    [Header("Camera & Target")]
    public Camera mainCamera;
    public Vector3 targetPosition;
    public Vector3 targetRotationEuler;
    public float moveSpeed = 5f;
    public bool moveOnClick = true;

    [Header("UI Blocking (optional)")]
    [Tooltip("Only UI under this root will block world clicks. Assign your Pause/Menu canvas root here.")]
    public GameObject uiRootToBlock;
    [Tooltip("If true, only UI elements that have (or are under) a BlocksWorldInput component will block.")]
    public bool requireBlockingMarker = false;
    [Tooltip("Log which UI objects are being hit by the pointer.")]
    public bool debugUIHits = false;

    private bool isMoving = false;
    private Vector3 startPosition;
    private Quaternion startRotation;
    private Quaternion targetRotation;
    private float journeyProgress = 0f;

    private StrictGridCameraMovement gridScript;

    // Public read-only property to check if camera is moving
    public bool IsMoving => isMoving;

    void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null)
        {
            Debug.LogError("Main Camera not assigned and no Camera.main found!");
            return;
        }

        gridScript = mainCamera.GetComponent<StrictGridCameraMovement>();
        targetRotation = Quaternion.Euler(targetRotationEuler);
    }

    void OnMouseDown()
    {
        // Ignore clicks if they land on blocking UI (under the specified root, if any)
        if (IsPointerOverBlockingUI(uiRootToBlock, requireBlockingMarker, debugUIHits))
            return;

        if (moveOnClick && !isMoving)
            StartMovement();
    }

    // Public method to start camera movement
    public void StartMovement()
    {
        if (isMoving) return;

        if (gridScript != null)
            gridScript.enabled = false;

        startPosition = mainCamera.transform.position;
        startRotation = mainCamera.transform.rotation;
        targetRotation = Quaternion.Euler(targetRotationEuler);
        journeyProgress = 0f;
        isMoving = true;
    }

    // Public method to re-enable the grid movement manually
    public void ReEnableGridMovement()
    {
        if (gridScript != null)
            gridScript.enabled = true;
    }

    void Update()
    {
        if (!isMoving) return;

        journeyProgress += Time.deltaTime * moveSpeed;

        mainCamera.transform.position = Vector3.Lerp(startPosition, targetPosition, journeyProgress);
        mainCamera.transform.rotation = Quaternion.Slerp(startRotation, targetRotation, journeyProgress);

        if (journeyProgress >= 1f)
        {
            mainCamera.transform.position = targetPosition;
            mainCamera.transform.rotation = targetRotation;

            isMoving = false;
            journeyProgress = 0f;

            // Automatically re-enable strict grid movement
            ReEnableGridMovement();
        }
    }

    // ---------- UI guard helpers ----------
    private static readonly List<RaycastResult> _uiHits = new List<RaycastResult>();

    /// <summary>
    /// Returns true iff the pointer is over UI that should block world input.
    /// - If uiRoot is provided and inactive, returns false (no block).
    /// - If requireMarker is true, only elements with BlocksWorldInput (on self/parent) will block.
    /// </summary>
    public static bool IsPointerOverBlockingUI(GameObject uiRoot, bool requireMarker, bool debug)
    {
        // If a specific UI root is provided but not active, it can't block.
        if (uiRoot != null && !uiRoot.activeInHierarchy)
            return false;

        if (EventSystem.current == null)
            return false;

        // Mouse position (desktop). If you need touch support, change to first touch position when touchCount > 0.
        var data = new PointerEventData(EventSystem.current) { position = Input.mousePosition };

        _uiHits.Clear();
        EventSystem.current.RaycastAll(data, _uiHits);

        if (debug)
        {
            if (_uiHits.Count == 0)
            {
                Debug.Log("UI check: no UI under pointer.");
            }
            else
            {
                foreach (var hit in _uiHits)
                    Debug.Log($"UI check hit: {GetHierarchyPath(hit.gameObject)}");
            }
        }

        if (_uiHits.Count == 0)
            return false;

        foreach (var hit in _uiHits)
        {
            var go = hit.gameObject;

            // If a specific UI root is provided, ignore hits outside it.
            if (uiRoot != null && !go.transform.IsChildOf(uiRoot.transform))
                continue;

            // If we require a marker, check for it on self or parents.
            if (requireMarker && go.GetComponentInParent<BlocksWorldInput>(true) == null)
                continue;

            // This hit qualifies as a blocker.
            return true;
        }

        return false;
    }

    private static string GetHierarchyPath(GameObject go)
    {
        var path = go.name;
        Transform p = go.transform.parent;
        while (p != null) { path = p.name + "/" + path; p = p.parent; }
        return path;
    }
}
