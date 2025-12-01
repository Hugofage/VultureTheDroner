using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;

[RequireComponent(typeof(AudioSource))]
public class ClickSoundPlayer : MonoBehaviour
{
    [Header("Audio Settings")]
    public AudioClip clickSound;                 // The sound to play
    public bool playWhileHeld = false;           // If true, plays sound while held
    public bool resumeFromLastPosition = false;  // If true, resumes where it left off
    public bool loopContinuously = true;         // If true, loops smoothly while held
    public float loopInterval = 0.2f;            // Interval for one-shot mode

    [Header("UI Blocking (optional)")]
    [Tooltip("Only UI under this root will block clicks. Assign your Pause/Menu canvas root here.")]
    public GameObject uiRootToBlock;
    [Tooltip("If true, only UI under a BlocksWorldInput marker will block.")]
    public bool requireBlockingMarker = false;
    [Tooltip("Log which UI objects are being hit by the pointer.")]
    public bool debugUIHits = false;

    private AudioSource audioSource;
    private bool isHolding = false;
    private float nextPlayTime = 0f;
    private float savedPlaybackPosition = 0f;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
    }

    void OnMouseDown()
    {
        // --- Same guard logic as your first script ---
        if (IsPointerOverBlockingUI(uiRootToBlock, requireBlockingMarker, debugUIHits))
            return;

        if (!playWhileHeld)
        {
            PlaySoundOnce();
        }
        else
        {
            isHolding = true;

            if (loopContinuously)
            {
                audioSource.clip = clickSound;
                audioSource.loop = true;

                if (resumeFromLastPosition && savedPlaybackPosition > 0f)
                    audioSource.time = Mathf.Min(savedPlaybackPosition, clickSound.length);
                else
                    audioSource.time = 0f;

                audioSource.Play();
            }
            else
            {
                nextPlayTime = Time.time;
            }
        }
    }

    void OnMouseUp()
    {
        // Optional: keep the same guard here too (matches your first script’s behavior)
        if (IsPointerOverBlockingUI(uiRootToBlock, requireBlockingMarker, debugUIHits))
            return;

        if (playWhileHeld)
        {
            isHolding = false;

            if (loopContinuously)
            {
                savedPlaybackPosition = audioSource.time;
                audioSource.Stop();
                audioSource.loop = false;
                audioSource.clip = null;
            }
        }
    }

    void Update()
    {
        if (playWhileHeld && !loopContinuously && isHolding && Time.time >= nextPlayTime)
        {
            PlaySoundOnce();
            nextPlayTime = Time.time + loopInterval;
        }
    }

    private void PlaySoundOnce()
    {
        if (clickSound != null)
        {
            audioSource.PlayOneShot(clickSound);
        }
        else
        {
            Debug.LogWarning("No AudioClip assigned to ClickSoundPlayer on " + gameObject.name);
        }
    }

    // ---------- UI guard helpers (same logic as your first script) ----------
    private static readonly List<RaycastResult> _uiHits = new List<RaycastResult>();

    /// Returns true iff the pointer is over UI that should block input.
    /// - If uiRoot is provided and inactive, returns false (no block).
    /// - If requireMarker is true, only elements with BlocksWorldInput (on self/parent) will block.
    public static bool IsPointerOverBlockingUI(GameObject uiRoot, bool requireMarker, bool debug)
    {
        // If a specific UI root is provided but not active, it can't block.
        if (uiRoot != null && !uiRoot.activeInHierarchy)
            return false;

        if (EventSystem.current == null)
            return false;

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
