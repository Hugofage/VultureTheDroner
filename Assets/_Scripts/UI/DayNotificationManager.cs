using UnityEngine;
using UnityEngine.UI;

namespace DRONER.UI
{
    public class DayNotificationManager : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject notificationCanvas;
        [SerializeField] private Text dayText;

        [Header("Settings")]
        [SerializeField] private float displayDuration = 3.0f;
        [SerializeField] private bool pauseGameDuringDisplay = false;

        private float timer = 0f;
        private bool isDisplaying = false;
        private float previousTimeScale = 1f;

        private void OnEnable()
        {
            if (DRONER.Managers.TimeManager.Instance != null)
            {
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
            if (notificationCanvas != null)
                notificationCanvas.SetActive(false);
        }

        private void Update()
        {
            if (!isDisplaying) return;

            timer += Time.unscaledDeltaTime;

            if (timer >= displayDuration)
                HideNotification();
        }

        // ✅ Updated to match new TimeManager event (no minutes)
        private void OnDayChanged()
        {
            ShowDayNotification(DRONER.Managers.TimeManager.Instance.currentDay);
        }

        public void ShowDayNotification(int day)
        {
            if (notificationCanvas == null) return;

            if (dayText != null)
                dayText.text = "Day " + day;

            notificationCanvas.SetActive(true);

            if (pauseGameDuringDisplay)
            {
                previousTimeScale = Time.timeScale;
                Time.timeScale = 0f;
            }

            isDisplaying = true;
            timer = 0f;
        }

        private void HideNotification()
        {
            if (notificationCanvas == null) return;

            notificationCanvas.SetActive(false);

            if (pauseGameDuringDisplay)
                Time.timeScale = previousTimeScale;

            isDisplaying = false;
        }
    }
}
