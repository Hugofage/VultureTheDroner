using System;
using UnityEngine;
using TMPro;

/// <summary>
/// Shows a one-time (per save) subtitle when the active Camera ENTERS or EXITS a Collider.
/// Uses Collider.ClosestPoint to detect inside/outside (no Rigidbody/IsTrigger required).
/// Persists per save slot & generation (same scheme as SubtitleTrigger).
/// </summary>
public class CameraZoneSubtitleOnce : MonoBehaviour
{
    // -------- Zone / Camera --------
    [Header("Zone & Camera")]
    [Tooltip("Collider that defines the zone. If empty, uses a Collider on this GameObject.")]
    [SerializeField] private Collider zone;

    [Tooltip("Camera to track. If empty, uses Camera.main at runtime.")]
    [SerializeField] private Camera targetCamera;

    public enum CameraMatchMode { None, MainCameraTag, HasCameraComponent }
    [Tooltip("Optional extra check to ensure the tracked object really is a camera.")]
    [SerializeField] private CameraMatchMode cameraMatch = CameraMatchMode.MainCameraTag;

    // -------- Events to fire --------
    [Header("When to fire")]
    [SerializeField] private bool fireOnEnter = true;
    [SerializeField] private bool fireOnExit = false;

    // -------- One-time gating --------
    [Header("One-time per save")]
    [Tooltip("Unique key for this zone/event (e.g., 'BergsnasLobby_Intro').")]
    [SerializeField] private string counterKey = "MyCameraZone";
    [Tooltip("PlayerPrefs key set by your TimeManager for the active slot.")]
    [SerializeField] private string currentSlotPrefsKey = "CurrentSaveSlot";
    [Tooltip("Fallback slot if the current slot key is missing.")]
    [SerializeField] private string defaultSlot = "Save1";
    [Tooltip("We read <slot> + this suffix to get generation so counters reset on New Game.")]
    [SerializeField] private string generationSuffix = "_SpawnGen";
    [Tooltip("If ON, the first triggered event (enter or exit) will consume the one-time gate. If OFF, enter/exit track separately.")]
    [SerializeField] private bool singleGateForBoth = true;

    // -------- What to show --------
    [Header("Subtitle (set in Inspector)")]
    [TextArea(2, 5)][SerializeField] private string enterText = "You step into the area…";
    [SerializeField] private float enterDuration = 3f;
    [SerializeField] private string enterHexColor = "#FFFF00";

    [TextArea(2, 5)][SerializeField] private string exitText = "You leave the area…";
    [SerializeField] private float exitDuration = 3f;
    [SerializeField] private string exitHexColor = "#FFFF00";

    // -------- Render target --------
    [Header("Render Target")]
    [Tooltip("Tag of the TextMeshPro text used for thought subtitles in each scene.")]
    [SerializeField] private string thoughtSubtitleTag = "ThoughtSubtitleText";
    [Tooltip("If another subtitle is already showing, replace it immediately.")]
    [SerializeField] private bool replaceIfBusy = true;
    [Tooltip("Use unscaled time for display duration (so it still hides if game is paused).")]
    [SerializeField] private bool useUnscaledTime = true;

    // -------- Tuning --------
    [Header("Detection Tuning")]
    [Tooltip("Sqr distance threshold to treat ClosestPoint == cameraPos as 'inside'.")]
    [SerializeField] private float insideEpsilonSqr = 0.0001f;

    // -------- Runtime --------
    private TMP_Text cachedText;
    private Coroutine showRoutine;
    private bool wasInside;
    private bool gateUsedEnter; // if singleGateForBoth==false these track separately
    private bool gateUsedExit;

    private void Awake()
    {
        if (zone == null) zone = GetComponent<Collider>();
        if (targetCamera == null) targetCamera = Camera.main;

        if (zone == null) Debug.LogError($"[{nameof(CameraZoneSubtitleOnce)}] No Collider assigned or found.", this);
        if (targetCamera == null) Debug.LogError($"[{nameof(CameraZoneSubtitleOnce)}] No Camera assigned and Camera.main not found.", this);

        // Initialize gates from PlayerPrefs
        LoadGates();

        // Initialize state so we don't fire on first frame
        wasInside = IsInside();
    }

    private void Update()
    {
        if (zone == null || targetCamera == null) return;
        if (!PassesCameraFilter(targetCamera.gameObject)) return;

        bool isInside = IsInside();
        if (isInside != wasInside)
        {
            if (isInside && fireOnEnter) TryFire(EventType.Enter);
            else if (!isInside && fireOnExit) TryFire(EventType.Exit);

            wasInside = isInside;
        }
    }

    // -------- Enter/Exit handling with one-time gating --------
    private enum EventType { Enter, Exit }

    private void TryFire(EventType type)
    {
        // Check gate
        if (singleGateForBoth)
        {
            if (GetGate("Both")) return; // already used
            // consume and save
            SetGate("Both", true);
            SaveGates();
        }
        else
        {
            if (type == EventType.Enter && GetGate("Enter")) return;
            if (type == EventType.Exit && GetGate("Exit")) return;

            if (type == EventType.Enter) SetGate("Enter", true);
            else SetGate("Exit", true);
            SaveGates();
        }

        // Show subtitle
        if (type == EventType.Enter) Show(enterText, enterDuration, enterHexColor);
        else Show(exitText, exitDuration, exitHexColor);
    }

    // -------- Persistence (slot + generation aware) --------
    private string BuildBaseKey()
    {
        string slot = PlayerPrefs.GetString(currentSlotPrefsKey, defaultSlot);
        int gen = PlayerPrefs.GetInt(slot + generationSuffix, 0);
        return $"{slot}:gen:{gen}:CamZoneOnce:{counterKey}";
    }

    private void LoadGates()
    {
        string baseKey = BuildBaseKey();
        if (singleGateForBoth)
        {
            bool used = PlayerPrefs.GetInt(baseKey + ":Both", 0) != 0;
            gateUsedEnter = gateUsedExit = used;
        }
        else
        {
            gateUsedEnter = PlayerPrefs.GetInt(baseKey + ":Enter", 0) != 0;
            gateUsedExit = PlayerPrefs.GetInt(baseKey + ":Exit", 0) != 0;
        }
    }

    private void SaveGates()
    {
        string baseKey = BuildBaseKey();
        if (singleGateForBoth)
        {
            PlayerPrefs.SetInt(baseKey + ":Both", gateUsedEnter || gateUsedExit ? 1 : 0);
        }
        else
        {
            PlayerPrefs.SetInt(baseKey + ":Enter", gateUsedEnter ? 1 : 0);
            PlayerPrefs.SetInt(baseKey + ":Exit", gateUsedExit ? 1 : 0);
        }
        PlayerPrefs.Save();
    }

    private bool GetGate(string which)
    {
        if (singleGateForBoth) return gateUsedEnter || gateUsedExit;
        if (which == "Enter") return gateUsedEnter;
        if (which == "Exit") return gateUsedExit;
        return false;
    }

    private void SetGate(string which, bool value)
    {
        if (singleGateForBoth) { gateUsedEnter = gateUsedExit = value; return; }
        if (which == "Enter") gateUsedEnter = value;
        else gateUsedExit = value;
    }

    // -------- TMP resolve & show --------
    private TMP_Text ResolveText()
    {
        if (cachedText != null) return cachedText;

        GameObject go = null;
        if (!string.IsNullOrEmpty(thoughtSubtitleTag))
        {
            try { go = GameObject.FindWithTag(thoughtSubtitleTag); }
            catch { go = null; } // tag might not exist yet
        }

        if (go != null)
            cachedText = go.GetComponent<TMP_Text>() ?? go.GetComponentInChildren<TMP_Text>(true);

        return cachedText;
    }

    private void Show(string text, float duration, string hexColor)
    {
        var t = ResolveText();
        if (t == null)
        {
            Debug.LogWarning($"[{nameof(CameraZoneSubtitleOnce)}] No TMP_Text found. Add a TextMeshPro object and tag it '{thoughtSubtitleTag}'.");
            return;
        }

        if (!ColorUtility.TryParseHtmlString(string.IsNullOrWhiteSpace(hexColor) ? "#FFFF00" : hexColor, out var color))
            color = Color.yellow;

        if (showRoutine != null && replaceIfBusy)
        {
            StopCoroutine(showRoutine);
            showRoutine = null;
        }

        showRoutine = StartCoroutine(Co_Show(t, text, color, Mathf.Max(0f, duration)));
    }

    private System.Collections.IEnumerator Co_Show(TMP_Text t, string text, Color color, float duration)
    {
        t.color = color;
        t.text = text;

        if (useUnscaledTime)
        {
            float end = Time.unscaledTime + duration;
            while (Time.unscaledTime < end) yield return null;
        }
        else
        {
            float end = Time.time + duration;
            while (Time.time < end) yield return null;
        }

        if (t != null) t.text = "";
        showRoutine = null;
    }

    // -------- Inside/Outside detection --------
    private bool IsInside()
    {
        Vector3 camPos = targetCamera.transform.position;
        Vector3 closest = zone.ClosestPoint(camPos);
        return (camPos - closest).sqrMagnitude <= insideEpsilonSqr;
    }

    private bool PassesCameraFilter(GameObject go)
    {
        switch (cameraMatch)
        {
            case CameraMatchMode.None: return true;
            case CameraMatchMode.MainCameraTag: return go.CompareTag("MainCamera");
            case CameraMatchMode.HasCameraComponent:
                return go.GetComponent<Camera>() != null || go.GetComponentInParent<Camera>() != null;
            default: return true;
        }
    }
}
