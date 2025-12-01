using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;        // for Slider
using System.Collections;    // for IEnumerator

public class LoadingScreen : MonoBehaviour
{
    [Header("UI (optional)")]
    [SerializeField] private Slider progressBar;          // assign in LoadingScene
    [SerializeField] private GameObject spinner;          // optional

    [Header("Behavior")]
    [SerializeField] private float minDisplayTime = 0.5f; // set to 1.5–2.0 to test visibility

    public static string LoadingSceneName = "LoadingScene";

    public static bool Exists => _instance != null;
    private static LoadingScreen _instance;
    private static string _targetScene;

    private void OnEnable()
    {
        Debug.Log($"[LoadingScreen] OnEnable in '{SceneManager.GetActiveScene().name}'");
    }

    private void Awake()
    {
        if (_instance != null && _instance != this) { Destroy(gameObject); return; }
        _instance = this;
        DontDestroyOnLoad(gameObject);

        Debug.Log($"[LoadingScreen] Awake in '{SceneManager.GetActiveScene().name}'. Target='{_targetScene}'");

        // Optional: log Canvas info to spot visibility issues
        var canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
            Debug.Log($"[LoadingScreen] Canvas found: enabled={canvas.enabled}, mode={canvas.renderMode}, order={canvas.sortingOrder}");
        else
            Debug.LogWarning("[LoadingScreen] No Canvas found — UI may be invisible.");

        StartCoroutine(RunLoad());
    }

    private void OnDisable()
    {
        Debug.Log("[LoadingScreen] OnDisable");
    }

    /// <summary>Call this to load a scene through the loading screen.</summary>
    public static void Load(string targetScene)
    {
        _targetScene = targetScene;
        Debug.Log($"[LoadingScreen] Load requested. LoadingScene='{LoadingSceneName}', Target='{_targetScene}'");
        SceneManager.LoadScene(LoadingSceneName); // must match your loading scene name in Build Settings
    }

    private IEnumerator RunLoad()
    {
        Debug.Log($"[LoadingScreen] RunLoad started. Active='{SceneManager.GetActiveScene().name}', Target='{_targetScene}'");

        // Ensure the LoadingScene renders at least one frame
        yield return null;
        Debug.Log("[LoadingScreen] First frame rendered. Starting async load...");

        float start = Time.unscaledTime;

        AsyncOperation op = SceneManager.LoadSceneAsync(_targetScene);
        op.allowSceneActivation = false;

        // Progress up to 0.9 while loading assets
        while (op.progress < 0.9f)
        {
            if (progressBar) progressBar.value = Mathf.Clamp01(op.progress / 0.9f);
            yield return null;
        }
        Debug.Log("[LoadingScreen] Async progress reached 0.9 (ready for activation).");

        // Ensure a minimum visible time to avoid flicker
        while (Time.unscaledTime - start < minDisplayTime)
            yield return null;

        if (progressBar) progressBar.value = 1f;

        void Handler(Scene s, LoadSceneMode m)
        {
            Debug.Log($"[LoadingScreen] Scene ACTIVATED: '{s.name}'");
            SceneManager.sceneLoaded -= Handler;
            _instance = null;
            Destroy(gameObject);
        }
        SceneManager.sceneLoaded += Handler;

        Debug.Log("[LoadingScreen] Activating target scene…");
        op.allowSceneActivation = true;
    }
}
