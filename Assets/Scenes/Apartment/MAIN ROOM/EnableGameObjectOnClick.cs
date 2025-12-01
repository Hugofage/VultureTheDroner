using UnityEngine;
using float_oat.Desktop90;

public class EnableGameObjectOnClick : MonoBehaviour
{
    [Header("Target Object (any GameObject)")]
    public GameObject targetObject;

    [Header("Enable Delay (seconds)")]
    public float delay = 0f;

    [Header("Desktop90 Window Handling")]
    [Tooltip("If true, will use WindowController methods for Desktop90 windows")]
    public bool useWindowController = true;

    [Header("Single Click Settings")]
    [Tooltip("If true, will ignore clicks after the first successful click per enable")]
    public bool oneTimeUseOnly = false;

    private WindowController windowController;
    private bool hasBeenUsed = false;
    private bool isTargetActive = false; // Track current active state internally

    void Awake()
    {
        if (targetObject != null)
        {
            if (useWindowController)
                windowController = targetObject.GetComponent<WindowController>();

            // Only deactivate directly if not using WindowController
            if (!useWindowController || windowController == null)
            {
                targetObject.SetActive(false);
                isTargetActive = false;
            }
        }
        else
        {
            Debug.LogError("No targetObject assigned in EnableGameObjectOnClick on: " + gameObject.name);
        }
    }

    void Update()
    {
        // Automatically reset when object is disabled
        if (targetObject != null && !targetObject.activeSelf)
        {
            isTargetActive = false;
            hasBeenUsed = false; // reset oneTimeUseOnly for next click
        }
    }

    void OnMouseDown()
    {
        if (oneTimeUseOnly && hasBeenUsed) return;

        if (targetObject != null && !isTargetActive)
        {
            StartCoroutine(EnableWithDelay());
            if (oneTimeUseOnly) hasBeenUsed = true;
        }
    }

    private System.Collections.IEnumerator EnableWithDelay()
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        // Only enable if not already active
        if (!isTargetActive)
        {
            if (useWindowController && windowController != null)
            {
                try
                {
                    windowController.Open(); // Open handles enabling internally
                    Debug.Log("WindowController.Open called on: " + targetObject.name);
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"WindowController.Open failed: {ex.Message}", targetObject);
                    targetObject.SetActive(true); // fallback if Open() fails
                    Debug.Log("GameObject enabled directly (fallback): " + targetObject.name);
                }
            }
            else
            {
                targetObject.SetActive(true);
                Debug.Log("GameObject enabled directly: " + targetObject.name);
            }

            isTargetActive = true; // Prevent further re-enabling until disabled
        }
    }

    public void ResetUsage()
    {
        hasBeenUsed = false;
        isTargetActive = false;
    }
}
