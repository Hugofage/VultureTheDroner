using UnityEngine;
using UnityEngine.SceneManagement;
using DRONER.Managers;
using DRONER.Upgrades;
using TMPro; // optional, only used if you use TMP

namespace DRONER.Gameplay
{
    /// <summary>
    /// Coordinate-based goal zone using world-space X/Z bounds (Y ignored).
    /// Reports inside/outside to TimeManager without colliders/triggers.
    ///
    /// Modified: Supports AutoPilot upgrade (ignores goal zone entirely).
    /// Modified: Optional UI text showing when AutoPilot is active.
    /// </summary>
    public class GoalZoneXZ_Box : MonoBehaviour
    {
        [Header("Target")]
        [Tooltip("Leave empty to auto-bind to Camera.main")]
        public Transform target;

        [Header("Bounds (world space, Y ignored)")]
        public float minX = -5f;
        public float maxX = 5f;
        public float minZ = -5f;
        public float maxZ = -5f;

        [Header("AutoPilot UI (optional)")]
        [Tooltip("Optional UI text that appears when AutoPilot upgrade is enabled.")]
        public GameObject autoPilotUI; // can be Text, TMP_Text, or any UI object

        [Header("Debug")]
        public bool logTransitions = false;

        private bool _inside; // last sent state

        // ---------- Unity lifecycle ----------

        private void Awake()
        {
            BindOrRebindTargetIfNeeded();
            EvaluateAndPush("[InitialEval]");
            SceneManager.sceneLoaded += OnSceneLoaded_Rebind;

            UpdateAutoPilotUI(); // check UI on load
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded_Rebind;
        }

        private void OnEnable()
        {
            EvaluateAndPush("[OnEnable]");
            UpdateAutoPilotUI();
        }

        private void Update()
        {
            EvaluateAndPush(null);
            UpdateAutoPilotUI();
        }

        private void OnSceneLoaded_Rebind(Scene scene, LoadSceneMode mode)
        {
            if (target == null)
                BindOrRebindTargetIfNeeded();

            EvaluateAndPush("[SceneLoaded]");
            UpdateAutoPilotUI();
        }

        private void BindOrRebindTargetIfNeeded()
        {
            if (target == null && Camera.main != null)
                target = Camera.main.transform;
        }

        // ---------- Core ----------

        private void EvaluateAndPush(string reason)
        {
            var mgr = UpgradeManager.Instance;

            // --- AUTOPILOT OVERRIDE ---
            if (mgr != null && mgr.IsEnabled("AutoPilot"))
            {
                if (_inside == false)
                {
                    _inside = true;

                    if (logTransitions)
                        Debug.Log("[GoalZoneXZ_Box] AutoPilot enabled → forcing inside goal zone");

                    // Always tell TimeManager the player is inside
                    TimeManager.Instance?.SetPlayerInRequiredZone(true);
                }

                return; // skip normal zone logic
            }

            // --- NORMAL LOGIC ---
            bool nowInside = ComputeInsideNow();
            if (nowInside == _inside) return;

            _inside = nowInside;

            if (logTransitions)
                Debug.Log($"[GoalZoneXZ_Box] inside={nowInside} {reason}");

            TimeManager.Instance?.SetPlayerInRequiredZone(nowInside);
        }

        private bool ComputeInsideNow()
        {
            if (target == null)
            {
                BindOrRebindTargetIfNeeded();
                if (target == null) return false;
            }

            Vector3 p = target.position;
            return p.x >= minX && p.x <= maxX && p.z >= minZ && p.z <= maxZ;
        }

        // ---------- UI Helper ----------

        private void UpdateAutoPilotUI()
        {
            if (!autoPilotUI) return;

            var mgr = UpgradeManager.Instance;
            bool hasAuto = mgr != null && mgr.IsEnabled("AutoPilot");

            if (autoPilotUI.activeSelf != hasAuto)
                autoPilotUI.SetActive(hasAuto);
        }

        // ---------- Editor helpers ----------

        private void OnValidate()
        {
            if (minX > maxX) { float t = minX; minX = maxX; maxX = t; }
            if (minZ > maxZ) { float t = minZ; minZ = maxZ; maxZ = t; }
        }

        private void OnDrawGizmosSelected()
        {
            float y = (target ? target.position.y : transform.position.y);
            Vector3 center = new Vector3((minX + maxX) * 0.5f, y, (minZ + maxZ) * 0.5f);
            Vector3 size = new Vector3(Mathf.Abs(maxX - minX), 0.1f, Mathf.Abs(maxZ - minZ));

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(center, size);

            if (target)
            {
                Gizmos.color = Color.yellow;
                Vector3 tp = new Vector3(target.position.x, y, target.position.z);
                Gizmos.DrawSphere(tp, 0.1f);
                Gizmos.DrawLine(center, tp);
            }
        }
    }
}
