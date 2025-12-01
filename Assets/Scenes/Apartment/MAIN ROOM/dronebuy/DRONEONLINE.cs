using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using DRONER.Managers;

[DisallowMultipleComponent]
public class DroneStatusDisplay : MonoBehaviour
{
    [Header("UI (assign one or leave empty to auto-find)")]
    public Text legacyText;
    public TMP_Text tmpText;

    [Header("Optional Auto-Bind (by tag or children)")]
    public string textTag = ""; // e.g. "DroneStatusText"

    [Header("Display Texts")]
    public string onlineText = "Drone Status: ONLINE";
    public string offlineText = "Drone Status: OFFLINE";

    [Header("Pulse Blink (constant checking)")]
    [Tooltip("Enable continuous pulse blink when idle.")]
    public bool enablePulseBlink = true;
    [Tooltip("Time (sec) the dash is visible or invisible each pulse cycle")]
    public float pulseBlinkInterval = 0.6f;

    [Header("Change Blink (on status change)")]
    [Tooltip("Number of quick dash blinks when the status changes")]
    public int changeBlinkCount = 3;
    [Tooltip("Time (sec) dash is visible/invisible each change blink")]
    public float changeBlinkInterval = 0.2f;

    private string currentBaseText;    // online or offline text
    private Coroutine pulseRoutine;
    private Coroutine changeRoutine;

    private void OnEnable()
    {
        TryBindText();
        HookEvents(true);
        RefreshDisplay();                  // show immediately
        StartCoroutine(RebindNextFrame()); // handles inactive-start canvases
    }

    private void OnDisable()
    {
        HookEvents(false);
        StopAllCoroutines();
    }

    private System.Collections.IEnumerator RebindNextFrame()
    {
        yield return null;
        TryBindText();
        RefreshDisplay();
    }

    private void HookEvents(bool subscribe)
    {
        if (subscribe)
        {
            if (TimeManager.Instance != null)
                TimeManager.Instance.OnDroneStatusChanged += HandleStatusChanged;

            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        else
        {
            if (TimeManager.Instance != null)
                TimeManager.Instance.OnDroneStatusChanged -= HandleStatusChanged;

            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TryBindText();
        RefreshDisplay();
    }

    private void HandleStatusChanged(bool _)
    {
        RefreshDisplay();
        PlayChangeBlink(); // play quick blink when status changes
    }

    private void TryBindText()
    {
        if (legacyText != null || tmpText != null) return;

        if (!string.IsNullOrEmpty(textTag))
        {
            var tagged = SafeFindWithTag(textTag);
            if (tagged)
            {
                legacyText = tagged.GetComponent<Text>() ?? tagged.GetComponentInChildren<Text>(true);
                tmpText = tagged.GetComponent<TMP_Text>() ?? tagged.GetComponentInChildren<TMP_Text>(true);
            }
        }

        if (legacyText == null) legacyText = GetComponentInChildren<Text>(true);
        if (tmpText == null) tmpText = GetComponentInChildren<TMP_Text>(true);

        if (legacyText == null && tmpText == null)
            Debug.LogWarning("[DroneStatusDisplay] No Text or TMP_Text found. Assign one or set a tag.", this);
    }

    private GameObject SafeFindWithTag(string tag)
    {
        try { return string.IsNullOrEmpty(tag) ? null : GameObject.FindWithTag(tag); }
        catch { return null; }
    }

    private void SetText(string value)
    {
        if (legacyText != null) legacyText.text = value;
        if (tmpText != null) tmpText.text = value;
    }

    private void RefreshDisplay()
    {
        if (TimeManager.Instance == null)
        {
            currentBaseText = "Drone Status: (no TimeManager)";
            SetText(currentBaseText);
            return;
        }

        bool isOnline = TimeManager.Instance.DRONESTATUS;
        currentBaseText = isOnline ? onlineText : offlineText;

        SetText(currentBaseText);

        // Restart pulse after updating
        if (enablePulseBlink)
            StartPulseBlink();
    }

    private void StartPulseBlink()
    {
        if (pulseRoutine != null)
            StopCoroutine(pulseRoutine);
        pulseRoutine = StartCoroutine(PulseBlink());
    }

    private System.Collections.IEnumerator PulseBlink()
    {
        while (true)
        {
            SetText(currentBaseText + " -");
            yield return new WaitForSeconds(pulseBlinkInterval);
            SetText(currentBaseText);
            yield return new WaitForSeconds(pulseBlinkInterval);
        }
    }

    private void PlayChangeBlink()
    {
        if (changeRoutine != null)
            StopCoroutine(changeRoutine);

        changeRoutine = StartCoroutine(ChangeBlink());
    }

    private System.Collections.IEnumerator ChangeBlink()
    {
        // Temporarily override pulse blink
        if (pulseRoutine != null)
        {
            StopCoroutine(pulseRoutine);
            pulseRoutine = null;
        }

        for (int i = 0; i < changeBlinkCount; i++)
        {
            SetText(currentBaseText + " -");
            yield return new WaitForSeconds(changeBlinkInterval);
            SetText(currentBaseText);
            yield return new WaitForSeconds(changeBlinkInterval);
        }

        // Resume continuous pulse after quick blink
        if (enablePulseBlink)
            StartPulseBlink();

        changeRoutine = null;
    }
}
