using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Add to any GameObject that should show a “thought subtitle” when an action happens.
/// • Choose the triggering Action in the Inspector (button click, UI pointer click, 3D mouse, collision, trigger, manual).
/// • Add multiple Rules: show different text on specific counts (1st time, 5th time, etc).
/// • Counts persist across saves and auto-reset on New Game (keyed by CurrentSaveSlot + "<slot>_SpawnGen").
/// • Resolves a TextMeshPro target by tag per scene (default "ThoughtSubtitleText").
/// </summary>
public class SubtitleTrigger : MonoBehaviour, IPointerClickHandler
{
    // ---------- Action selection ----------
    public enum TriggerAction
    {
        ManualOnly,     // call Trigger() yourself
        UIButtonClick,  // auto wires Button.onClick on same GO
        UIPointerClick, // IPointerClickHandler
        MouseDown3D,    // requires Collider
        CollisionEnter, // physics collision
        TriggerEnter    // physics trigger
    }

    [Header("When should it fire?")]
    [Tooltip("How this component detects the event to trigger.")]
    [SerializeField] private TriggerAction action = TriggerAction.ManualOnly;

    [Tooltip("Only used for CollisionEnter/TriggerEnter. If set, only fire when the other object has this tag.")]
    [SerializeField] private string requiredOtherTag = "";

    // ---------- Identity / storage ----------
    [Header("Identity & Storage")]
    [Tooltip("Unique name for this event/click (e.g. 'ClickedLaptopIcon', 'OpenedFridge').")]
    [SerializeField] private string counterKey = "MyUniqueEvent";

    [Tooltip("PlayerPrefs key set by your TimeManager for the active slot.")]
    [SerializeField] private string currentSlotPrefsKey = "CurrentSaveSlot";

    [Tooltip("Fallback slot if the current slot key is missing.")]
    [SerializeField] private string defaultSlot = "Save1";

    [Tooltip("We read <slot> + this suffix to get generation so counters reset on New Game.")]
    [SerializeField] private string generationSuffix = "_SpawnGen";

    // ---------- Render target ----------
    [Header("Where to render")]
    [Tooltip("Tag of the TextMeshPro text used for thought subtitles in each scene.")]
    [SerializeField] private string thoughtSubtitleTag = "ThoughtSubtitleText";

    // ---------- Rules ----------
    [Header("Rules (fires when total count == On Count)")]
    [SerializeField]
    private List<Rule> rules = new List<Rule>()
    {
        new Rule { onCount = 1, text = "Hmm…", duration = 3f, hexColor = "#FFFF00" },
        // Example:
        // new Rule { onCount = 5, text = "I keep clicking this…", duration = 3f, hexColor = "#FFFF00" },
    };

    // ---------- Behavior ----------
    [Header("Behavior")]
    [Tooltip("If another subtitle is already showing, replace it immediately.")]
    [SerializeField] private bool replaceIfBusy = true;

    [Tooltip("Use unscaled time for display duration (so it still hides if game is paused).")]
    [SerializeField] private bool useUnscaledTime = true;

    // ---------- Runtime ----------
    private TMP_Text cachedText;
    private Coroutine showRoutine;
    private int cachedCount = -1;

    [Serializable]
    public class Rule
    {
        [Tooltip("When the TOTAL count becomes exactly this value, show the text.")]
        public int onCount = 1;

        [TextArea(2, 5)]
        public string text = "";

        [Tooltip("Seconds to keep the text visible.")]
        public float duration = 3f;

        [Tooltip("HTML hex color (e.g., #FFFF00). Defaults to yellow if empty/invalid.")]
        public string hexColor = "#FFFF00";
    }

    // ---------- Unity lifecycle ----------
    private void Awake()
    {
        // Cache current count
        cachedCount = PlayerPrefs.GetInt(BuildCountKey(), 0);

        // Optional auto-wire for UIButtonClick
        if (action == TriggerAction.UIButtonClick)
        {
            var btn = GetComponent<Button>();
            if (btn != null)
                btn.onClick.AddListener(Trigger);
            else
                Debug.LogWarning($"[SubtitleTrigger] {name}: Action is UIButtonClick, but no Button found on this GameObject.");
        }
    }

    // ---------- Public API ----------
    /// <summary>Call this manually if Action is ManualOnly, or from other scripts/UnityEvents.</summary>
    public void Trigger()
    {
        string key = BuildCountKey();
        int count = PlayerPrefs.GetInt(key, 0) + 1;
        PlayerPrefs.SetInt(key, count);
        PlayerPrefs.Save();

        cachedCount = count;

        // Fire matching rule for this exact count
        for (int i = 0; i < rules.Count; i++)
        {
            var r = rules[i];
            if (r != null && r.onCount == count)
            {
                Show(r.text, r.duration, r.hexColor);
                break; // one rule per count
            }
        }
    }

    /// <summary>Get the current total count (after the last Trigger).</summary>
    public int GetCurrentCount()
    {
        if (cachedCount >= 0) return cachedCount;
        cachedCount = PlayerPrefs.GetInt(BuildCountKey(), 0);
        return cachedCount;
    }

    /// <summary>Force-set the current count (debug/testing).</summary>
    public void SetCurrentCount(int value)
    {
        value = Mathf.Max(0, value);
        PlayerPrefs.SetInt(BuildCountKey(), value);
        PlayerPrefs.Save();
        cachedCount = value;
    }

    /// <summary>Force-show a line (ignores rules/counter).</summary>
    public void ShowDirect(string text, float duration = 3f, string hexColor = "#FFFF00")
    {
        Show(text, duration, hexColor);
    }

    // ---------- Interface / event hooks ----------
    // UI pointer click path
    public void OnPointerClick(PointerEventData eventData)
    {
        if (action == TriggerAction.UIPointerClick)
            Trigger();
    }

    // 3D mouse click path
    private void OnMouseDown()
    {
        if (action == TriggerAction.MouseDown3D)
            Trigger();
    }

    // Physics collision path
    private void OnCollisionEnter(Collision other)
    {
        if (action != TriggerAction.CollisionEnter) return;
        if (!string.IsNullOrEmpty(requiredOtherTag) && !other.collider.CompareTag(requiredOtherTag)) return;
        Trigger();
    }

    // Physics trigger path
    private void OnTriggerEnter(Collider other)
    {
        if (action != TriggerAction.TriggerEnter) return;
        if (!string.IsNullOrEmpty(requiredOtherTag) && !other.CompareTag(requiredOtherTag)) return;
        Trigger();
    }

    // ---------- Internals ----------
    private string BuildCountKey()
    {
        string slot = PlayerPrefs.GetString(currentSlotPrefsKey, defaultSlot);
        int gen = PlayerPrefs.GetInt(slot + generationSuffix, 0); // bumped by TimeManager.NewGameReset()
        return $"{slot}:gen:{gen}:SubCounter:{counterKey}";
    }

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
            Debug.LogWarning("[SubtitleTrigger] No TMP_Text found. Add a TextMeshPro object and tag it 'ThoughtSubtitleText'.");
            return;
        }

        // Default to yellow if hex is empty/invalid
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
}
