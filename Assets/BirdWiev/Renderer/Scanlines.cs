using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public class ToggleCRTByCanvas : MonoBehaviour
{
    // -------------------------------------------------------------
    //  🔹 ScenePoseSaver sets this to TRUE before scene transition.
    //  🔹 This script handles the restore when scene loads.
    // -------------------------------------------------------------
    public static bool RestoreAfterSceneLoad = false;

    [Header("UI Canvas you want to enable on scene load")]
    [SerializeField] private Canvas targetCanvas;

    [Header("CRT Renderer Feature to restore")]
    [SerializeField] private ScriptableRendererFeature crtFeature;

    [Header("Optional: Auto Poll (0 = off)")]
    [SerializeField] private float pollInterval = 0.1f;


    // =============================================================
    // LIFECYCLE
    // =============================================================
    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;

        // Begin normal polling if enabled
        if (pollInterval > 0f && targetCanvas != null)
            InvokeRepeating(nameof(Apply), pollInterval, pollInterval);
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;

        if (pollInterval > 0f)
            CancelInvoke(nameof(Apply));
    }


    // =============================================================
    // SCENE LOAD RESTORE
    // =============================================================
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (RestoreAfterSceneLoad)
        {
            RestoreNow();
            RestoreAfterSceneLoad = false;
        }
    }

    private void RestoreNow()
    {
        if (targetCanvas != null)
        {
            targetCanvas.gameObject.SetActive(true);
            targetCanvas.enabled = true;
            Debug.Log("[ToggleCRT] Restored Canvas after scene load.");
        }
        else
        {
            Debug.LogWarning("[ToggleCRT] No canvas assigned!");
        }

        if (crtFeature != null)
        {
            crtFeature.SetActive(true);
            Debug.Log("[ToggleCRT] Restored CRT after scene load.");
        }
        else
        {
            Debug.LogWarning("[ToggleCRT] No CRT feature assigned!");
        }

        // Sync once
        Apply();
    }


    // =============================================================
    // AUTO-TOGGLE LOGIC (kept simple)
    // =============================================================
    private void Apply()
    {
        if (crtFeature == null || targetCanvas == null)
            return;

        bool canvasOn = targetCanvas.enabled && targetCanvas.gameObject.activeInHierarchy;

        // Sync CRT state to canvas
        crtFeature.SetActive(canvasOn);
    }


    // Optional external call
    public void SetEnabled(bool on)
    {
        if (targetCanvas != null)
        {
            targetCanvas.enabled = on;
            targetCanvas.gameObject.SetActive(on);
        }

        if (crtFeature != null)
            crtFeature.SetActive(on);
    }
}
