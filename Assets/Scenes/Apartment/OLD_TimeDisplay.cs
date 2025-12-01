using UnityEngine;
using UnityEngine.UI; // Required for UI Text

public class OLD_TimeDisplay : MonoBehaviour
{
    [SerializeField] private OLD_TimeTracker timeTracker; // Reference to TimeTracker
    [SerializeField] private Text timeText; // Assign in Inspector (or use TextMeshPro)

    void Update()
    {
        if (timeTracker == null || timeText == null)
            return;
            
        // Get raw seconds from TimeTracker
        float totalSeconds = timeTracker.GetCurrentTime();
        
        // Convert to minutes and seconds
        int minutes = Mathf.FloorToInt(totalSeconds / 60f);
        int seconds = Mathf.FloorToInt(totalSeconds % 60f);
        
        // Update the UI Text (format as MM:SS)
        timeText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
        
        // For HH:MM format (uncomment if needed):
        // int hours = minutes / 60;
        // minutes = minutes % 60;
        // timeText.text = string.Format("{0:00}:{1:00}", hours, minutes);
    }
}
