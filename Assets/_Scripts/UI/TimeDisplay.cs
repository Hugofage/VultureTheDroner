using UnityEngine;
using UnityEngine.UI;
using DRONER.Managers;

public class TimeDisplay : MonoBehaviour
{
    public Text timeText;

    private void OnEnable()
    {
        if (TimeManager.Instance != null)
            TimeManager.Instance.OnMinuteChanged += UpdateDisplay;
    }

    private void OnDisable()
    {
        if (TimeManager.Instance != null)
            TimeManager.Instance.OnMinuteChanged -= UpdateDisplay;
    }

    private void UpdateDisplay()
    {
        if (TimeManager.Instance == null || timeText == null) return;

        float seconds = TimeManager.Instance.currentSeconds;
        int displayMinutes = Mathf.FloorToInt(seconds / 60);
        int displaySeconds = Mathf.FloorToInt(seconds % 60);

        timeText.text = string.Format("{0:00}:{1:00}", displayMinutes, displaySeconds);
    }
}
