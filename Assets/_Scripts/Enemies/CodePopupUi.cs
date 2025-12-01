using System.Collections;
using UnityEngine;
using TMPro;

public class CodePopupUI : MonoBehaviour
{
    private static CodePopupUI _instance;
    public static CodePopupUI Instance
    {
        get
        {
            if (_instance == null)
            {
                // Prefer an existing instance in the scene
                _instance = FindObjectOfType<CodePopupUI>(true);
                if (_instance == null)
                {
                    var go = new GameObject("CodePopupUI");
                    _instance = go.AddComponent<CodePopupUI>();
                    DontDestroyOnLoad(go);
                }
            }
            return _instance;
        }
    }

    [Header("Target UI")]
    public TMP_Text subtitleText;

    [Header("Auto-find subtitle text")]
    public bool autoFindSubtitleByTag = true;
    public string subtitleTag = "CodeSubtitle";   // add this tag and put it on your TMP_Text
    public bool forceEnableForDuration = true;
    public float defaultSeconds = 5f;

    [Header("Debug")]
    public bool debugLogs = true;

    private Coroutine current;
    private bool prevActive;

    private void Awake()
    {
        // If another instance exists, keep the first one
        if (_instance != null && _instance != this)
        {
            if (debugLogs) Debug.Log("[CodePopupUI] Duplicate instance destroyed.");
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
        EnsureSubtitleBound();
    }

    private void OnEnable()
    {
        EnsureSubtitleBound();
    }

    private void EnsureSubtitleBound()
    {
        if (subtitleText != null) return;

        if (autoFindSubtitleByTag && !string.IsNullOrEmpty(subtitleTag))
        {
            try
            {
                var go = GameObject.FindWithTag(subtitleTag);
                if (go)
                {
                    subtitleText = go.GetComponent<TMP_Text>() ?? go.GetComponentInChildren<TMP_Text>(true);
                    if (debugLogs) Debug.Log("[CodePopupUI] Auto-bound subtitleText via tag '" + subtitleTag + "'");
                }
            }
            catch
            {
                // Tag might not exist; ignore
            }
        }
    }

    public void Show(string message, float seconds = -1f)
    {
        EnsureSubtitleBound();

        if (subtitleText == null)
        {
            Debug.Log("[CodePopupUI] No subtitleText assigned. Message: " + message);
            return;
        }
        if (current != null) StopCoroutine(current);
        float dur = seconds < 0 ? defaultSeconds : seconds;
        if (debugLogs) Debug.Log($"[CodePopupUI] Show '{message}' ({dur}s)");
        current = StartCoroutine(ShowRoutine(message, dur));
    }

    private IEnumerator ShowRoutine(string message, float seconds)
    {
        var targetGO = subtitleText.gameObject;
        var parentCanvas = subtitleText.GetComponentInParent<Canvas>(true);

        if (forceEnableForDuration)
        {
            if (parentCanvas && !parentCanvas.gameObject.activeSelf) parentCanvas.gameObject.SetActive(true);
            prevActive = targetGO.activeSelf;
            if (!prevActive) targetGO.SetActive(true);
        }

        subtitleText.text = message;
        yield return new WaitForSeconds(seconds);

        subtitleText.text = string.Empty;
        if (forceEnableForDuration && !prevActive)
            targetGO.SetActive(false);

        current = null;
        if (debugLogs) Debug.Log("[CodePopupUI] Hide");
    }
}
