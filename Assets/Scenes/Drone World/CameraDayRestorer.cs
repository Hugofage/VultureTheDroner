using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using DRONER.Managers;

public class CameraDayRestorer : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Assign your Player root explicitly if you can. If null, we'll fall back to tag search.")]
    public Transform playerOverride;
    [Tooltip("Tag on the Player root (parent that moves the camera) if no override is set.")]
    public string playerTag = "Player";
    [Tooltip("Also store/restore Camera.main's LOCAL rotation (pitch/roll) if it's a child of the Player.")]
    public bool includeCameraLocalRotation = true;

    [Header("Exit / Scene Switching (optional)")]
    public bool handleExitKey = true;
    public KeyCode exitKey = KeyCode.Escape;
    [Tooltip("Scene to load when Exit is pressed or SwitchToInspectorTarget() is called.")]
    public string exitTargetScene = "MainMenu";

    [Header("Timing")]
    [Tooltip("After scene load, how long to wait for the Player (in THIS scene) to appear.")]
    public float waitForPlayerTimeout = 1.0f;

    [Header("Logging")]
    public bool logSaves = true;
    public bool logRestores = true;
    public bool verboseLogs = false;

    // ===== Per-day, per-scene cache (static survives scene changes; this component does not) =====
    [System.Serializable]
    private struct PoseData
    {
        public Vector3 playerPos;
        public Quaternion playerRot;
        public Quaternion camLocalRot;
        public bool hasCamLocalRot;
    }
    private static readonly Dictionary<string, PoseData> Cache = new();

    // ===== Sticky refs + last-known pose so we can save even if Player is already disabled =====
    private Transform _player;                 // resolved once (override or by tag)
    private Transform _playerCam;              // Camera.main under player (optional)
    private Vector3 _lastPos;
    private Quaternion _lastRot;
    private Quaternion _lastCamLocalRot;
    private bool _hasCamLocal;

    // ---------- Lifecycle ----------
    private void OnEnable()
    {
        // Hook scene events
        SceneManager.activeSceneChanged += OnActiveSceneChanged; // save BEFORE unload
        SceneManager.sceneUnloaded += OnSceneUnloaded;      // best-effort fallback
        SceneManager.sceneLoaded += OnSceneLoaded;        // restore AFTER load

        // Resolve player & cache ASAP
        StartCoroutine(CapturePlayerRefCoroutine());

        // Kick off restore for this scene
        StartCoroutine(RestoreNextFrame(SceneManager.GetActiveScene()));
    }

    private void OnDisable()
    {
        // Save a final time; will use last-known pose if live Player is already gone
        SavePoseForScene(SceneManager.GetActiveScene(), "OnDisable");
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Update()
    {
        if (handleExitKey && Input.GetKeyDown(exitKey))
        {
            if (verboseLogs) Debug.Log($"[CamRestorer] Exit → save & load '{exitTargetScene}'");
            SwitchToInspectorTarget();
        }

        // Keep last-known pose fresh (cheap; in-memory only).
        if (_player != null)
        {
            _lastPos = _player.position;
            _lastRot = _player.rotation;

            if (includeCameraLocalRotation)
            {
                if (_playerCam == null) _playerCam = FindChildMainCameraOf(_player);
                if (_playerCam != null)
                {
                    _lastCamLocalRot = _playerCam.localRotation;
                    _hasCamLocal = true;
                }
            }
        }
    }

    // ---------- Public inspector-friendly APIs ----------
    public void SwitchToInspectorTarget() => SwitchTo(exitTargetScene);

    public void SwitchTo(string sceneName)
    {
        SavePoseForScene(SceneManager.GetActiveScene(), "ManualSwitch");
        LoadingScreen.Load(sceneName);
        // Or: SceneManager.LoadScene(sceneName);
    }

    public static void ClearCacheForNewDay() => Cache.Clear(); // optional manual clear if you want

    // ---------- Scene hooks ----------
    private void OnActiveSceneChanged(Scene previous, Scene next)
    {
        if (previous.IsValid())
            SavePoseForScene(previous, "activeSceneChanged");
    }

    private void OnSceneUnloaded(Scene scene)
    {
        SavePoseForScene(scene, "sceneUnloaded"); // may be too late but harmless
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StartCoroutine(RestoreNextFrame(scene));
    }

    // ---------- Resolve/capture Player early and keep refs ----------
    private IEnumerator CapturePlayerRefCoroutine()
    {
        // Small wait so Player can spawn/enable
        yield return null;

        var scene = SceneManager.GetActiveScene();
        float remaining = Mathf.Max(0f, waitForPlayerTimeout);

        // Prefer explicit override
        if (playerOverride != null)
            _player = playerOverride;

        // Else, find by tag in THIS scene, with timeout
        while (_player == null && remaining > 0f)
        {
            _player = FindPlayerInScene(scene);
            if (_player != null) break;
            remaining -= Time.unscaledDeltaTime;
            yield return null;
        }
        if (_player == null) _player = FindAnyActivePlayer();

        if (_player != null)
        {
            _lastPos = _player.position;
            _lastRot = _player.rotation;

            if (includeCameraLocalRotation)
            {
                _playerCam = FindChildMainCameraOf(_player);
                if (_playerCam != null)
                {
                    _lastCamLocalRot = _playerCam.localRotation;
                    _hasCamLocal = true;
                }
            }

            if (verboseLogs) Debug.Log($"[CamRestorer] Captured Player ref '{_player.name}' in scene '{scene.name}'.");
        }
        else if (verboseLogs)
        {
            Debug.Log($"[CamRestorer] No Player found in '{scene.name}' (override/tag). Will keep trying on restore.");
        }
    }

    // ---------- Save / Restore ----------
    private void SavePoseForScene(Scene scene, string reason)
    {
        if (!scene.IsValid()) return;

        // Use a LIVE Player in this scene if possible
        Transform live = FindPlayerInScene(scene);
        PoseData data;

        if (live != null)
        {
            data = new PoseData
            {
                playerPos = live.position,
                playerRot = live.rotation,
                hasCamLocalRot = false
            };

            var cam = includeCameraLocalRotation ? FindChildMainCameraOf(live) : null;
            if (cam != null)
            {
                data.camLocalRot = cam.localRotation;
                data.hasCamLocalRot = true;
            }

            // Refresh last-knowns
            _player = live;
            _lastPos = data.playerPos;
            _lastRot = data.playerRot;
            _playerCam = cam;
            if (data.hasCamLocalRot) { _lastCamLocalRot = data.camLocalRot; _hasCamLocal = true; }

            WriteToCache(scene.name, data, reason, false);
            return;
        }

        // If no live Player, but we HAVE last-known pose, write that (fallback)
        if (_player != null || _hasCamLocal || _lastPos != default || _lastRot != default)
        {
            data = new PoseData
            {
                playerPos = _lastPos,
                playerRot = _lastRot,
                camLocalRot = _lastCamLocalRot,
                hasCamLocalRot = _hasCamLocal
            };
            WriteToCache(scene.name, data, reason, true);
            return;
        }

        if (verboseLogs)
            Debug.Log($"[CamRestorer] Save skipped: no active '{playerTag}' and no cached pose for scene '{scene.name}' ({reason}).");
    }

    private void WriteToCache(string sceneName, PoseData data, string reason, bool fallback)
    {
        int day = CurrentDayOrZero();
        string key = $"{day}::{sceneName}";
        Cache[key] = data;

        if (logSaves)
        {
            string camInfo = data.hasCamLocalRot ? $" camLocalEuler={data.camLocalRot.eulerAngles}" : "";
            string fb = fallback ? " (fallback)" : "";
            Debug.Log($"[CamRestorer][SAVE{fb}] day={day} scene='{sceneName}' pos={data.playerPos} rot={data.playerRot.eulerAngles}{camInfo} reason={reason}");
        }
    }

    private IEnumerator RestoreNextFrame(Scene scene)
    {
        // Let scene init & TimeManager place if first-of-day
        yield return null;

        // Resolve Player for THIS scene (override first)
        Transform player = playerOverride;
        float remaining = Mathf.Max(0f, waitForPlayerTimeout);
        while (player == null && remaining > 0f)
        {
            player = FindPlayerInScene(scene);
            if (player != null) break;
            remaining -= Time.unscaledDeltaTime;
            yield return null;
        }
        if (player == null) player = FindAnyActivePlayer();
        if (player == null) yield break;

        // Cache refs for later fallback saves
        _player = player;
        _lastPos = player.position;
        _lastRot = player.rotation;
        if (includeCameraLocalRotation)
        {
            _playerCam = FindChildMainCameraOf(player);
            if (_playerCam != null)
            {
                _lastCamLocalRot = _playerCam.localRotation;
                _hasCamLocal = true;
            }
        }

        int day = CurrentDayOrZero();
        string key = $"{day}::{scene.name}";

        if (Cache.TryGetValue(key, out var data))
        {
            TeleportSafely(player, data.playerPos, data.playerRot);

            if (includeCameraLocalRotation && data.hasCamLocalRot)
            {
                var cam = FindChildMainCameraOf(player);
                if (cam != null) cam.localRotation = data.camLocalRot;
            }

            if (logRestores)
            {
                string camInfo = data.hasCamLocalRot ? $" camLocalEuler={data.camLocalRot.eulerAngles}" : "";
                Debug.Log($"[CamRestorer][RESTORE] day={day} scene='{scene.name}' pos={data.playerPos} rot={data.playerRot.eulerAngles}{camInfo}");
            }
        }
        else if (verboseLogs)
        {
            Debug.Log($"[CamRestorer] No cache for (day {day}, scene '{scene.name}') — leaving TimeManager spawn as-is.");
        }
    }

    // ---------- Helpers ----------
    private Transform FindPlayerInScene(Scene scene)
    {
        if (playerOverride != null) return playerOverride;
        if (!scene.IsValid()) return null;

        var players = GameObject.FindGameObjectsWithTag(playerTag);
        foreach (var go in players)
            if (go != null && go.activeInHierarchy && go.scene == scene)
                return go.transform;
        return null;
    }

    private Transform FindAnyActivePlayer()
    {
        if (playerOverride != null) return playerOverride;
        var players = GameObject.FindGameObjectsWithTag(playerTag);
        foreach (var go in players)
            if (go != null && go.activeInHierarchy)
                return go.transform;
        return null;
    }

    private Transform FindChildMainCameraOf(Transform player)
    {
        var cam = Camera.main ? Camera.main.transform : null;
        if (cam == null) return null;
        for (var p = cam.parent; p != null; p = p.parent)
            if (p == player) return cam;
        return null;
    }

    private int CurrentDayOrZero() => TimeManager.Instance != null ? TimeManager.Instance.currentDay : 0;

    private void TeleportSafely(Transform target, Vector3 pos, Quaternion rot)
    {
        var cc = target.GetComponent<CharacterController>();
        var rb = target.GetComponent<Rigidbody>();

        bool ccWasEnabled = false;
        if (cc) { ccWasEnabled = cc.enabled; cc.enabled = false; }

        bool rbWasKinematic = false;
        if (rb)
        {
            rbWasKinematic = rb.isKinematic;
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        target.rotation = rot;
        target.position = pos;

        if (rb) rb.isKinematic = rbWasKinematic;
        if (cc) cc.enabled = ccWasEnabled;
    }
}
