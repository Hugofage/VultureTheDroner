using UnityEngine;

namespace DRONER.Audio
{
    public class OLD_PositionRadioController : MonoBehaviour
    {
        [Header("Channel Ranges")]
        public ChannelRange[] channelRanges;

        [Header("Debug")]
        [SerializeField] private bool showDebugLogs = true;
        private float _channelSwitchTimer;
        private float _debugLogTimer;
        private float _switchInterval = 5f; // Switch channel every 5 seconds
        private float _debugLogInterval = 3f; // Update debug log every 3 seconds
        private string _lastChannelName = null;

        [Header("References")]
        [SerializeField] private OLD_RadioManager radioManager;

        void OnValidate()
        {
            if (radioManager == null) radioManager = GetComponent<OLD_RadioManager>();
        }

        void Start()
        {
            if (radioManager == null)
            {
                Debug.LogError("RadioManager reference missing!", this);
                enabled = false;
                return;
            }
            _channelSwitchTimer = Time.time;
            _debugLogTimer = Time.time;
        }

        void Update()
        {
            if (radioManager == null || channelRanges == null || channelRanges.Length == 0) return;

            float xPos = transform.localPosition.x;
            string newChannelName = CalculateCurrentChannel(xPos);

            // --- Play fallback track while moving or in unassigned space ---
            if (string.IsNullOrEmpty(newChannelName))
            {
                if (radioManager != null)
                {
                    radioManager.PlayFallbackTrack();
                }
                return;
            }

            // Switch channel if needed
            if (Time.time - _channelSwitchTimer >= _switchInterval)
            {
                _channelSwitchTimer = Time.time;

                if (!string.IsNullOrEmpty(newChannelName) && newChannelName != _lastChannelName)
                {
                    _lastChannelName = newChannelName;
                    radioManager.SetChannelByName(newChannelName);
                }
            }

            // Debug log
            if (Time.time - _debugLogTimer >= _debugLogInterval)
            {
                _debugLogTimer = Time.time;

                if (!string.IsNullOrEmpty(newChannelName))
                {
                    Debug.Log($"[PositionRadioController] X={xPos:F2} -> Channel='{newChannelName}'", this);
                }
                else
                {
                    Debug.Log($"[PositionRadioController] X={xPos:F2} -> No channel assigned!", this);
                }
            }
        }

        string CalculateCurrentChannel(float xPos)
        {
            foreach (var range in channelRanges)
            {
                if (showDebugLogs)
                {
                    Debug.Log($"Checking '{range.channelName}': min={range.minX}, max={range.maxX}, pos={xPos}", this);
                }

                if (xPos >= range.minX && xPos <= range.maxX)
                {
                    if (showDebugLogs) Debug.Log($"Match found: '{range.channelName}' for pos {xPos}", this);
                    return range.channelName;
                }
            }
            return null;
        }

        void OnDrawGizmosSelected()
        {
            if (channelRanges == null) return;

            Gizmos.color = Color.cyan;
            foreach (var range in channelRanges)
            {
                Vector3 minPos = transform.TransformPoint(new Vector3(range.minX, 0, 0));
                Vector3 maxPos = transform.TransformPoint(new Vector3(range.maxX, 0, 0));
                Gizmos.DrawLine(minPos, maxPos);
                Gizmos.DrawSphere(minPos, 0.1f);
                Gizmos.DrawSphere(maxPos, 0.1f);

    #if UNITY_EDITOR
                UnityEditor.Handles.Label(minPos + Vector3.up * 0.3f, $"Channel: {range.channelName} Start");
                UnityEditor.Handles.Label(maxPos + Vector3.up * 0.3f, $"Channel: {range.channelName} End");
    #endif
            }
        }
    }
}
