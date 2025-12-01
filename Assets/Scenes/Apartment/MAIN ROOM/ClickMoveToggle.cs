using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class ClickMoveRotateDisableScript : MonoBehaviour
{
    [Header("Target Transform")]
    public Vector3 targetPosition = new Vector3(0, 1, 0);
    public Vector3 targetRotationEuler = new Vector3(0, 90, 0);

    [Header("Script to Disable/Enable")]
    public MonoBehaviour scriptToToggle;

    [Header("UI Blocking")]
    [Tooltip("Only UI under this root will block clicks. Assign your Pause/Menu canvas root here.")]
    public GameObject uiRootToBlock;
    [Tooltip("If true, only UI with (or under) a BlocksWorldInput component will block clicks.")]
    public bool requireBlockingMarker = true;
    [Tooltip("Log which UI objects are being hit by the pointer.")]
    public bool debugUIHits = false;

    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private bool isMoved = false;

    void Start()
    {
        originalPosition = transform.position;
        originalRotation = transform.rotation;

        if (scriptToToggle == null)
            Debug.LogWarning("No script assigned to 'Script To Toggle' on " + gameObject.name);

        if (!TryGetComponent<Collider>(out _))
            Debug.LogWarning("No Collider found on this GameObject. Add one to detect clicks.");
    }

    void Update()
    {
        HandleClick();
        HandleEscape();
    }

    void HandleClick()
    {
        if (Input.GetMouseButtonDown(0)) // Left-click
        {
            // ⛔ Block clicks when UI (under uiRootToBlock) is under the pointer
            if (IsPointerOverBlockingUI(uiRootToBlock, requireBlockingMarker, debugUIHits))
                return;

            Camera cam = Camera.main;
            if (cam == null) return; // Safety check

            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                if (hit.transform == transform && !isMoved)
                    MoveToTarget();
            }
        }
    }

    void HandleEscape()
    {
        if (isMoved && Input.GetKeyDown(KeyCode.Backspace))
            ReturnToOriginal();
    }

    void MoveToTarget()
    {
        transform.position = targetPosition;
        transform.rotation = Quaternion.Euler(targetRotationEuler);

        if (scriptToToggle != null)
            scriptToToggle.enabled = false;

        isMoved = true;
        Debug.Log($"{gameObject.name} moved to target position and rotation.");
    }

    void ReturnToOriginal()
    {
        transform.position = originalPosition;
        transform.rotation = originalRotation;

        if (scriptToToggle != null)
            scriptToToggle.enabled = true;

        isMoved = false;
        Debug.Log($"{gameObject.name} returned to original position and rotation.");
    }

    // ---------- UI guard helpers ----------
    private static readonly List<RaycastResult> _uiHits = new List<RaycastResult>();

    /// <summary>
    /// True iff the pointer is over UI that should block world clicks.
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

        var data = new PointerEventData(EventSystem.current)
        {
            position = Input.mousePosition
        };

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
