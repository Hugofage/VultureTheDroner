using UnityEngine.SceneManagement;

using UnityEngine;

using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

/// <summary>
/// Saves and restores player pose per scene, per day.
/// Blocks exiting scenes if enemies are engaged (via EnemySpawner.AnyEngagedGlobal).
/// </summary>
public class ScenePoseSaver : MonoBehaviour
{
    [Header("Behavior")]
    public bool handleExitKey = true;
    public KeyCode exitKey = KeyCode.Escape;
    public string exitSceneName = "MainMenu";

    [Header("Persistence")]
    public string saveKeyOverride = "";
    public bool persistToDisk = true;

    [Header("Restore Timing")]
    public bool restoreOnStart = true;
    public bool waitOneFrameBeforeRestore = true;

    [Header("First-of-day placement")]
    public bool manageFirstOfDayPlacement = true;
    public bool forceFirstOfDayOnThisObject = true;
    public string playerTag = "";
    public string dailyStartSpawnTag = "DailyStartSpawn";
    public bool searchAcrossLoadedScenes = true;
    [Range(0, 5)] public int firstOfDaySearchRetries = 2;
    [Range(0, 3)] public int firstOfDayWaitFrames = 1;
    public bool persistVisitedScenesFlags = false;

    [Header("Fallback if no marker is found")]
    public Vector3 dailyStartSpawnPosition = Vector3.zero;
    public Vector3 dailyStartSpawnRotation = Vector3.zero;

    [Header("Logging")]
    public bool logSaves = true;
    public bool logRestores = true;

    [Header("Combat Exit Blocking")]
    public bool blockExitWhileEngaged = true;
    public string engagedExitBlockLog = "Exit blocked: an enemy squad is currently engaged.";

    [Header("Blocked Exit Subtitle")]
    public bool showBlockedSubtitle = true;
    [TextArea] public string blockedSubtitleText = "Enemies are engaged. You can’t exit right now.";
    public float blockedSubtitleDuration = 5f;
    public float blockedSubtitleBottomMargin = 60f;

    [Header("Post-Exit Fixups (optional)")]
    public bool runPostExitFixups = true;
    public GameObject canvasToDisable;
    public string canvasTagToDisable = "";
    public bool ensureGridMovementEnabled = true;
    public bool ensureTimeScaleIsOne = true;
    public bool normalizeCursorState = false;
    [Range(0, 3)] public int postLoadWaitFrames = 2;


    // ============================================================
    // INTERNALS
    // ============================================================

    private struct PoseData { public Vector3 pos; public Quaternion rot; }
    private static readonly Dictionary<string, PoseData> Cache = new();

    private static int s_CacheDay = -1;
    private static int s_VisitedDay = -1;
    private static readonly HashSet<string> s_VisitedScenesToday = new();

    private string SceneName => SceneManager.GetActiveScene().name;

    private int CurrentDayFromPrefs => PlayerPrefs.GetInt("Save1_SavedDay", 1);
    private int CurrentDay =>
        DRONER.Managers.TimeManager.Instance != null ?
        DRONER.Managers.TimeManager.Instance.CurrentDay :
        CurrentDayFromPrefs;

    private string KeyBase => string.IsNullOrEmpty(saveKeyOverride)
        ? $"{SceneName}::{gameObject.name}"
        : $"{SceneName}::{saveKeyOverride}";
    private string Key => $"D{CurrentDay}::{KeyBase}";


    // ============================================================
    // STARTUP
    // ============================================================

    private void Start()
    {
        if (s_CacheDay != CurrentDay)
        {
            Cache.Clear();
            s_CacheDay = CurrentDay;
        }

        if (s_VisitedDay != CurrentDay)
        {
            s_VisitedScenesToday.Clear();
            s_VisitedDay = CurrentDay;
        }

        bool isSubject = forceFirstOfDayOnThisObject || string.IsNullOrEmpty(playerTag) || CompareTag(playerTag);
        bool visited = HasVisitedScene(SceneName);

        if (manageFirstOfDayPlacement && isSubject && !visited)
        {
            if (logRestores)
                Debug.Log($"[ScenePoseSaver] FIRST-OF-DAY → Scene '{SceneName}' not visited yet.");

            StartCoroutine(Co_FirstOfDayPlaceAndSaveBaseline());
            return;
        }

        if (restoreOnStart)
        {
            if (waitOneFrameBeforeRestore)
                StartCoroutine(RestoreNextFrame());
            else
                RestoreNow();
        }
    }


    // ============================================================
    // UPDATE
    // ============================================================

    private void Update()
    {
        if (handleExitKey && Input.GetKeyDown(exitKey))
        {
            // --- Combat exit blocking ---
            if (blockExitWhileEngaged && EnemySpawner.AnyEngagedGlobal)
            {
                if (!string.IsNullOrEmpty(engagedExitBlockLog))
                    Debug.Log($"[ScenePoseSaver] {engagedExitBlockLog}");

                if (showBlockedSubtitle)
                    SubtitleAgent.Show(blockedSubtitleText, blockedSubtitleDuration, blockedSubtitleBottomMargin);

                if (Time.timeScale == 0f)
                    Time.timeScale = 1f;

                return;
            }

            SaveNow();

            // -------------------------------------------------------
            // NEW: Trigger CRT + Desktop restore in next scene
            // -------------------------------------------------------

            ToggleCRTByCanvas.RestoreAfterSceneLoad = true;


            LoadExitScene();
        }
    }


    // (Everything below remains EXACTLY your original code)
    // ============================================================
    // SAVE / RESTORE
    // ============================================================

    public void SaveNow()
    {
        var data = new PoseData { pos = transform.position, rot = transform.rotation };
        Cache[Key] = data;

        if (persistToDisk)
        {
            string k = Key;
            PlayerPrefs.SetFloat(k + "_px", data.pos.x);
            PlayerPrefs.SetFloat(k + "_py", data.pos.y);
            PlayerPrefs.SetFloat(k + "_pz", data.pos.z);
            PlayerPrefs.SetFloat(k + "_qx", data.rot.x);
            PlayerPrefs.SetFloat(k + "_qy", data.rot.y);
            PlayerPrefs.SetFloat(k + "_qz", data.rot.z);
            PlayerPrefs.SetFloat(k + "_qw", data.rot.w);
            PlayerPrefs.Save();
        }

        if (logSaves)
            Debug.Log($"[ScenePoseSaver][SAVE] key='{Key}' pos={data.pos} rot={data.rot.eulerAngles}");
    }

    public void RestoreNow()
    {
        PoseData data;
        bool found = Cache.TryGetValue(Key, out data);

        if (!found && persistToDisk)
        {
            string k = Key;
            if (PlayerPrefs.HasKey(k + "_px"))
            {
                data.pos = new Vector3(
                    PlayerPrefs.GetFloat(k + "_px"),
                    PlayerPrefs.GetFloat(k + "_py"),
                    PlayerPrefs.GetFloat(k + "_pz"));

                data.rot = new Quaternion(
                    PlayerPrefs.GetFloat(k + "_qx"),
                    PlayerPrefs.GetFloat(k + "_qy"),
                    PlayerPrefs.GetFloat(k + "_qz"),
                    PlayerPrefs.GetFloat(k + "_qw"));

                Cache[k] = data;
                found = true;
            }
        }

        if (found)
        {
            TeleportSafely(transform, data.pos, data.rot);
            if (logRestores)
                Debug.Log($"[ScenePoseSaver][RESTORE] key='{Key}' pos={data.pos} rot={data.rot.eulerAngles}");
        }
        else if (logRestores)
        {
            Debug.Log($"[ScenePoseSaver][RESTORE] No pose found for '{Key}'.");
        }
    }

    private IEnumerator RestoreNextFrame()
    {
        yield return null;
        RestoreNow();
    }

    private IEnumerator Co_FirstOfDayPlaceAndSaveBaseline()
    {
        for (int i = 0; i < firstOfDayWaitFrames; i++)
            yield return null;

        ClearPoseForToday();

        Transform marker = null;
        for (int retry = 0; retry <= firstOfDaySearchRetries; retry++)
        {
            marker = FindSpawnMarker(dailyStartSpawnTag);
            if (marker != null) break;
            yield return null;
        }

        if (marker != null)
            TeleportSafely(transform, marker.position, marker.rotation);
        else
            TeleportSafely(transform, dailyStartSpawnPosition, Quaternion.Euler(dailyStartSpawnRotation));

        SaveNow();
        MarkSceneVisited(SceneName);
    }

    private void ClearPoseForToday()
    {
        Cache.Remove(Key);

        if (!persistToDisk) return;

        string k = Key;
        PlayerPrefs.DeleteKey(k + "_px");
        PlayerPrefs.DeleteKey(k + "_py");
        PlayerPrefs.DeleteKey(k + "_pz");
        PlayerPrefs.DeleteKey(k + "_qx");
        PlayerPrefs.DeleteKey(k + "_qy");
        PlayerPrefs.DeleteKey(k + "_qz");
        PlayerPrefs.DeleteKey(k + "_qw");
        PlayerPrefs.Save();
    }

    private bool HasVisitedScene(string scene)
    {
        if (s_VisitedDay != CurrentDay)
        {
            s_VisitedScenesToday.Clear();
            s_VisitedDay = CurrentDay;
        }

        if (s_VisitedScenesToday.Contains(scene))
            return true;

        if (persistVisitedScenesFlags && PlayerPrefs.HasKey($"Visited_D{CurrentDay}::{scene}"))
        {
            s_VisitedScenesToday.Add(scene);
            return true;
        }

        return false;
    }

    private void MarkSceneVisited(string scene)
    {
        if (s_VisitedDay != CurrentDay)
        {
            s_VisitedScenesToday.Clear();
            s_VisitedDay = CurrentDay;
        }

        s_VisitedScenesToday.Add(scene);

        if (persistVisitedScenesFlags)
        {
            PlayerPrefs.SetInt($"Visited_D{CurrentDay}::{scene}", 1);
            PlayerPrefs.Save();
        }
    }

    private Transform FindSpawnMarker(string tag)
    {
        if (string.IsNullOrEmpty(tag)) return null;

        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.CompareTag(tag)) return t;

        if (searchAcrossLoadedScenes)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var sc = SceneManager.GetSceneAt(i);
                if (!sc.isLoaded || sc == SceneManager.GetActiveScene()) continue;

                foreach (var root in sc.GetRootGameObjects())
                    foreach (var t in root.GetComponentsInChildren<Transform>(true))
                        if (t.CompareTag(tag)) return t;
            }
        }

        return null;
    }

    private void LoadExitScene() => TryLoadScene(exitSceneName);

    private void TryLoadScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return;

        EncryptionBank.TemporalSaveNow();
        EnemySpawner.SaveAllInScene();
        PlayerPrefs.Save();

        if (runPostExitFixups)
            PostExitFixupsAgent.Schedule(this);

        try { LoadingScreen.Load(sceneName); }
        catch { SceneManager.LoadScene(sceneName); }
    }

    private static void TeleportSafely(Transform t, Vector3 pos, Quaternion rot)
    {
        var cc = t.GetComponent<CharacterController>();
        var rb = t.GetComponent<Rigidbody>();

        bool ccWasEnabled = false;
        if (cc)
        {
            ccWasEnabled = cc.enabled;
            cc.enabled = false;
        }

        bool rbWasKinematic = false;
        Vector3 prevVel = Vector3.zero, prevAng = Vector3.zero;

        if (rb)
        {
            rbWasKinematic = rb.isKinematic;
            prevVel = rb.linearVelocity;
            prevAng = rb.angularVelocity;
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        t.SetPositionAndRotation(pos, rot);

        var bird = t.GetComponent<BirdFirstPersonController>();
        if (bird != null)
            bird.SyncFromWorldRotation(rot, true);

        if (rb)
        {
            rb.isKinematic = rbWasKinematic;
            rb.linearVelocity = prevVel;
            rb.angularVelocity = prevAng;
        }

        if (cc) cc.enabled = ccWasEnabled;
    }

    public class PostExitFixupsAgent : MonoBehaviour
    {
        public bool ensureGridMovementEnabled;
        public bool ensureTimeScaleIsOne;
        public bool normalizeCursorState;
        public int postLoadWaitFrames;
        public GameObject canvasToDisable;
        public string canvasTagToDisable;

        private bool ran = false;

        public static void Schedule(ScenePoseSaver src)
        {
            var go = new GameObject("__PostExitFixups");
            DontDestroyOnLoad(go);
            var agent = go.AddComponent<PostExitFixupsAgent>();

            agent.ensureGridMovementEnabled = src.ensureGridMovementEnabled;
            agent.ensureTimeScaleIsOne = src.ensureTimeScaleIsOne;
            agent.normalizeCursorState = src.normalizeCursorState;
            agent.postLoadWaitFrames = src.postLoadWaitFrames;
            agent.canvasToDisable = src.canvasToDisable;
            agent.canvasTagToDisable = src.canvasTagToDisable;
        }

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!ran) StartCoroutine(Co_Run());
        }

        private IEnumerator Co_Run()
        {
            for (int i = 0; i < postLoadWaitFrames; i++)
                yield return null;

            if (ensureTimeScaleIsOne) Time.timeScale = 1f;

            if (ensureGridMovementEnabled)
            {
                foreach (var g in Object.FindObjectsOfType<StrictGridCameraMovement>(true))
                    g.enabled = true;

                foreach (var m in Object.FindObjectsOfType<CameraMoveToCoordinates>(true))
                    m.ReEnableGridMovement();
            }

            if (canvasToDisable)
                canvasToDisable.SetActive(false);
            else if (!string.IsNullOrEmpty(canvasTagToDisable))
            {
                foreach (var go in GameObject.FindGameObjectsWithTag(canvasTagToDisable))
                    go.SetActive(false);
            }

            if (normalizeCursorState)
            {
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }

            ran = true;
            Destroy(gameObject);
        }
    }

    private class SubtitleAgent : MonoBehaviour
    {
        private static SubtitleAgent instance;
        private Canvas canvas;
        private Text text;
        private Image backdrop;
        private Coroutine co;

        public static void Show(string msg, float seconds, float bottomMargin)
        {
            if (instance == null)
            {
                var go = new GameObject("__SubtitleAgent");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<SubtitleAgent>();
                instance.BuildUI();
            }

            instance.SetMessage(msg, bottomMargin);
            if (instance.co != null) instance.StopCoroutine(instance.co);
            instance.co = instance.StartCoroutine(instance.HideAfter(seconds));
        }

        private void BuildUI()
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            gameObject.AddComponent<GraphicRaycaster>();

            var bg = new GameObject("SubtitleBG");
            bg.transform.SetParent(canvas.transform, false);
            backdrop = bg.AddComponent<Image>();
            backdrop.color = new Color(0, 0, 0, 0.5f);

            var bgRect = backdrop.rectTransform;
            bgRect.anchorMin = new Vector2(0.5f, 0f);
            bgRect.anchorMax = new Vector2(0.5f, 0f);
            bgRect.pivot = new Vector2(0.5f, 0f);
            bgRect.sizeDelta = new Vector2(1200f, 80f);
            bgRect.anchoredPosition = new Vector2(0f, 60f);

            var txtGO = new GameObject("SubtitleText");
            txtGO.transform.SetParent(bg.transform, false);
            text = txtGO.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.alignment = TextAnchor.MiddleCenter;
            text.fontSize = 28;
            text.color = Color.white;

            var txtRect = text.rectTransform;
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = new Vector2(24f, 12f);
            txtRect.offsetMax = new Vector2(-24f, -12f);

            SetVisible(false);
        }

        private void SetMessage(string msg, float bottomMargin)
        {
            text.text = msg;
            backdrop.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Clamp(bottomMargin, 0f, 400f));
            SetVisible(true);
        }

        private IEnumerator HideAfter(float s)
        {
            yield return new WaitForSeconds(Mathf.Max(0.05f, s));
            SetVisible(false);
            co = null;
        }

        private void SetVisible(bool v)
        {
            if (canvas) canvas.enabled = v;
            if (backdrop) backdrop.enabled = v;
            if (text) text.enabled = v;
        }
    }
}
