using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System;
using System.Collections;
using System.Collections.Generic;

namespace DRONER.Managers
{
    /// <summary>
    /// Single-slot day timer and save coordinator.
    /// - Autosaves at end of day (SavedDay, LastScene).
    /// - Loads a chosen scene at the start of each new day (via LoadingScreen).
    /// - Exposes save/load hooks so other systems can persist state without coupling.
    /// - Provides read-only accessors for currentDay/currentSeconds (back-compat).
    /// - Self-save stamping + optional registered-PlayerPrefs snapshot/restore.
    /// NOTE: Player placement on first-of-day is handled by ScenePoseSaver.
    /// </summary>
    public class TimeManager : MonoBehaviour
    {
        public static TimeManager Instance { get; private set; }


        [Header("Time Settings")]
        [Tooltip("Real-time seconds for a complete day")]
        public float realSecondsPerDay = 480f; // 8 minutes = 1 in-game day

        [Header("UI Settings")]
        public GameObject dayCanvas;
        public Text dayText;
        [Tooltip("Seconds to display the day canvas")]
        public float canvasDisplayTime = 13f;
        [Tooltip("Show the day banner on the very first scene (Day 1)")]
        public bool showDayCanvasOnFirstScene = true;

        [Header("UI Lookup by Tag")]
        [Tooltip("Tag used to find the day canvas GameObject in the current scene")]
        public string dayCanvasTag = "DayCanvas";
        [Tooltip("Optional tag used to find the Text component if it's not a child of the canvas")]
        public string dayTextTag = "DayText";

        [Header("Time Tracking (read-only at runtime)")]
        [SerializeField] private int _currentDay = 1;
        [SerializeField] private float _currentSeconds = 0f;
        public int currentDay => _currentDay;
        public float currentSeconds => _currentSeconds;
        public int CurrentDay => _currentDay;
        public float CurrentSeconds => _currentSeconds;

        [Header("Daily Start")]
        [Tooltip("Scene to load automatically at the beginning of each new day")]
        public string dailyStartScene = "Apartment";

        [Header("Fail Flow")]
        [Tooltip("Scene to load on Game Over. Defaults to MainMenu and falls back to it if missing.")]
        public string gameOverScene = "MainMenu";

        // Save hooks for other systems
        public event Action<string> OnBeforeDaySave;
        public event Action<string> OnAfterDayLoad;

        // Optional legacy listeners
        public event Action OnDayChanged;
        public delegate void MinuteChangedHandler();
        public event MinuteChangedHandler OnMinuteChanged;
        // ---------------- Debug Day Length ----------------
        [Header("Debug Day Length")]
        [Tooltip("Enable short days for testing. Does NOT affect saved data.")]
        public bool debugDayMode = false;

        [Tooltip("If Debug Mode is active, day length becomes this many seconds.")]
        public float debugDayLength = 30f;

        // Internals
        private float dayTimer = 0f;
        private float canvasTimer = 0f;
        private bool isCanvasActive = false;
        private int lastMinute = -1;

        // Start-of-day banner flow
        private bool _pendingShowBanner = false; // set by EndDay() / NewGameReset()
        private bool _showRequested = false;     // “we want to show” (timer should start only once bound)

        // Single-slot
        private const string saveSlotKey = "Save1";
        private const string CurrentSlotKey = "CurrentSaveSlot";

        // Spawner generation key helper (matches EnemySpawner)
        private static string GenKeyForSlot(string slot) => slot + "_SpawnGen";

        [Header("Self-Save Stamp & Optional Snapshot")]
        [Tooltip("If true, TimeManager snapshots registered PlayerPrefs keys on EndDay and restores them if next boot is not TimeManager-stamped.")]
        public bool enableSnapshot = true;

        // Keys for stamping & snapshot
        private static string ValidKey(string slot) => slot + "_TM_Valid";   // int (0/1)
        private static string EpochKey(string slot) => slot + "_TM_Epoch";   // string ticks
        private static string SnapKey(string slot) => slot + "_TM_Snapshot";// json blob
        private static string DayKey(string slot) => slot + "_SavedDay";
        private static string SceneKey(string slot) => slot + "_LastScene";
        private static string ZoneKey(string slot) => slot + "_InsideReqZone"; // persists whether player is inside the required zone
        // NEW: Drone status key
        private static string DroneStatusKey(string slot) => slot + "_DroneStatus";

        // Registration API (opt-in by systems)
        public enum PrefType { Int, Float, String }
        private static readonly Dictionary<string, PrefType> s_registered = new Dictionary<string, PrefType>();
        public static void RegisterPref(string key, PrefType type)
        {
            if (string.IsNullOrEmpty(key)) return;
            s_registered[key] = type;
        }
        public static void UnregisterPref(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            s_registered.Remove(key);
        }

        [Serializable] private class SnapshotEntry { public string key; public string type; public string value; }
        [Serializable]
        private class SnapshotBlob
        {
            public int day;
            public string scene;
            public string epochTicks;
            public List<SnapshotEntry> entries = new List<SnapshotEntry>();
        }

        // ---------- Required zone tracking ----------
        // DEFAULT: start as inside = true (so we don't false-fail before GoalZone events fire)
        [SerializeField] private bool _playerInRequiredZone = true;
        public bool IsPlayerInRequiredZone => _playerInRequiredZone;

        /// <summary>Called by GoalZone when the camera enters/exits the trigger. Persists immediately.</summary>
        public void SetPlayerInRequiredZone(bool inside)
        {
            _playerInRequiredZone = inside;
            PlayerPrefs.SetInt(ZoneKey(saveSlotKey), inside ? 1 : 0);
            PlayerPrefs.Save();
        }

        // ---------- Drone status (shared with other systems) ----------
        [Header("Drone Status (shared with other systems)")]
        [Tooltip("True = drone OK. Flipped to false at end of day if player is outside the required zone.")]
        public bool DRONESTATUS = true; // default true

        public event Action<bool> OnDroneStatusChanged;

        /// <summary>
        /// Preferred way for other systems to update & persist the drone status.
        /// </summary>
        public void SetDroneStatus(bool value)
        {
            if (DRONESTATUS == value) return;
            DRONESTATUS = value;
            PlayerPrefs.SetInt(DroneStatusKey(saveSlotKey), value ? 1 : 0);
            PlayerPrefs.Save();
            OnDroneStatusChanged?.Invoke(value);
        }

        // ---------- Unity lifecycle ----------
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnsureSlot();

            // Clear stamp on boot so only EndDay() can mark a save "valid".
            PlayerPrefs.SetInt(ValidKey(saveSlotKey), 0);
            PlayerPrefs.Save();

            bool hadSave = HasSave(saveSlotKey);

            // If last session left an invalid (non-stamped) state but we have a previous snapshot, restore it now.
            if (enableSnapshot)
            {
                TryRestoreSnapshotIfNotStamped(saveSlotKey);
            }

            LoadTimeHeaderOnly();

            // Load persisted zone state (DEFAULT to inside = 1)
            _playerInRequiredZone = PlayerPrefs.GetInt(ZoneKey(saveSlotKey), 1) == 1;

            // NEW: Load drone status (DEFAULT to true)
            DRONESTATUS = PlayerPrefs.GetInt(DroneStatusKey(saveSlotKey), 1) == 1;

            // Try to resolve UI right away for the initial scene (but not in Loading Scene(s)).
            if (!IsLoadingSceneActive())
            {
                ResolveDayUI();
            }

            // Ensure hidden at boot unless actively showing (avoid touching loading scenes)
            if (!IsLoadingSceneActive() && dayCanvas != null && !isCanvasActive)
                dayCanvas.SetActive(false);

            // Show day banner immediately on very first boot/new game (Day 1)
            if (showDayCanvasOnFirstScene && !hadSave)
            {
                ShowDayCanvas(); // will request & wait if not yet bound
            }

            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void Update()
        {
            // Keep trying to bind if a show was requested but we’re not active yet
            if (_showRequested && !isCanvasActive)
            {
                TryShowIfBound();
            }

            // If day banner is visible → pause time
            if (isCanvasActive)
            {
                canvasTimer += Time.unscaledDeltaTime;
                if (canvasTimer >= canvasDisplayTime)
                    HideDayCanvas();
                return;
            }

            // -------------------------------
            // DEBUG DAY LENGTH SUPPORT
            // -------------------------------
            float dayLength = debugDayMode ? debugDayLength : realSecondsPerDay;

            // Advance time
            dayTimer += Time.deltaTime;
            _currentSeconds += Time.deltaTime;

            // Minute changed event
            int currentMinute = Mathf.FloorToInt(_currentSeconds);
            if (currentMinute != lastMinute)
            {
                lastMinute = currentMinute;
                OnMinuteChanged?.Invoke();
            }

            // End-of-day check (uses debug length if active)
            if (dayTimer >= dayLength)
            {
                EndDay();
            }
        }


        // ---------- Day transition ----------
        private const string MainMenuSceneName = "MainMenu";

        private void EndDay()
        {
            bool droneDies = !_playerInRequiredZone;

            if (droneDies)
            {
                Debug.Log("[TimeManager] EndDay → OUTSIDE zone, drone shutdown with delay.");

                // Trigger the shutdown screen
                SetDroneStatus(false);
                DRONER.Gameplay.DroneHealth.Instance?.ForceDroneShutdown();

                // WAIT 6 SECONDS BEFORE starting new day
                StartCoroutine(DelayedDayRolloverAfterDroneDeath());
                return; // stop immediate rollover
            }

            // Normal rollover (drone alive)
            PerformDayRollover();
        }
        private IEnumerator DelayedDayRolloverAfterDroneDeath()
        {
            yield return new WaitForSeconds(6f);
            PerformDayRollover();
        }
        private void PerformDayRollover()
        {
            // Reset day timer and increase day
            dayTimer -= realSecondsPerDay;
            _currentSeconds = 0f;
            lastMinute = -1;
            _currentDay++;

            // Reset required zone
            _playerInRequiredZone = true;
            PlayerPrefs.SetInt(ZoneKey(saveSlotKey), 1);

            // Show banner in next scene
            _pendingShowBanner = true;

            // Save hooks
            OnBeforeDaySave?.Invoke(saveSlotKey);

            // Snapshot
            if (enableSnapshot)
                WriteSnapshot(saveSlotKey, _currentDay, dailyStartScene);

            // Save headers
            PlayerPrefs.SetInt(DayKey(saveSlotKey), _currentDay);
            PlayerPrefs.SetString(SceneKey(saveSlotKey), dailyStartScene);
            PlayerPrefs.SetInt(DroneStatusKey(saveSlotKey), DRONESTATUS ? 1 : 0);
            PlayerPrefs.SetInt(ValidKey(saveSlotKey), 1);
            PlayerPrefs.SetString(EpochKey(saveSlotKey), DateTime.UtcNow.Ticks.ToString());
            PlayerPrefs.Save();

            // Notify and load scene
            OnDayChanged?.Invoke();
            LoadSceneOrMainMenu(dailyStartScene);
        }



        /// <summary>
        /// External one-shot Game Over trigger.
        /// </summary>
        public void TriggerGameOverNowToMainMenu()
        {
            Debug.Log("[TimeManager] TriggerGameOverNowToMainMenu invoked.");
            string target = string.IsNullOrEmpty(gameOverScene) ? MainMenuSceneName : gameOverScene;
            PlayerPrefs.SetString(SceneKey(saveSlotKey), target);
            PlayerPrefs.Save();
            LoadSceneOrMainMenu(target);
        }

        // ---------- Day banner show/hide ----------
        private void ShowDayCanvas()
        {
            _showRequested = true;
            canvasTimer = 0f;

            if (IsLoadingSceneActive())
            {
                Debug.Log("[TimeManager] Day canvas show requested during Loading Scene; deferring until target scene.");
                return;
            }

            if (dayCanvas != null)
            {
                ActivateBannerNow();
            }
            else
            {
                Debug.Log("[TimeManager] Day canvas requested, but no reference yet. Will resolve by tag and show when available.");
            }
        }

        private void ActivateBannerNow()
        {
            isCanvasActive = true;
            _showRequested = false;
            dayCanvas.SetActive(true);

            if (dayText != null)
            {
                // Day 1 = Sept 20 → Day N = Sept 20 + (N-1) days, crossing to Oct after 30.
                int displayDay = 20 + (_currentDay - 1);
                string month = (displayDay <= 30) ? "September" : "October";
                int dayOfMonth = (displayDay <= 30) ? displayDay : (displayDay - 30);
                dayText.text = $"{month} {dayOfMonth}";
            }

            Debug.Log("[TimeManager] Day canvas shown");
        }

        private void TryShowIfBound()
        {
            if (IsLoadingSceneActive()) return;

            ResolveDayUI();

            if (dayCanvas != null)
            {
                ActivateBannerNow();
            }
        }

        private void HideDayCanvas()
        {
            if (dayCanvas != null) dayCanvas.SetActive(false);
            isCanvasActive = false;
            _showRequested = false;
            Debug.Log("[TimeManager] Day canvas hidden");
        }

        // ---------- Scene load & notifications ----------
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            StartCoroutine(ResolveAndNotifyAfterFrame(scene));
        }

        private IEnumerator ResolveAndNotifyAfterFrame(Scene scene)
        {
            // Wait two frames to be extra-safe for scene object creation/activation
            yield return null;
            yield return null;

            if (IsLoadingSceneName(scene.name))
            {
                Debug.Log("[TimeManager] In Loading Scene — deferring banner/UI resolution.");
                yield break;
            }

            // If a new day or a new game just started, request banner now (it will wait until bound)
            if (_pendingShowBanner)
            {
                ShowDayCanvas();           // sets _showRequested = true
                _pendingShowBanner = false;
            }

            ResolveDayUI();                 // now bind, including inactive objects

            if (_showRequested && !isCanvasActive)
            {
                TryShowIfBound();          // will ActivateBannerNow if we bound it
            }

            OnAfterDayLoad?.Invoke(saveSlotKey);
            Debug.Log($"[TimeManager] AfterFrame notify → scene='{scene.name}'");
        }

        // ---------- Public helpers ----------
        public float GetDayProgress() => Mathf.Clamp01(dayTimer / realSecondsPerDay);

        /// <summary>
        /// Public hook for "Continue/Load Game" flows:
        /// request that the day banner be shown after the next non-loading scene loads.
        /// This mirrors what NewGameReset() does internally.
        /// </summary>
        public void RequestDayBannerOnNextScene()
        {
            _pendingShowBanner = true;   // handled by ResolveAndNotifyAfterFrame after scene load
            _showRequested = false;      // ensure a clean request/bind cycle
        }

        // ---------- UI resolution by tag (handles inactive objects) ----------
        private void ResolveDayUI()
        {
            if (IsLoadingSceneActive()) return;

            // Find/refresh dayCanvas by tag
            if (dayCanvas == null)
            {
                var foundCanvas = FindInActiveSceneByTagIncludingInactive(dayCanvasTag);
                if (foundCanvas != null)
                {
                    dayCanvas = foundCanvas;
                    Debug.Log($"[TimeManager] Resolved dayCanvas via tag '{dayCanvasTag}' → {dayCanvas.name}");
                }
            }

            // Find/refresh dayText if missing
            if (dayText == null)
            {
                if (dayCanvas != null)
                {
                    dayText = dayCanvas.GetComponentInChildren<Text>(true);
                    if (dayText != null)
                        Debug.Log($"[TimeManager] Resolved dayText from children of dayCanvas → {dayText.name}");
                }

                if (dayText == null)
                {
                    var textGo = FindInActiveSceneByTagIncludingInactive(dayTextTag);
                    if (textGo != null)
                    {
                        dayText = textGo.GetComponent<Text>();
                        if (dayText != null)
                            Debug.Log($"[TimeManager] Resolved dayText via tag '{dayTextTag}' → {dayText.name}");
                    }
                }
            }

            // Sync if we are already active (e.g. scene changed mid-display)
            if (dayCanvas != null && isCanvasActive)
            {
                dayCanvas.SetActive(true);
                if (dayText != null)
                {
                    int displayDay = 20 + (_currentDay - 1);
                    string month = (displayDay <= 30) ? "September" : "October";
                    int dayOfMonth = (displayDay <= 30) ? displayDay : (displayDay - 30);
                    dayText.text = $"{month} {dayOfMonth}";
                }
            }
            else if (dayCanvas != null && !_showRequested)
            {
                dayCanvas.SetActive(false);
            }
        }

        // Find objects by tag in the active scene, including inactive children
        private GameObject FindInActiveSceneByTagIncludingInactive(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return null;
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid()) return null;

            var roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                var trs = roots[i].GetComponentsInChildren<Transform>(true); // include inactive
                foreach (var tr in trs)
                {
                    if (tr != null && tr.CompareTag(tag))
                        return tr.gameObject;
                }
            }
            return null;
        }

        // ---------- Header-only load / new game ----------
        private void EnsureSlot()
        {
            if (!PlayerPrefs.HasKey(CurrentSlotKey))
                PlayerPrefs.SetString(CurrentSlotKey, saveSlotKey);
        }

        private void LoadTimeHeaderOnly()
        {
            _currentDay = PlayerPrefs.GetInt(DayKey(saveSlotKey), 1);
            _currentSeconds = 0f; // no mid-day resume
            Debug.Log($"[TimeManager] Loaded header: Day {_currentDay}");
        }

        /// <summary>
        /// Resets day counters and bumps the enemy-spawn generation for this slot.
        /// Can be called from any scene (no spawners needed here).
        /// </summary>
        public void NewGameReset()
        {
            _currentDay = 1;
            _currentSeconds = 0f;
            dayTimer = 0f;
            lastMinute = -1;

            // Default inside for a fresh run
            _playerInRequiredZone = true;
            PlayerPrefs.SetInt(ZoneKey(saveSlotKey), 1);

            // NEW: reset drone status to healthy at new game start (and persist)
            SetDroneStatus(true);

            // Bump spawner generation for this slot so previous spawn ledgers are invalidated.
            int gen = PlayerPrefs.GetInt(GenKeyForSlot(saveSlotKey), 0) + 1;
            PlayerPrefs.SetInt(GenKeyForSlot(saveSlotKey), gen);

            // Also reset in-memory ledger for this slot
            EnemySpawner.ResetRuntimeLedgerForSlot(saveSlotKey);

            // Reset minimal header for the slot so we start fresh on Day 1
            PlayerPrefs.SetInt(DayKey(saveSlotKey), _currentDay);
            if (!string.IsNullOrEmpty(dailyStartScene))
                PlayerPrefs.SetString(SceneKey(saveSlotKey), dailyStartScene);

            if (EncryptionBank.Instance != null) EncryptionBank.Instance.ResetToMax();

            // Clear stamp & snapshot to start clean; then stamp this reset as valid.
            PlayerPrefs.SetInt(ValidKey(saveSlotKey), 0);
            PlayerPrefs.DeleteKey(SnapKey(saveSlotKey));
            PlayerPrefs.SetInt(ValidKey(saveSlotKey), 1);
            PlayerPrefs.SetString(EpochKey(saveSlotKey), DateTime.UtcNow.Ticks.ToString());
            PlayerPrefs.Save();

            // Request banner at the beginning of Day 1 (after the target scene loads)
            _pendingShowBanner = true;

            Debug.Log($"[TimeManager] NewGameReset → Day={_currentDay}, SpawnGen now {gen}. Pending banner set for start-of-day.");
        }

        // ---------- Snapshot helpers ----------
        private void WriteSnapshot(string slot, int day, string nextScene)
        {
            var blob = new SnapshotBlob
            {
                day = day,
                scene = string.IsNullOrEmpty(nextScene)
                    ? PlayerPrefs.GetString(SceneKey(slot), string.Empty)
                    : nextScene,
                epochTicks = DateTime.UtcNow.Ticks.ToString(),
                entries = new List<SnapshotEntry>()
            };

            // Always include TimeManager's own headers in the blob
            blob.entries.Add(new SnapshotEntry { key = DayKey(slot), type = PrefType.Int.ToString(), value = day.ToString() });
            if (!string.IsNullOrEmpty(nextScene))
                blob.entries.Add(new SnapshotEntry { key = SceneKey(slot), type = PrefType.String.ToString(), value = nextScene });

            // NEW: include drone status in snapshot (so our copy is the source of truth)
            blob.entries.Add(new SnapshotEntry
            {
                key = DroneStatusKey(slot),
                type = PrefType.Int.ToString(),
                value = (DRONESTATUS ? 1 : 0).ToString()
            });

            // Include registered keys (opt-in).
            foreach (var kv in s_registered)
            {
                string k = kv.Key;
                var t = kv.Value;

                var entry = new SnapshotEntry { key = k, type = t.ToString(), value = "" };

                switch (t)
                {
                    case PrefType.Int: entry.value = PlayerPrefs.GetInt(k, 0).ToString(); break;
                    case PrefType.Float: entry.value = PlayerPrefs.GetFloat(k, 0f).ToString("R"); break;
                    case PrefType.String: entry.value = PlayerPrefs.GetString(k, ""); break;
                }

                blob.entries.Add(entry);
            }

            string json = JsonUtility.ToJson(blob);
            PlayerPrefs.SetString(SnapKey(slot), json);
            // validity is marked later alongside header writes
        }

        private void TryRestoreSnapshotIfNotStamped(string slot)
        {
            int valid = PlayerPrefs.GetInt(ValidKey(slot), 0);
            if (valid == 1) return; // already stamped OK

            string json = PlayerPrefs.GetString(SnapKey(slot), string.Empty);
            if (string.IsNullOrEmpty(json)) return; // nothing to restore

            try
            {
                var blob = JsonUtility.FromJson<SnapshotBlob>(json);
                if (blob == null || blob.entries == null) return;

                foreach (var e in blob.entries)
                {
                    if (string.IsNullOrEmpty(e?.key) || string.IsNullOrEmpty(e.type)) continue;

                    if (e.type == PrefType.Int.ToString())
                    {
                        if (int.TryParse(e.value, out int v)) PlayerPrefs.SetInt(e.key, v);
                    }
                    else if (e.type == PrefType.Float.ToString())
                    {
                        if (float.TryParse(e.value, out float fv)) PlayerPrefs.SetFloat(e.key, fv);
                    }
                    else if (e.type == PrefType.String.ToString())
                    {
                        PlayerPrefs.SetString(e.key, e.value ?? "");
                    }
                }

                // Stamp restored snapshot as valid and set epoch
                PlayerPrefs.SetInt(ValidKey(slot), 1);
                PlayerPrefs.SetString(EpochKey(slot), blob.epochTicks ?? DateTime.UtcNow.Ticks.ToString());
                PlayerPrefs.Save();

                Debug.Log("[TimeManager] Snapshot restored (no valid stamp found on boot).");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TimeManager] Snapshot restore failed: {ex.Message}");
            }
        }

        // ---------- Helpers ----------
        private static bool IsLoadingSceneName(string name)
        {
            // Recognize both the default and your actual scene name
            return name == LoadingScreen.LoadingSceneName || name == "Loading Scene";
        }

        private static bool IsLoadingSceneActive()
        {
            var active = SceneManager.GetActiveScene().name;
            return IsLoadingSceneName(active);
        }

        private void LoadSceneOrMainMenu(string preferred)
        {
            string s = string.IsNullOrEmpty(preferred) ? MainMenuSceneName : preferred;

            // Try LoadingScreen first
            try
            {
                LoadingScreen.Load(s);
                return;
            }
            catch { /* fall through */ }

            // Fallback direct load of preferred
            try
            {
                SceneManager.LoadScene(s);
                return;
            }
            catch { /* fall through */ }

            // Final fallback: MainMenu
            if (s != MainMenuSceneName)
            {
                try { SceneManager.LoadScene(MainMenuSceneName); }
                catch { Debug.LogError("[TimeManager] Failed to load both preferred scene and MainMenu."); }
            }
        }

        // ---------- Static helpers ----------
        public static bool HasSave(string slot = saveSlotKey)
        {
            return PlayerPrefs.HasKey(slot + "_SavedDay") ||
                   PlayerPrefs.HasKey(slot + "_LastScene");
        }

        public static string GetLastSceneOrDefault(string fallback, string slot = saveSlotKey)
        {
            return PlayerPrefs.GetString(slot + "_LastScene", fallback);
        }
    }
}
