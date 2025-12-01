using UnityEngine;
using UnityEngine.UI;

namespace DRONER.UI
{
    /// <summary>
    /// Displays a notification when a day passes and the game auto-saves
    /// </summary>
    public class DaySaveNotification : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject notificationPanel;
        [SerializeField] private Text dayText;
        [SerializeField] private Text saveText;
        
        [Header("Notification Settings")]
        [SerializeField] private float displayDuration = 3.0f;
        [SerializeField] private bool pauseGameWhileShowing = false;
        
        // Internal tracking 
        private float timer = 0f;
        private bool isShowingNotification = false;

        private void OnEnable()
        {
            if (DRONER.Managers.TimeManager.Instance != null)
            {
                // Subscribe to new parameterless OnDayChanged
                DRONER.Managers.TimeManager.Instance.OnDayChanged += OnDayChanged;
            }
        }

        private void OnDisable()
        {
            if (DRONER.Managers.TimeManager.Instance != null)
            {
                DRONER.Managers.TimeManager.Instance.OnDayChanged -= OnDayChanged;
            }
        }

        private void Start()
        {
            if (notificationPanel != null)
            {
                notificationPanel.SetActive(false);
            }
        }

        private void Update()
        {
            if (isShowingNotification)
            {
                timer += Time.unscaledDeltaTime;
                
                if (timer >= displayDuration)
                {
                    HideNotification();
                }
            }
        }

        /// <summary>
        /// Handler for when a day changes
        /// </summary>
        private void OnDayChanged()
        {
            // Get current day from TimeManager
            int day = DRONER.Managers.TimeManager.Instance.CurrentDay;
            ShowNotification(day);
        }

        public void ShowNotification(int day)
        {
            if (notificationPanel == null) return;
            
            if (dayText != null)
            {
                dayText.text = "Day " + day;
            }
            
            if (saveText != null)
            {
                saveText.text = "Game Saved";
            }
            
            notificationPanel.SetActive(true);
            
            if (pauseGameWhileShowing)
            {
                Time.timeScale = 0f;
            }
            
            timer = 0f;
            isShowingNotification = true;
        }

        private void HideNotification()
        {
            if (notificationPanel == null) return;
            
            notificationPanel.SetActive(false);
            
            if (pauseGameWhileShowing)
            {
                Time.timeScale = 1f;
            }
            
            isShowingNotification = false;
        }
    }
}
