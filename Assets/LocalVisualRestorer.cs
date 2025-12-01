using UnityEngine;
using UnityEngine.Rendering.Universal;

public class LocalVisualRestorer : MonoBehaviour
{
    [Header("Assign manually")]
    public Canvas desktopCanvas;
    public ScriptableRendererFeature crtFeature;

    public void RestoreNow()
    {
        Debug.Log("[LocalRestore] Restoring visuals in this scene...");

        if (desktopCanvas != null)
        {
            desktopCanvas.enabled = true;
            desktopCanvas.gameObject.SetActive(true);
            Debug.Log("[LocalRestore] Desktop canvas restored.");
        }
        else Debug.LogWarning("[LocalRestore] No Desktop canvas assigned.");

        if (crtFeature != null)
        {
            crtFeature.SetActive(true);
            Debug.Log("[LocalRestore] CRT feature restored.");
        }
        else Debug.LogWarning("[LocalRestore] No CRT feature assigned.");
    }
}
