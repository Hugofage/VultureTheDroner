using System; // NEW: for Action<>, Action
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using DRONER.Managers; // TimeManager

public class EncryptionBank : MonoBehaviour
{
    public static EncryptionBank Instance { get; private set; }

    [Header("Config")]
    [SerializeField, Min(0)] private int max = 100;
    [SerializeField, Min(0)] private int starting = 100;

    [Header("Depletion → Game Over")]
    [Tooltip("Call TimeManager.TriggerGameOverNowToMainMenu() when value reaches 0.")]
    public bool triggerGameOverOnDeplete = true;

    [Tooltip("Prefer using TimeManager for game-over routing. If missing, we load fallbackSceneName.")]
    public bool preferTimeManager = true;

    [Tooltip("Main Menu scene name (also used as fallback load).")]
    public string fallbackSceneName = "MainMenu";

    [Tooltip("Delay before triggering game over (seconds).")]
    [SerializeField, Min(0f)] private float gameOverDelay = 0.15f;

    // ===== NEW: Explicit game-over scene & DDOL cleanup =====
    [Header("Custom Game Over Routing")]
    [Tooltip("If true, always load this scene on depletion instead of TimeManager routing.")]
    public bool useCustomGameOverScene = false;

    [Tooltip("Scene to load on depletion when useCustomGameOverScene is true.")]
    public string customGameOverScene = "MainMenu";

    [Tooltip("Destroy all DontDestroyOnLoad objects after the target scene has loaded.")]
    public bool destroyAllDontDestroyOnLoadOnGameOver = true;

    // (rest of your fields unchanged)
    [Header("Persistence via TimeManager")]
    public bool persistAcrossDays = true;
    public string prefsKeyBase = "Enc";

    [Header("Auto Drain (no controller edits)")]
    [SerializeField] private bool autoDrainEnabled = true;
    [SerializeField, Min(0f)] private float drainPerSecond = 3f;
    [SerializeField] private bool boostAffectsDrain = true;
    [SerializeField, Min(1f)] private float boostMultiplier = 1.5f;
    [SerializeField] private bool useUnscaledTime = false;
    [SerializeField] private bool onlyWhenInputPressed = true;

    [Header("Scene Filtering (for auto-drain, optional)")]
    [SerializeField] private string[] onlyInScenes = new string[0];

    [Header("Optional Presence Check (for auto-drain)")]
    [SerializeField] private bool requireBirdControllerPresent = false;
    [SerializeField] private string birdControllerTypeName = "BirdFirstPersonController";

    [Header("Temporal Save (lives until Main Menu)")]
    [SerializeField] private bool temporalSceneSaves = true;
    [SerializeField] private string temporalKeyBase = "EncTemp";
    [SerializeField] private string fallbackSlot = "Save1";
    [SerializeField, Min(0.1f)] private float saveFlushInterval = 1f;
    [SerializeField] private bool clearTemporalOnFallbackScene = true;

    [Header("Debug")]
    [SerializeField] private bool verboseLogging = false;

    public int Current => current;
    public int Max => max;

    public event Action<int> Changed; // fires on value change
    public event Action Depleted;     // fires once when it hits 0

    private int current;
    private bool gameOverTriggered = false;
    private bool tmHooked = false;

    // Auto-drain internals
    private float _drainAccumulator;
    private bool _birdPresentCached = false;
    private float _lastBirdCheckTime = -999f;

    // Temporal / persistence internals
    private string _activeSlot;
    private float _nextFlushAt;
    private bool _suppressTemporalForThisLoad = false;

    private int _lastPersistentDayApplied = int.MinValue;
    private string _lastPersistentSlotApplied = null;

    // ===== NEW: Track scene for cleanup =====
    private string _pendingCleanupTargetScene = null;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        max = Mathf.Max(0, max);
        starting = Mathf.Clamp(starting, 0, max);
        current = starting;

        _activeSlot = string.IsNullOrEmpty(_activeSlot) ? fallbackSlot : _activeSlot;
        _nextFlushAt = Time.unscaledTime + saveFlushInterval;

        _birdPresentCached = IsTypePresentByName(birdControllerTypeName);
        _lastBirdCheckTime = useUnscaledTime ? Time.unscaledTime : Time.time;

        SceneManager.activeSceneChanged += OnActiveSceneChanged;
        SceneManager.sceneLoaded += OnSceneLoaded;
        if (persistAcrossDays)
        {
            SceneManager.sceneLoaded += OnSceneLoadedTryHookTimeManager;
            TryHookTimeManager();
        }

        if (current <= 0) HandleDepleted();
    }

    private void OnDestroy()
    {
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded -= OnSceneLoadedTryHookTimeManager;

        // NEW: Make sure cleanup handler is removed if still subscribed
        SceneManager.sceneLoaded -= OnGameOverTargetSceneLoaded;

        DetachTimeManager();
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (autoDrainEnabled && current > 0)
        {
            if (onlyInScenes != null && onlyInScenes.Length > 0)
            {
                string active = SceneManager.GetActiveScene().name;
                bool allowed = false;
                for (int i = 0; i < onlyInScenes.Length; i++)
                {
                    if (!string.IsNullOrEmpty(onlyInScenes[i]) && onlyInScenes[i] == active)
                    { allowed = true; break; }
                }
                if (!allowed) goto SkipDrain;
            }

            if (requireBirdControllerPresent)
            {
                float now = useUnscaledTime ? Time.unscaledTime : Time.time;
                if (now - _lastBirdCheckTime > 1f)
                {
                    _birdPresentCached = IsTypePresentByName(birdControllerTypeName);
                    _lastBirdCheckTime = now;
                }
                if (!_birdPresentCached) goto SkipDrain;
            }

            if (onlyWhenInputPressed && !IsBirdInputActive()) goto SkipDrain;

            float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            float rate = drainPerSecond;
            if (boostAffectsDrain && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)))
                rate *= Mathf.Max(1f, boostMultiplier);

            _drainAccumulator += rate * dt;
            int whole = Mathf.FloorToInt(_drainAccumulator);
            if (whole > 0)
            {
                TrySpend(whole);
                _drainAccumulator -= whole;
            }
        }
    SkipDrain:;
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) ForcePersistNow();
    }

    private void OnApplicationQuit()
    {
        ForcePersistNow();
    }

    private void OnActiveSceneChanged(Scene previous, Scene next)
    {
        if (!temporalSceneSaves) return;

        if (clearTemporalOnFallbackScene &&
            !string.IsNullOrEmpty(fallbackSceneName) && next.name == fallbackSceneName)
        { V($"ActiveSceneChanged -> clearing temporal (next='{next.name}')"); ClearTemporal(); return; }

        if (!_suppressTemporalForThisLoad)
        { V($"ActiveSceneChanged -> save temporal for next='{next.name}'"); SaveTemporal("activeSceneChanged"); }
    }

    private void OnSceneLoaded(Scene s, LoadSceneMode mode)
    {
        if (!temporalSceneSaves) return;

        if (clearTemporalOnFallbackScene &&
            !string.IsNullOrEmpty(fallbackSceneName) && s.name == fallbackSceneName)
        { V($"SceneLoaded '{s.name}' -> clearing temporal (fallback)"); ClearTemporal(); return; }

        _suppressTemporalForThisLoad = true;
        EvaluateTemporalAndMaybeRestore();
        _suppressTemporalForThisLoad = false;

        _birdPresentCached = IsTypePresentByName(birdControllerTypeName);
        _lastBirdCheckTime = useUnscaledTime ? Time.unscaledTime : Time.time;
    }

    public void ResetToMax()
    {
        gameOverTriggered = false;
        SetCurrentInternal(max, triggerGameOverIfZero: false);
    }

    public bool TrySpend(int amount)
    {
        if (amount <= 0) return false;
        if (current < amount) return false;

        SetCurrentInternal(current - amount, triggerGameOverIfZero: true);
        return true;
    }

    public void Add(int amount)
    {
        if (amount <= 0) return;
        int next = Mathf.Clamp(current + amount, 0, max);
        SetCurrentInternal(next, triggerGameOverIfZero: true);
    }

    public void SetCurrent(int value, bool triggerGameOverIfZero = true)
    {
        value = Mathf.Clamp(value, 0, max);
        SetCurrentInternal(value, triggerGameOverIfZero);
    }

    public void SetMax(int newMax, bool keepRatio = false)
    {
        newMax = Mathf.Max(0, newMax);
        if (keepRatio && max > 0)
        {
            float ratio = (float)current / max;
            max = newMax;
            current = Mathf.Clamp(Mathf.RoundToInt(ratio * max), 0, max);
        }
        else
        {
            max = newMax;
            current = Mathf.Clamp(current, 0, max);
        }
        Changed?.Invoke(current);
        if (current == 0) HandleDepleted();
    }

    public static void TemporalSaveNow()
    {
        var inst = Instance;
        if (inst == null) return;
        if (!inst.temporalSceneSaves) return;
        inst.SaveTemporal("manual_pre_scene_change", flush: true);
    }

    private void SetCurrentInternal(int value, bool triggerGameOverIfZero)
    {
        if (value == current) return;
        current = value;
        Changed?.Invoke(current);

        if (temporalSceneSaves && !_suppressTemporalForThisLoad)
            SaveTemporal("valueChanged_throttled", flush: false);

        if (current == 0 && triggerGameOverIfZero) HandleDepleted();
    }

    private void HandleDepleted()
    {
        if (gameOverTriggered) return;
        gameOverTriggered = true;
        Depleted?.Invoke();

        if (!triggerGameOverOnDeplete) return;
        StartCoroutine(DoGameOverAfterDelay());
    }

    private IEnumerator DoGameOverAfterDelay()
    {
        // NOTE: uses scaled time. If you freeze timeScale, consider WaitForSecondsRealtime.
        if (gameOverDelay > 0f) yield return new WaitForSeconds(gameOverDelay);

        // Decide target scene
        string targetScene =
            useCustomGameOverScene && !string.IsNullOrEmpty(customGameOverScene)
            ? customGameOverScene
            : (!string.IsNullOrEmpty(fallbackSceneName) ? fallbackSceneName : null);

        bool loaded = false;

        // If not forcing custom, try TimeManager first
        if (!useCustomGameOverScene && preferTimeManager && TimeManager.Instance != null)
        {
            // Let TimeManager do its routing; also hook cleanup for whichever scene loads next.
            HookCleanupForNextLoadedScene();
            TimeManager.Instance.TriggerGameOverNowToMainMenu();
            loaded = true;
        }

        if (!loaded)
        {
            if (string.IsNullOrEmpty(targetScene))
            {
                Debug.LogError("[EncryptionBank] No game-over scene specified.");
                yield break;
            }

            HookCleanupForSpecificScene(targetScene);
            try { SceneManager.LoadScene(targetScene); }
            catch (Exception ex) { Debug.LogError($"[EncryptionBank] Scene load failed: {ex.Message}"); }
        }
    }

    // ===== NEW: Cleanup wiring =====
    private void HookCleanupForSpecificScene(string sceneName)
    {
        _pendingCleanupTargetScene = sceneName;
        SceneManager.sceneLoaded -= OnGameOverTargetSceneLoaded; // avoid double-subscribe
        SceneManager.sceneLoaded += OnGameOverTargetSceneLoaded;
    }

    private void HookCleanupForNextLoadedScene()
    {
        _pendingCleanupTargetScene = null; // accept first scene that loads
        SceneManager.sceneLoaded -= OnGameOverTargetSceneLoaded;
        SceneManager.sceneLoaded += OnGameOverTargetSceneLoaded;
    }

    private void OnGameOverTargetSceneLoaded(Scene s, LoadSceneMode m)
    {
        // If a specific target is set, only act on that one. Otherwise act on the first scene that loads.
        if (_pendingCleanupTargetScene != null && s.name != _pendingCleanupTargetScene) return;

        SceneManager.sceneLoaded -= OnGameOverTargetSceneLoaded;

        if (destroyAllDontDestroyOnLoadOnGameOver)
            DestroyAllDontDestroyOnLoad();

        _pendingCleanupTargetScene = null;
    }

    // ===== NEW: DDOL cleanup =====
    private static void DestroyAllDontDestroyOnLoad()
    {
        // Create a temp object to access the DDOL scene
        var temp = new GameObject("__DDOL_Cleanup__");
        DontDestroyOnLoad(temp);
        var ddolScene = temp.scene;

        var roots = ddolScene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            var go = roots[i];
            if (go == null) continue;
            if (go == temp) continue; // destroy after
            try { GameObject.Destroy(go); }
            catch (Exception ex) { Debug.LogWarning($"[EncryptionBank] Failed to destroy DDOL object '{go.name}': {ex.Message}"); }
        }

        GameObject.Destroy(temp);
    }

    // ===================== TM BRIDGE (persistent day save) =====================
    private void OnSceneLoadedTryHookTimeManager(Scene s, LoadSceneMode m) => TryHookTimeManager();

    private void TryHookTimeManager()
    {
        if (!persistAcrossDays || tmHooked) return;

        if (TimeManager.Instance != null)
        {
            TimeManager.Instance.OnBeforeDaySave += HandleBeforeDaySave;
            TimeManager.Instance.OnAfterDayLoad += HandleAfterDayLoad;
            tmHooked = true;
        }
    }

    private void DetachTimeManager()
    {
        if (!tmHooked || TimeManager.Instance == null) return;
        TimeManager.Instance.OnBeforeDaySave -= HandleBeforeDaySave;
        TimeManager.Instance.OnAfterDayLoad -= HandleAfterDayLoad;
        tmHooked = false;
    }

    private static string EncKey(string slot, string baseKey) => $"{slot}_{baseKey}";
    private string ActiveSlot => string.IsNullOrEmpty(_activeSlot) ? fallbackSlot : _activeSlot;

    private void HandleBeforeDaySave(string slot)
    {
        _activeSlot = string.IsNullOrEmpty(slot) ? fallbackSlot : slot;

        string key = EncKey(ActiveSlot, prefsKeyBase);
        TimeManager.RegisterPref(key, TimeManager.PrefType.Int);
        PlayerPrefs.SetInt(key, current);
        PlayerPrefs.Save();

        V($"BeforeDaySave -> slot={ActiveSlot}, key={key}, val={current}");
    }

    private void HandleAfterDayLoad(string slot)
    {
        _activeSlot = string.IsNullOrEmpty(slot) ? fallbackSlot : slot;

        int tmDay = TimeManager.Instance != null ? TimeManager.Instance.CurrentDay : -1;

        if (_lastPersistentDayApplied == tmDay && _lastPersistentSlotApplied == ActiveSlot)
        {
            V($"AfterDayLoad (noop) -> already applied for day={tmDay}, slot={ActiveSlot}");
            if (temporalSceneSaves) SaveTemporal("afterDayLoad_noop_same_day");
            return;
        }

        string key = EncKey(ActiveSlot, prefsKeyBase);
        int loaded = PlayerPrefs.GetInt(key, starting);
        SetCurrent(loaded, triggerGameOverIfZero: false);

        if (temporalSceneSaves)
            SaveTemporal("afterDayLoad");

        _lastPersistentDayApplied = tmDay;
        _lastPersistentSlotApplied = ActiveSlot;

        V($"AfterDayLoad -> day={tmDay}, slot={ActiveSlot}, key={key}, val={loaded}");
    }

    // ===================== TEMPORAL SAVE CORE =====================
    private string TempValKey => EncKey(ActiveSlot, temporalKeyBase);

    private void SaveTemporal(string reason, bool flush = true)
    {
        if (!temporalSceneSaves) return;

        PlayerPrefs.SetInt(TempValKey, current);

        if (flush || Time.unscaledTime >= _nextFlushAt)
        {
            PlayerPrefs.Save();
            _nextFlushAt = Time.unscaledTime + saveFlushInterval;
        }

        V($"SaveTemporal ({reason}) -> key={TempValKey}, val={current}, flush={flush}");
    }

    private void EvaluateTemporalAndMaybeRestore()
    {
        if (!temporalSceneSaves) return;

        if (PlayerPrefs.HasKey(TempValKey))
        {
            int savedVal = PlayerPrefs.GetInt(TempValKey, starting);
            SetCurrent(savedVal, triggerGameOverIfZero: false);
            V($"RestoreTemporal -> key={TempValKey}, val={savedVal}");
        }
        else
        {
            SetCurrent(starting, triggerGameOverIfZero: false);
            V($"RestoreTemporal -> no key, set to starting={starting}");
        }
    }

    private void ClearTemporal()
    {
        if (!temporalSceneSaves) return;
        if (PlayerPrefs.HasKey(TempValKey))
        {
            PlayerPrefs.DeleteKey(TempValKey);
            PlayerPrefs.Save();
            V($"ClearTemporal -> key={TempValKey}");
        }
    }

    private void ForcePersistNow()
    {
        if (temporalSceneSaves)
            SaveTemporal("app_pause_quit");

        if (persistAcrossDays)
        {
            string key = EncKey(ActiveSlot, prefsKeyBase);
            PlayerPrefs.SetInt(key, current);
            PlayerPrefs.Save();
            V($"ForcePersistNow -> persistent key={key}, val={current}");
        }
    }

    // ===================== HELPERS =====================
    private static bool IsBirdInputActive()
    {
        bool legacy =
            Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.D) ||
            Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.E) ||
            Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow);

#if ENABLE_INPUT_SYSTEM
        var k = UnityEngine.InputSystem.Keyboard.current;
        bool modern = k != null && (
            k.wKey.isPressed || k.aKey.isPressed || k.sKey.isPressed || k.dKey.isPressed ||
            k.spaceKey.isPressed || (k.eKey?.isPressed ?? false) ||
            k.leftArrowKey.isPressed || k.rightArrowKey.isPressed
        );
        return legacy || modern;
#else
        return legacy;
#endif
    }

    private static bool IsTypePresentByName(string typeName)
    {
        if (string.IsNullOrEmpty(typeName)) return true;
        var behaviours = GameObject.FindObjectsOfType<MonoBehaviour>(includeInactive: true);
        for (int i = 0; i < behaviours.Length; i++)
        {
            var b = behaviours[i];
            if (b == null) continue;
            var t = b.GetType();
            if (t != null && t.Name == typeName) return true;
        }
        return false;
    }

    private void V(string msg)
    {
        if (verboseLogging) Debug.Log($"[EncryptionBank] {msg}");
    }
}
