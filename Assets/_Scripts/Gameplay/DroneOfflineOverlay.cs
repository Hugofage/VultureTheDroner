using UnityEngine;
using UnityEngine.SceneManagement;

public class DroneOfflineOverlay : MonoBehaviour
{
    public static DroneOfflineOverlay Instance;

    [Header("UI Overlay")]
    public GameObject overlayRoot;

    [Header("Optional Typewriter Animation")]
    public TypewriterAnimatorWithCursor typewriter;

    [Header("Settings")]
    public float displayDuration = 6f;
    public string targetScene = "Main Office";

    private bool hasActivated = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (overlayRoot != null)
            overlayRoot.SetActive(false);
    }

    public void PlayOfflineVideo()
    {
        if (hasActivated) return;
        hasActivated = true;

        overlayRoot.SetActive(true);

        if (typewriter != null)
            typewriter.Play();

        StartCoroutine(DelayedSceneSwitch());
    }

    private System.Collections.IEnumerator DelayedSceneSwitch()
    {
        yield return new WaitForSeconds(displayDuration);
        SceneManager.LoadScene(targetScene);
    }

    public void ResetOverlayActivation()
    {
        hasActivated = false;

        if (overlayRoot != null)
            overlayRoot.SetActive(false);
    }
}
