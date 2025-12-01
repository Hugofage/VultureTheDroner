using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;

public class VisualRestoreManager : MonoBehaviour
{
    private static VisualRestoreManager instance;

    private void Awake()
    {
        Debug.Log("[VRM] Awake() called.");

        if (instance != null)
        {
            Debug.Log("[VRM] Duplicate instance destroyed.");
            Destroy(gameObject);
            return;
        }

        instance = this;

        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;

        Debug.Log("[VRM] VisualRestoreManager initialized and listening for scene loads.");
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Debug.Log($"[VRM] Scene loaded: {scene.name}, mode={mode}. Starting restore coroutine.");
        StartCoroutine(RestoreNextFrame());
    }

    private System.Collections.IEnumerator RestoreNextFrame()
    {
        Debug.Log("[VRM] RestoreNextFrame() started. Waiting 1 frame...");
        yield return null;

        Debug.Log("[VRM] Running restoration logic...");

        // -----------------------------------------------------------------
        // 1. Restore CRT (find DroneProgram in the NEW scene)
        // -----------------------------------------------------------------
        var dp = FindObjectOfType<DRONER.Managers.DroneProgram>();

        if (dp != null)
            Debug.Log("[VRM] DroneProgram found.");
        else
            Debug.LogWarning("[VRM] No DroneProgram found in this scene.");

        if (dp != null && dp.crtFeature != null)
        {
            dp.crtFeature.SetActive(true);
            Debug.Log("[VRM] CRT effect restored (SetActive(true)).");
        }
        else
        {
            Debug.LogWarning("[VRM] Could not restore CRT (DroneProgram or feature missing).");
        }

        // -----------------------------------------------------------------
        // 2. Restore Desktop canvas
        // -----------------------------------------------------------------
        var desktop = GameObject.Find("Desktop");

        if (desktop != null)
            Debug.Log("[VRM] Found 'Desktop' object.");
        else
            Debug.LogWarning("[VRM] Could not find Desktop object.");

        Canvas canvas = null;

        if (desktop != null)
        {
            canvas = desktop.GetComponent<Canvas>();

            if (canvas != null)
            {
                canvas.enabled = true;
                desktop.SetActive(true);
                Debug.Log("[VRM] Desktop canvas restored (enabled + active).");
            }
            else
            {
                Debug.LogWarning("[VRM] Desktop object found but has NO Canvas component.");
            }
        }

        // -----------------------------------------------------------------
        // 3. Wait another frame and verify nothing disabled them again
        // -----------------------------------------------------------------

        Debug.Log("[VRM] Waiting 1 more frame to verify state...");
        yield return null;

        if (dp != null && dp.crtFeature != null)
            Debug.Log("[VRM] CRT after 1 extra frame: " + dp.crtFeature.isActive);
        else
            Debug.Log("[VRM] CRT check skipped (dp or crtFeature missing).");

        if (canvas != null)
            Debug.Log("[VRM] Desktop canvas after 1 extra frame: enabled="
                      + canvas.enabled + " activeSelf=" + canvas.gameObject.activeSelf);
        else
            Debug.Log("[VRM] Desktop canvas verification skipped.");
    }
}
