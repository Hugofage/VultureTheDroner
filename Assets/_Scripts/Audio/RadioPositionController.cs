using UnityEngine;

namespace DRONER.Audio
{
    /// <summary>
    /// Controls radio channel selection based on position.
    /// Supports dynamic DeliveryRadioX channels based on current job index.
    /// </summary>
    public class RadioPositionController : MonoBehaviour
    {
        [Header("Channel Ranges")]
        public ChannelRange[] channelRanges;

        [Header("Settings")]
        [SerializeField] private float channelSwitchInterval = 5f;
        [SerializeField] private bool showDebugLogs = false;

        private float channelSwitchTimer;
        private string lastChannelName = null;

        private void Start()
        {
            channelSwitchTimer = Time.time;

            if (channelRanges == null || channelRanges.Length == 0)
            {
                Debug.LogWarning("No channel ranges defined in RadioPositionController", this);
            }
        }

        private void Update()
        {
            if (DRONER.Managers.AudioManager.Instance == null ||
                channelRanges == null ||
                channelRanges.Length == 0) return;

            float xPos = transform.localPosition.x;

            string newChannelName = DetermineCurrentChannel(xPos);

            if (string.IsNullOrEmpty(newChannelName))
            {
                if (!string.IsNullOrEmpty(lastChannelName))
                {
                    DRONER.Managers.AudioManager.Instance.PlayFallbackRadioTrack();

                    if (showDebugLogs)
                        Debug.Log($"[RadioPositionController] Left channel '{lastChannelName}', playing fallback.");

                    lastChannelName = null;
                }
                return;
            }

            if (newChannelName != lastChannelName)
            {
                bool allowImmediate = string.IsNullOrEmpty(lastChannelName);

                if (allowImmediate || Time.time - channelSwitchTimer >= channelSwitchInterval)
                {
                    channelSwitchTimer = Time.time;
                    lastChannelName = newChannelName;

                    DRONER.Managers.AudioManager.Instance.SetRadioChannel(newChannelName);

                    if (showDebugLogs)
                        Debug.Log($"[RadioPositionController] Switched to channel: {newChannelName} (x={xPos:F2})");
                }
                else
                {
                    if (showDebugLogs)
                        Debug.Log($"[RadioPositionController] Channel '{newChannelName}' detected but waiting for interval.");
                }
            }
        }

        /// <summary>
        /// Determines which radio channel should be active based on local X position.
        /// Includes dynamic DeliveryRadioX support.
        /// </summary>
        private string DetermineCurrentChannel(float xPos)
        {
            foreach (var range in channelRanges)
            {
                if (xPos >= range.minX && xPos <= range.maxX)
                {
                    if (range.isDeliveryRadio)
                    {
                        int job = DeliveryManager.Instance?.activeJobIndex ?? -1;
                        if (job < 0) return null;

                        return "DeliveryRadio" + (job + 1);
                    }

                    return range.channelName;
                }
            }
            return null;
        }

        private void OnDrawGizmosSelected()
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
                string label = range.isDeliveryRadio ?
                    $"Delivery Radio Zone ({range.minX} → {range.maxX})" :
                    $"Channel: {range.channelName}";

                UnityEditor.Handles.Label(minPos + Vector3.up * 0.3f, label);
#endif
            }
        }
    }

    [System.Serializable]
    public class ChannelRange
    {
        public float minX;
        public float maxX;
        public string channelName;

        [Tooltip("If true, this range plays DeliveryRadioX based on job index.")]
        public bool isDeliveryRadio;
    }
}
