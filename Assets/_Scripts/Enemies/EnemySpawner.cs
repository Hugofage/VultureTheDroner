// CHUNK 1/3 — FULL PATCHED ENEMYSPAWNER — START HERE
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public class EnemySpawner : MonoBehaviour
{
    // Camera velocity tracking (legacy fallback)
    private Vector3 lastCamPos;
    private Vector3 camVelocity;
    private bool camVelInit = false;

    // NEW: true drone velocity source
    private BirdFirstPersonController droneController;

    // ---------------- Prefabs ----------------
    [Header("Prefabs")]
    public GameObject enemyPrefab;
    public GameObject bulletPrefab; // assign in Inspector

    public bool isDead;
    public static bool AnyEngagedGlobal = false;
    public static void ResetGlobalEngagement() => AnyEngagedGlobal = false;

    // ---------------- Time / Day ----------------
    [Header("TimeManager (by Tag)")]
    public bool useTimeManager = true;
    public string timeManagerTag = "TimeManager";
    public int dayIndexBase = 1;

    [Header("Day Control")]
    public int forceDay = 0;

    // ---------------- Scene Mode ----------------
    [Header("Scene Mode")]
    public bool isDroneworldScene = true;

    // ---------------- Engagement ----------------
    [Header("Engagement / Notice")]
    public string cameraTag = "MainCamera";
    public float engageRadius = 1200f;
    public float engageSpeed = 1.2f;
    public float muzzleHeight = 1.5f;

    [Header("Movement Speeds")]
    public float passiveSpeedMin = 0.2f;
    public float passiveSpeedMax = 0.6f;

    // ---------------- Firing ----------------
    [Header("Firing")]
    public float bulletSpeed = 30f;
    public float bulletFireRate = 0.05f;
    public float bulletLifetime = 10f;
    public float shootInterval = 5f;
    public float shootDuration = 2f;
    public float fireRange = 20f;
    public float defaultVerticalAngleOffset = 0f;

    // ---------------- Audio ----------------
    [Header("Audio (optional)")]
    public bool enableShootSfx = false;
    public AudioClip shootSfx;

    [Range(0f, 1f)]
    public float shootSfxVolume = 0.8f;

    [Header("Audio Source Config")]
    public float shotMinDistance = 1f;
    public float shotMaxDistance = 9000f;
    public bool useDoppler = false;

    // ---------------- Persistence ----------------
    [Header("Persistence / Autopause")]
    public string mainMenuSceneName = "MainMenu";

    // ---------------- Leader Band Constraint ----------------
    [Header("Leader Band Constraint")]
    public float leaderMinDistance = 2.5f;
    public float leaderMaxDistance = 12f;
    public float leaderBandGain = 1.25f;
    public bool leaderBandUseDeltaTime = true;

    // ---------------- Squad generation ----------------
    public enum Formation { Grid, Ring }

    [Header("Squad Generation")]
    public int minUnitsPerSquad = 4;
    public int maxUnitsPerSquad = 5;
    public Formation formation = Formation.Grid;
    public float unitSpacingOrRadius = 6f;
    public float positionJitter = 0.75f;
    public bool parentUnitsUnderSquad = true;

    // ---------------- Grounding ----------------
    public enum GroundMode { Terrain, LayerMask, Tag, AnyCollider }

    [Header("Ground Projection (Y handling)")]
    public bool projectToGround = true;
    public GroundMode groundMode = GroundMode.Terrain;
    public LayerMask groundMask = ~0;
    public string groundTag = "ground";
    public float spawnHeightOffset = 1f;
    public float defaultY = 0f;
    public float raycastHeight = 2000f;
    public float raycastDistance = 5000f;

    // ---------------- Debug ----------------
    [Header("Debug")]
    public bool debugLogs = true;
    public bool debugGroundLogs = false;

    // ---------------- Damping ----------------
    [Header("Damping (reduce pendulum)")]
    public float followerSmoothing = 10f;

    // ---------------- Public state ----------------
    public enum SoldierStatus { Idle, Engaged, Searching }

    public struct SoldierInfo
    {
        public int squad;
        public int index;
        public Vector3 position;
        public Vector3 velocity;
        public SoldierStatus status;
        public Vector3 lastKnownTarget;
    }

    public event Action<int, int, SoldierStatus> SoldierStatusChanged;

    // ---------------- Internal state ----------------
    [Serializable]
    private class SoldierState
    {
        public Vector3 position;
        public Vector3 velocity;
        public bool engagedEver;

        public bool burstActive;
        public float shootCooldown;
        public float burstTimer;
        public float fireTimer;
        public float verticalAngleOffset;

        public SoldierStatus status;
        public Vector3 lastKnownTarget;

        public bool wasInRangePrev;
        public float lastSeenCameraTime;

        public bool isDead = false;
    }

    [Serializable]
    private class SquadState
    {
        public Vector3 center;
        public List<SoldierState> troops = new List<SoldierState>();
        public int leaderIndex = -1;
    }

    [Serializable]
    private class DayState
    {
        public List<SquadState> squads = new List<SquadState>();
    }

    private class SoldierRuntime
    {
        public SoldierState state;
        public GameObject go;
        public AudioSource audio;
    }

    private class SquadRuntime
    {
        public Transform parent;
        public Vector3 center;
        public readonly List<SoldierRuntime> units = new List<SoldierRuntime>();
    }

    private readonly List<SquadRuntime> activeSquads = new List<SquadRuntime>();
    private DayState todayState = null;
    private int currentDay = -1;
    private int lastProcessedDay = -1;

    private Transform cachedCamera;

    private readonly Dictionary<SoldierState, AudioSource> audioBySoldier = new Dictionary<SoldierState, AudioSource>();

    private static EnemySpawner instance;
    private string originScene;
    private bool pausedInMenu = false;

    // ---------------- 21-day schedule (unchanged) ----------------
    public static Vector3[] GetDay(int day1Based)
    {
        if (day1Based <= 1) return Day01;
        if (day1Based == 2) return Day02;
        if (day1Based == 3) return Day03;
        if (day1Based == 4) return Day04;
        if (day1Based == 5) return Day05;
        if (day1Based == 6) return Day06;
        if (day1Based == 7) return Day07;
        if (day1Based == 8) return Day08;
        if (day1Based == 9) return Day09;
        if (day1Based == 10) return Day10;
        if (day1Based == 11) return Day11;
        if (day1Based == 12) return Day12;
        if (day1Based == 13) return Day13;
        if (day1Based == 14) return Day14;
        if (day1Based == 15) return Day15;
        if (day1Based == 16) return Day16;
        if (day1Based == 17) return Day17;
        if (day1Based == 18) return Day18;
        if (day1Based == 19) return Day19;
        if (day1Based == 20) return Day20;
        return Day21;
    }

    // (your Day01...Day21 arrays remain exactly unchanged here)
    // CHUNK 2/3 — CONTINUE PASTING DIRECTLY AFTER CHUNK 1

    public static readonly Vector3[] Day01 = { new Vector3(6500f, 0f, 3500f), new Vector3(3000f, 0f, 7500f), };
    public static readonly Vector3[] Day02 = { new Vector3(8000f, 0f, 2500f), new Vector3(4500f, 0f, 6500f), };
    public static readonly Vector3[] Day03 = { new Vector3(6000f, 0f, 2200f), new Vector3(2500f, 0f, 5800f), };
    public static readonly Vector3[] Day04 = { new Vector3(7500f, 0f, 2400f), new Vector3(2800f, 0f, 7200f), new Vector3(5200f, 0f, 3800f), };
    public static readonly Vector3[] Day05 ={ new Vector3(6200f, 0f, 4600f),  new Vector3(3300f, 0f, 2500f), new Vector3(4100f, 0f, 7100f),};
    public static readonly Vector3[] Day06 = { new Vector3(4800f, 0f, 3200f), new Vector3(6800f, 0f, 4200f), new Vector3(2900f, 0f, 5900f), };
    public static readonly Vector3[] Day07 = { new Vector3(5400f, 0f, 4800f), new Vector3(6100f, 0f, 7800f), new Vector3(8200f, 0f, 2600f), };
    public static readonly Vector3[] Day08 = { new Vector3(2700f, 0f, 4100f), new Vector3(6400f, 0f, 6600f), new Vector3(7200f, 0f, 2300f), new Vector3(3500f, 0f, 5200f), };
    public static readonly Vector3[] Day09 = { new Vector3(2300f, 0f, 5400f), new Vector3(5800f, 0f, 2000f), new Vector3(6900f, 0f, 4500f), new Vector3(3600f, 0f, 7600f), };
    public static readonly Vector3[] Day10 = { new Vector3(7000f, 0f, 3000f), new Vector3(3200f, 0f, 6800f), new Vector3(4500f, 0f, 2400f), new Vector3(6200f, 0f, 5200f), };
    public static readonly Vector3[] Day11 = { new Vector3(2800f, 0f, 6000f), new Vector3(5200f, 0f, 3600f), new Vector3(6600f, 0f, 7400f), new Vector3(8000f, 0f, 2800f), };
    public static readonly Vector3[] Day12 = { new Vector3(3400f, 0f, 7000f), new Vector3(6200f, 0f, 2000f), new Vector3(2600f, 0f, 6400f), new Vector3(7300f, 0f, 3500f), new Vector3(4800f, 0f, 5600f), };
    public static readonly Vector3[] Day13 = { new Vector3(5900f, 0f, 7200f), new Vector3(3600f, 0f, 2800f), new Vector3(6800f, 0f, 7000f), new Vector3(2400f, 0f, 8000f), new Vector3(7800f, 0f, 2600f), };
    public static readonly Vector3[] Day14 = { new Vector3(5200f, 0f, 8000f), new Vector3(3000f, 0f, 3400f), new Vector3(6400f, 0f, 5800f), new Vector3(2000f, 0f, 7300f), new Vector3(8000f, 0f, 2200f), };
    public static readonly Vector3[] Day15 = { new Vector3(2800f, 0f, 2300f), new Vector3(3700f, 0f, 3400f), new Vector3(4600f, 0f, 5100f), new Vector3(6500f, 0f, 6600f), new Vector3(5400f, 0f, 7800f), };
    public static readonly Vector3[] Day16 = { new Vector3(6900f, 0f, 4800f), new Vector3(6200f, 0f, 7000f), new Vector3(3300f, 0f, 6200f), new Vector3(5200f, 0f, 3000f), new Vector3(4100f, 0f, 5600f), };
    public static readonly Vector3[] Day17 = { new Vector3(4300f, 0f, 3200f), new Vector3(3100f, 0f, 4400f), new Vector3(2500f, 0f, 5200f), new Vector3(3600f, 0f, 6400f), new Vector3(4900f, 0f, 7600f), new Vector3(7000f, 0f, 2800f), };
    public static readonly Vector3[] Day18 = { new Vector3(6000f, 0f, 3400f), new Vector3(6800f, 0f, 4600f), new Vector3(5200f, 0f, 5400f), new Vector3(2900f, 0f, 6200f), new Vector3(4100f, 0f, 7000f), new Vector3(6300f, 0f, 8000f), };
    public static readonly Vector3[] Day19 = { new Vector3(2400f, 0f, 7800f), new Vector3(3300f, 0f, 6900f), new Vector3(4200f, 0f, 6100f), new Vector3(5100f, 0f, 4900f), new Vector3(6000f, 0f, 4100f), new Vector3(7200f, 0f, 3000f), };
    public static readonly Vector3[] Day20 = { new Vector3(8000f, 0f, 2400f), new Vector3(6900f, 0f, 3300f), new Vector3(5900f, 0f, 4500f), new Vector3(4800f, 0f, 5600f), new Vector3(3600f, 0f, 6400f), new Vector3(2600f, 0f, 7200f), };
    public static readonly Vector3[] Day21 = { new Vector3(2200f, 0f, 2200f), new Vector3(6500f, 0f, 8000f), new Vector3(2800f, 0f, 7800f), new Vector3(8000f, 0f, 2600f), new Vector3(5000f, 0f, 5000f), new Vector3(6200f, 0f, 6800f), };

    // ---------------- Persistence hooks ----------------
    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);

        originScene = SceneManager.GetActiveScene().name;
    }

    private void OnEnable()
    {
        SceneManager.activeSceneChanged += OnActiveSceneChanged;
    }

    private void OnDisable()
    {
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        if (currentDay > 0) SaveDayState(currentDay);
    }

    private void OnActiveSceneChanged(Scene oldScene, Scene newScene)
    {
        EnemySpawner.ResetGlobalEngagement();
        pausedInMenu = (newScene.name == mainMenuSceneName);

        if (pausedInMenu)
        {
            DespawnAllActiveSquads();
            if (currentDay > 0) SaveDayState(currentDay);
        }
        else
        {
            CacheCamera();
            if (todayState == null)
            {
                currentDay = GetCurrentDayFollowForce();
                lastProcessedDay = currentDay;
                OnStartOrDayChange();
            }
            else if (isDroneworldScene)
            {
                InstantiateFromState();
            }
        }
    }

    // ---------------- Unity lifecycle ----------------
    private void Start()
    {
        pausedInMenu = (SceneManager.GetActiveScene().name == mainMenuSceneName);

        CacheCamera();
        currentDay = GetCurrentDayFollowForce();
        lastProcessedDay = currentDay;

        if (!pausedInMenu)
            OnStartOrDayChange();
    }

    private void Update()
    {
        if (pausedInMenu) return;

        int cd = GetCurrentDayFollowForce();
        if (cd != lastProcessedDay)
        {
            OnDayChange(lastProcessedDay, cd);
            lastProcessedDay = cd;
        }

        float dt = Time.deltaTime;
        TickEngagementAndMovement(dt);

        // --- LEGACY CAMERA VELOCITY (fallback only) ---
        if (cachedCamera)
        {
            if (!camVelInit)
            {
                lastCamPos = cachedCamera.position;
                camVelInit = true;
            }
            else
            {
                camVelocity = (cachedCamera.position - lastCamPos) / dt;
                lastCamPos = cachedCamera.position;
            }
        }

        if (isDroneworldScene)
            TickFiring(dt, cachedCamera);
    }

    private void OnStartOrDayChange()
    {
        currentDay = GetCurrentDayFollowForce();

        if (!LoadDayState(currentDay))
        {
            InitDayStateFromSchedule(currentDay);
            SaveDayState(currentDay);
        }

        if (isDroneworldScene)
            InstantiateFromState();
    }

    // =====================================================
    // PREDICTION: bullet intercept calculation
    // =====================================================
    private bool PredictInterceptPoint(
        Vector3 muzzle,
        Vector3 targetPos,
        Vector3 targetVel,
        float bulletSpeed,
        out Vector3 interceptPoint)
    {
        Vector3 relPos = targetPos - muzzle;
        float a = Vector3.Dot(targetVel, targetVel) - bulletSpeed * bulletSpeed;
        float b = 2f * Vector3.Dot(relPos, targetVel);
        float c = Vector3.Dot(relPos, relPos);

        float discriminant = b * b - 4f * a * c;

        if (discriminant < 0f)
        {
            interceptPoint = targetPos;
            return false;
        }

        float sqrtD = Mathf.Sqrt(discriminant);
        float t1 = (-b - sqrtD) / (2f * a);
        float t2 = (-b + sqrtD) / (2f * a);

        float t = float.MaxValue;
        if (t1 > 0f && t1 < t) t = t1;
        if (t2 > 0f && t2 < t) t = t2;

        if (t == float.MaxValue)
        {
            interceptPoint = targetPos;
            return false;
        }

        interceptPoint = targetPos + targetVel * t;
        return true;
    }

    private void OnDayChange(int prevDay, int newDay)
    {
        DespawnAllActiveSquads();
        DeleteSnapshot(prevDay);

        currentDay = newDay;
        todayState = null;
        if (!LoadDayState(currentDay))
        {
            InitDayStateFromSchedule(currentDay);
            SaveDayState(currentDay);
        }

        if (isDroneworldScene)
            InstantiateFromState();

        if (debugLogs) Debug.Log($"[Spawner:{name}] Switched day {prevDay} -> {newDay}");
    }

    private void DeleteSnapshot(int day)
    {
        string key = BuildStateKey(day);
        if (PlayerPrefs.HasKey(key))
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            if (debugLogs) Debug.Log($"[Spawner:{name}] Deleted DayState for day {day}.");
        }
    }
    // CHUNK 3/3 — PASTE DIRECTLY AFTER CHUNK 2

    private void DespawnAllActiveSquads()
    {
        for (int s = 0; s < activeSquads.Count; s++)
        {
            var sr = activeSquads[s];
            for (int i = 0; i < sr.units.Count; i++)
            {
                if (sr.units[i].go) Destroy(sr.units[i].go);
            }
            if (sr.parent) Destroy(sr.parent.gameObject);
        }
        activeSquads.Clear();
        audioBySoldier.Clear();
    }

    private string BuildStateKey(int day)
    {
        string scene = string.IsNullOrEmpty(originScene) ? SceneManager.GetActiveScene().name : originScene;
        return $"DAYSTATE:scene:{scene}:spawner:{name}:day:{day}";
    }

    private bool LoadDayState(int day)
    {
        string key = BuildStateKey(day);
        string json = PlayerPrefs.GetString(key, string.Empty);
        if (string.IsNullOrEmpty(json)) return false;

        todayState = JsonUtility.FromJson<DayState>(json);
        if (todayState == null || todayState.squads == null) return false;

        if (debugLogs)
            Debug.Log($"[Spawner:{name}] Loaded DayState for day {day}. squads={todayState.squads.Count}");
        return true;
    }

    private void SaveDayState(int day)
    {
        if (todayState == null) return;
        string key = BuildStateKey(day);
        string json = JsonUtility.ToJson(todayState);
        PlayerPrefs.SetString(key, json);
        PlayerPrefs.Save();
        if (debugLogs)
            Debug.Log($"[Spawner:{name}] Saved DayState for day {day}.");
    }

    public void SaveToday()
    {
        if (currentDay > 0) SaveDayState(currentDay);
    }

    public static void SaveAllInScene()
    {
        var spawners = FindObjectsOfType<EnemySpawner>(true);
        for (int i = 0; i < spawners.Length; i++)
            spawners[i].SaveToday();
        PlayerPrefs.Save();
    }
    private void DeleteAllDayStatesForThisSpawner()
    {
        string scene = SceneManager.GetActiveScene().name;
        for (int d = 1; d <= 21; d++)
        {
            string key = $"DAYSTATE:scene:{scene}:spawner:{name}:day:{d}";
            if (PlayerPrefs.HasKey(key)) PlayerPrefs.DeleteKey(key);
        }
    }

    public static void ResetRuntimeLedgerForSlot(string slot)
    {
        var spawners = FindObjectsOfType<EnemySpawner>(true);
        for (int i = 0; i < spawners.Length; i++)
        {
            spawners[i].DeleteAllDayStatesForThisSpawner();
        }
        PlayerPrefs.Save();
    }


    // ---------------- Squad Setup ----------------
    private void InitDayStateFromSchedule(int day)
    {
        todayState = new DayState();
        Vector3[] centers = GetDay(Mathf.Clamp(day, 1, 21));
        if (centers == null || centers.Length == 0)
        {
            if (debugLogs)
                Debug.LogWarning($"[Spawner:{name}] No centers for day {day}.");
            return;
        }

        for (int s = 0; s < centers.Length; s++)
        {
            Vector3 center = centers[s];
            if (projectToGround && TryProjectToGround(center, out var groundedCenter))
                center = groundedCenter;

            var squad = new SquadState { center = center };
            AssignInitialSoldierCoordsAroundCenter(squad);
            SeedInitialVelocities(squad);
            todayState.squads.Add(squad);
        }

        if (debugLogs)
            Debug.Log($"[Spawner:{name}] Init day {day} squads={todayState.squads.Count}");
    }

    private void AssignInitialSoldierCoordsAroundCenter(SquadState squad)
    {
        int units = UnityEngine.Random.Range(minUnitsPerSquad, maxUnitsPerSquad + 1);
        var offsets = BuildFormationOffsets(units, formation, unitSpacingOrRadius);

        for (int i = 0; i < offsets.Count; i++)
        {
            Vector3 local = offsets[i] + UnityEngine.Random.insideUnitSphere * positionJitter;
            local.y = 0f;
            Vector3 pos = squad.center + local;

            if (projectToGround && TryProjectToGround(pos, out var grounded))
                pos = grounded;

            var st = new SoldierState
            {
                position = pos,
                velocity = Vector3.zero,
                engagedEver = false,
                burstActive = false,
                shootCooldown = 0f,
                burstTimer = 0f,
                fireTimer = 0f,
                verticalAngleOffset = defaultVerticalAngleOffset,
                status = SoldierStatus.Idle,
                lastKnownTarget = Vector3.zero,
                wasInRangePrev = false,
                lastSeenCameraTime = -1f
            };
            squad.troops.Add(st);
        }
    }

    private void SeedInitialVelocities(SquadState squad)
    {
        for (int i = 0; i < squad.troops.Count; i++)
        {
            Vector2 dir2 = UnityEngine.Random.insideUnitCircle;
            if (dir2.sqrMagnitude < 0.001f)
                dir2 = Vector2.right;
            dir2.Normalize();

            float spd = Mathf.Clamp(UnityEngine.Random.Range(passiveSpeedMin, passiveSpeedMax), 0f, 100f);
            squad.troops[i].velocity = new Vector3(dir2.x, 0f, dir2.y) * spd;
        }
    }

    private void InstantiateFromState()
    {
        DespawnAllActiveSquads();
        if (todayState == null) return;

        for (int s = 0; s < todayState.squads.Count; s++)
        {
            var ss = todayState.squads[s];

            Transform squadParent = null;
            if (parentUnitsUnderSquad)
            {
                var go = new GameObject($"Squad_D{currentDay:00}_{s + 1}");
                go.transform.position = ss.center;
                squadParent = go.transform;
            }

            var sr = new SquadRuntime { parent = squadParent, center = ss.center };

            for (int i = 0; i < ss.troops.Count; i++)
            {
                var st = ss.troops[i];

                if (st.isDead)
                {
                    continue; // do not respawn dead units
                }

                GameObject enemy = Instantiate(enemyPrefab, st.position, Quaternion.identity, squadParent);
                ZeroPhysicsAndDisableAgent(enemy);
                ApplyBillboardTweaks(enemy);

                var src = enemy.AddComponent<AudioSource>();
                ConfigureShotAudioSource(src);

                var runtime = new SoldierRuntime { state = st, go = enemy, audio = src };
                sr.units.Add(runtime);
                audioBySoldier[st] = src;
            }

            activeSquads.Add(sr);
        }

        if (debugLogs)
            Debug.Log($"[Spawner:{name}] Instantiated {activeSquads.Count} squads");
    }

    private void ConfigureShotAudioSource(AudioSource src)
    {
        if (!src) return;

        src.playOnAwake = false;
        src.loop = false;
        src.spatialBlend = 1f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = Mathf.Max(0.01f, shotMinDistance);
        src.maxDistance = Mathf.Max(src.minDistance + 0.01f, shotMaxDistance);
        src.dopplerLevel = useDoppler ? 1f : 0f;
    }

    // ===========================================================
    // MOVEMENT AND ENGAGEMENT
    // ===========================================================
    private void TickEngagementAndMovement(float dt)
    {
        if (todayState == null) return;

        CacheCamera();
        bool hasCam = cachedCamera != null;
        Vector3 camPos = hasCam ? cachedCamera.position : Vector3.zero;

        if (hasCam)
        {
            // ---------- RANGE CHECK & LEADER SELECTION ----------
            for (int s = 0; s < todayState.squads.Count; s++)
            {
                var squad = todayState.squads[s];
                var troops = squad.troops;

                bool anyInRange = false;
                int newlyEnteredIdx = -1;
                float r2 = engageRadius * engageRadius;
                float now = Time.time;

                for (int i = 0; i < troops.Count; i++)
                {
                    var st = troops[i];
                    if (st.isDead) continue;

                    float d2 = (camPos - st.position).sqrMagnitude;
                    bool inRange = d2 <= r2;

                    if (inRange)
                    {
                        anyInRange = true;
                        st.lastSeenCameraTime = now;

                        if (!st.wasInRangePrev && newlyEnteredIdx < 0)
                            newlyEnteredIdx = i;
                    }

                    st.wasInRangePrev = inRange;
                }

                if (newlyEnteredIdx >= 0)
                {
                    squad.leaderIndex = newlyEnteredIdx;
                }
                else if (anyInRange)
                {
                    int best = squad.leaderIndex;
                    float bestTime = (best >= 0 && best < troops.Count)
                        ? troops[best].lastSeenCameraTime
                        : -1f;

                    for (int i = 0; i < troops.Count; i++)
                    {
                        if (troops[i].lastSeenCameraTime > bestTime)
                        {
                            best = i;
                            bestTime = troops[i].lastSeenCameraTime;
                        }
                    }

                    squad.leaderIndex = best;
                }

                // ---------- STATUS UPDATE ----------
                if (anyInRange)
                {
                    for (int i = 0; i < troops.Count; i++)
                    {
                        var st = troops[i];
                        if (st.isDead) continue;

                        st.engagedEver = true;
                        st.lastKnownTarget = camPos;

                        if (st.status != SoldierStatus.Engaged)
                        {
                            st.status = SoldierStatus.Engaged;
                            SoldierStatusChanged?.Invoke(s, i, st.status);
                        }
                    }
                }
                else
                {
                    for (int i = 0; i < troops.Count; i++)
                    {
                        var st = troops[i];
                        if (st.isDead) continue;

                        if (st.engagedEver)
                        {
                            if (st.status != SoldierStatus.Searching)
                            {
                                st.status = SoldierStatus.Searching;
                                SoldierStatusChanged?.Invoke(s, i, st.status);
                            }
                        }
                        else
                        {
                            if (st.status != SoldierStatus.Idle)
                            {
                                st.status = SoldierStatus.Idle;
                                SoldierStatusChanged?.Invoke(s, i, st.status);
                            }
                        }
                    }
                }
            }

            // ---------- FOLLOW LEADER ----------
            for (int s = 0; s < todayState.squads.Count; s++)
            {
                var squad = todayState.squads[s];
                var troops = squad.troops;

                Vector3 forwardDir = Vector3.zero;

                if (squad.leaderIndex >= 0 &&
                    squad.leaderIndex < troops.Count)
                {
                    var leader = troops[squad.leaderIndex];
                    if (!leader.isDead &&
                        leader.status == SoldierStatus.Engaged)
                    {
                        forwardDir = camPos - leader.position;
                        forwardDir.y = 0f;
                        if (forwardDir.sqrMagnitude > 0.001f)
                            forwardDir.Normalize();
                        else
                            forwardDir = Vector3.forward;

                        troops[squad.leaderIndex].velocity =
                            forwardDir * Mathf.Max(0.01f, engageSpeed);
                    }
                }

                Vector3 sharedVel = (forwardDir == Vector3.zero)
                    ? Vector3.zero
                    : forwardDir * Mathf.Max(0.01f, engageSpeed);

                float blend = 1f - Mathf.Exp(-Mathf.Max(0f, followerSmoothing) * dt);

                Vector3 leaderPos =
                    (squad.leaderIndex >= 0 && squad.leaderIndex < troops.Count)
                        ? troops[squad.leaderIndex].position
                        : Vector3.zero;

                for (int i = 0; i < troops.Count; i++)
                {
                    if (i == squad.leaderIndex) continue;
                    var st = troops[i];
                    if (st.isDead) continue;

                    if (st.status == SoldierStatus.Engaged)
                    {
                        Vector3 currentVel = st.velocity;

                        if (forwardDir != Vector3.zero)
                        {
                            Vector3 fwd = Vector3.Project(currentVel, forwardDir);
                            Vector3 lat = currentVel - fwd;
                            Vector3 target = sharedVel + lat;
                            st.velocity = Vector3.Lerp(currentVel, target, blend);
                        }
                        else
                        {
                            st.velocity = Vector3.Lerp(currentVel, Vector3.zero, blend * 0.5f);
                        }

                        Vector3 r = st.position - leaderPos;
                        r.y = 0f;
                        float d = r.magnitude;
                        if (d > 0.0001f)
                        {
                            float minD = Mathf.Max(0f, leaderMinDistance);
                            float maxD = Mathf.Max(minD + 0.01f, leaderMaxDistance);
                            float gain = Mathf.Max(0f, leaderBandGain);
                            float scale = leaderBandUseDeltaTime ? dt : 1f;

                            if (d < minD)
                            {
                                float excess = minD - d;
                                st.velocity += r.normalized * (excess * gain * scale);
                            }
                            else if (d > maxD)
                            {
                                float excess = d - maxD;
                                st.velocity += (-r.normalized) * (excess * gain * scale);
                            }
                        }

                        float maxSpd = Mathf.Max(engageSpeed, 2f);
                        float spd = st.velocity.magnitude;
                        if (spd > maxSpd)
                            st.velocity *= maxSpd / Mathf.Max(0.0001f, spd);

                        st.velocity.y = 0f;
                    }
                }
            }
        }

        // --------- GLOBAL FLAG ----------
        bool any = false;
        for (int s = 0; s < todayState.squads.Count && !any; s++)
        {
            foreach (var t in todayState.squads[s].troops)
            {
                if (!t.isDead && t.status == SoldierStatus.Engaged)
                {
                    any = true;
                    break;
                }
            }
        }
        AnyEngagedGlobal = any;

        MoveAllSoldiers(dt);
    }

    private void MoveAllSoldiers(float dt)
    {
        for (int s = 0; s < todayState.squads.Count; s++)
        {
            var troops = todayState.squads[s].troops;
            for (int i = 0; i < troops.Count; i++)
            {
                var st = troops[i];
                if (st.isDead) continue;

                if (st.status == SoldierStatus.Engaged)
                {
                    float maxSpd = Mathf.Max(engageSpeed, 2f);
                    if (st.velocity.magnitude > maxSpd)
                        st.velocity *= maxSpd / Mathf.Max(0.0001f, st.velocity.magnitude);
                    st.velocity.y = 0f;
                }

                st.position += st.velocity * dt;
                ClampSoldierToGround(st);
            }
        }

        for (int s = 0; s < activeSquads.Count; s++)
        {
            var sr = activeSquads[s];
            for (int i = 0; i < sr.units.Count; i++)
            {
                var unit = sr.units[i];
                if (unit.go)
                    unit.go.transform.position = unit.state.position;
            }
        }
    }

    // =====================================================
    // FIRING — WITH PREDICTION FIX
    // =====================================================
    private void TickFiring(float dt, Transform cam)
    {
        if (!cam || bulletPrefab == null) return;

        Vector3 camPos = cam.position;

        for (int s = 0; s < todayState.squads.Count; s++)
        {
            var troops = todayState.squads[s].troops;

            for (int i = 0; i < troops.Count; i++)
            {
                var st = troops[i];
                if (st.isDead) continue;

                st.shootCooldown += dt;

                if (!st.burstActive && st.shootCooldown >= shootInterval)
                {
                    float dist = Vector3.Distance(st.position, camPos);
                    if (dist <= fireRange)
                        BeginBurst(st);
                }

                if (st.burstActive)
                {
                    st.burstTimer += dt;
                    st.fireTimer += dt;

                    if (st.fireTimer >= Mathf.Max(0.01f, bulletFireRate))
                    {
                        FireOneShot(st, cam, i, s);
                        st.fireTimer = 0f;
                    }

                    if (st.burstTimer >= Mathf.Max(0.01f, shootDuration))
                    {
                        st.burstActive = false;
                    }
                }
            }
        }
    }

    private void BeginBurst(SoldierState st)
    {
        st.burstActive = true;
        st.burstTimer = 0f;
        st.fireTimer = 0f;
        st.shootCooldown = 0f;

        if (float.IsNaN(st.verticalAngleOffset))
            st.verticalAngleOffset = defaultVerticalAngleOffset;
    }

    private void FireOneShot(SoldierState st, Transform cam, int soldierIndex, int squadIndex)
    {
        Vector3 muzzlePos = st.position + Vector3.up * muzzleHeight;

        bool isLeaderShooter =
            todayState.squads[squadIndex].leaderIndex == soldierIndex;

        Vector3 aimPoint;

        // -----------------------------
        // NEW: Select correct velocity
        // -----------------------------
        Vector3 trueVel =
            droneController != null
                ? droneController.WorldVelocity
                : camVelocity;

        if (isLeaderShooter && trueVel.sqrMagnitude > 0.001f)
        {
            if (!PredictInterceptPoint(
                    muzzlePos,
                    cam.position,
                    trueVel,
                    bulletSpeed,
                    out aimPoint))
            {
                aimPoint = cam.position;
            }
        }
        else
        {
            // Side shooters use a simple spread
            aimPoint = cam.position;

            float spread = 2.5f;
            int pattern = soldierIndex % 4;
            switch (pattern)
            {
                case 0: aimPoint += cam.right * spread; break;
                case 1: aimPoint -= cam.right * spread; break;
                case 2: aimPoint += cam.up * spread; break;
                case 3: aimPoint -= cam.up * spread; break;
            }
        }

        Vector3 dir = (aimPoint - muzzlePos).normalized;
        Quaternion look = Quaternion.LookRotation(dir);
        look *= Quaternion.Euler(st.verticalAngleOffset, 0f, 0f);
        Vector3 shootDir = look * Vector3.forward;

        GameObject bullet = Instantiate(bulletPrefab, muzzlePos, Quaternion.LookRotation(shootDir));
        var rb = bullet.GetComponent<Rigidbody>();
        if (rb)
        {
            rb.isKinematic = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearVelocity = shootDir * bulletSpeed;
        }
        else
        {
            var mover = bullet.AddComponent<SimpleBulletMovement>();
            mover.direction = shootDir;
            mover.speed = bulletSpeed;
        }

        Destroy(bullet, bulletLifetime);

        if (enableShootSfx && shootSfx != null &&
            audioBySoldier.TryGetValue(st, out var src) && src)
        {
            src.PlayOneShot(shootSfx, shootSfxVolume);
        }
    }

    public class SimpleBulletMovement : MonoBehaviour
    {
        public float speed;
        public Vector3 direction;

        private void Update()
        {
            transform.position += direction * speed * Time.deltaTime;
        }
    }

    // =====================================================
    // UTILITIES
    // =====================================================
    private void CacheCamera()
    {
        if (cachedCamera && cachedCamera.gameObject.activeInHierarchy)
        {
            // also refresh drone controller
            if (droneController == null)
                droneController = cachedCamera.GetComponent<BirdFirstPersonController>();
            return;
        }

        if (!string.IsNullOrEmpty(cameraTag))
        {
            var camGO = GameObject.FindGameObjectWithTag(cameraTag);
            if (camGO)
                cachedCamera = camGO.transform;
        }

        if (!cachedCamera && Camera.main)
            cachedCamera = Camera.main.transform;

        if (cachedCamera && droneController == null)
            droneController = cachedCamera.GetComponent<BirdFirstPersonController>();
    }

    private int GetCurrentDayFollowForce()
    {
        if (forceDay > 0)
            return Mathf.Clamp(forceDay, 1, 21);

        return GetCurrentDay();
    }

    private int GetCurrentDay()
    {
        if (useTimeManager)
        {
            var tmGO = GameObject.FindGameObjectWithTag(timeManagerTag);
            if (tmGO)
            {
                var tm = tmGO.GetComponent<MonoBehaviour>();
                if (tm != null)
                {
                    var t = tm.GetType();

                    foreach (var name in new[] { "CurrentDay", "Day", "DayNumber" })
                    {
                        var p = t.GetProperty(name);
                        if (p != null && p.PropertyType == typeof(int))
                        {
                            int raw = (int)p.GetValue(tm);
                            return (dayIndexBase == 1) ? raw : raw + 1;
                        }
                    }

                    foreach (var name in new[] { "currentDay", "day", "dayIndex" })
                    {
                        var f = t.GetField(name);
                        if (f != null && f.FieldType == typeof(int))
                        {
                            int raw = (int)f.GetValue(tm);
                            return (dayIndexBase == 1) ? raw : raw + 1;
                        }
                    }
                }
            }
        }

        return 1;
    }

    private bool TryProjectToGround(Vector3 pos, out Vector3 grounded)
    {
        if (groundMode == GroundMode.Terrain && Terrain.activeTerrain != null)
        {
            float h = Terrain.activeTerrain.SampleHeight(pos) + Terrain.activeTerrain.transform.position.y;
            grounded = new Vector3(pos.x, h + spawnHeightOffset, pos.z);
            return true;
        }

        Vector3 from = pos + Vector3.up * Mathf.Abs(raycastHeight);
        float dist = Mathf.Max(raycastDistance, raycastHeight + 5f);
        RaycastHit hit;

        if (groundMode == GroundMode.LayerMask || groundMode == GroundMode.AnyCollider)
        {
            if (Physics.Raycast(from, Vector3.down, out hit, dist, groundMode == GroundMode.LayerMask ? groundMask : ~0))
            {
                grounded = hit.point + Vector3.up * spawnHeightOffset;
                return true;
            }
        }
        else if (groundMode == GroundMode.Tag)
        {
            if (Physics.Raycast(from, Vector3.down, out hit, dist))
            {
                if (hit.collider.CompareTag(groundTag))
                {
                    grounded = hit.point + Vector3.up * spawnHeightOffset;
                    return true;
                }
            }
        }

        grounded = pos + Vector3.up * defaultY;
        return false;
    }

    private void ClampSoldierToGround(SoldierState st)
    {
        if (TryProjectToGround(st.position, out var g))
        {
            g.x = st.position.x;
            g.z = st.position.z;
            st.position = g;
        }
    }

    private static void ZeroPhysicsAndDisableAgent(GameObject enemy)
    {
        if (!enemy) return;

        var rb = enemy.GetComponent<Rigidbody>();
        if (rb)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        var agent = enemy.GetComponent<NavMeshAgent>();
        if (agent)
            agent.enabled = false;
    }

    private void ApplyBillboardTweaks(GameObject enemy)
    {
        // left intentionally blank
    }

    private List<Vector3> BuildFormationOffsets(int units, Formation type, float spacingOrRadius)
    {
        var list = new List<Vector3>(units);

        if (type == Formation.Grid)
        {
            int cols = Mathf.CeilToInt(Mathf.Sqrt(units));
            int rows = Mathf.CeilToInt(units / (float)cols);
            float spacing = Mathf.Max(0.1f, spacingOrRadius);

            float x0 = -((cols - 1) * spacing) * 0.5f;
            float z0 = -((rows - 1) * spacing) * 0.5f;

            int idx = 0;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols && idx < units; c++, idx++)
                {
                    list.Add(new Vector3(x0 + c * spacing, 0f, z0 + r * spacing));
                }
            }
        }
        else
        {
            float radius = Mathf.Max(0.1f, spacingOrRadius);
            if (units == 1)
            {
                list.Add(Vector3.zero);
            }
            else
            {
                for (int i = 0; i < units; i++)
                {
                    float t = (i / (float)units) * Mathf.PI * 2f;
                    list.Add(new Vector3(Mathf.Cos(t) * radius, 0f, Mathf.Sin(t) * radius));
                }
            }
        }

        return list;
    }

    // =====================================================
    // DEATH PERSISTENCE
    // =====================================================
    public static void NotifyUnitKilled(GameObject enemyGO)
    {
        if (instance == null || instance.todayState == null) return;

        foreach (var squad in instance.activeSquads)
        {
            foreach (var unit in squad.units)
            {
                if (unit.go == enemyGO)
                {
                    unit.state.isDead = true;
                    instance.SaveToday();
                    return;
                }
            }
        }
    }
}
// END OF CHUNK 3/3 — FULL SCRIPT COMPLETE
