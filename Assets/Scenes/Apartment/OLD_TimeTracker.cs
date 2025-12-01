using UnityEngine;
using System; // Required for Action

public class OLD_TimeTracker : MonoBehaviour
{
    // Event triggered when 8 minutes pass
    public event Action OnDayPassed;
    
    private float startTime;
    private float dayDuration = 480f; // 8 minutes in seconds
    public float currentTime;

    void Start()
    {
        // Record the time when the scene is loaded
        startTime = Time.time;
        currentTime = startTime;
    }

    void Update()
    {
        // Update the current time based on the elapsed time since the scene was loaded
        currentTime = Time.time - startTime;

        // Check if 8 minutes have passed
        if (currentTime >= dayDuration)
        {
            startTime = Time.time; // Reset the timer
            OnDayPassed?.Invoke(); // Notify subscribers
        }
    }

    // Method to get the current time
    public float GetCurrentTime()
    {
        return currentTime;
    }

    // Method to override the current time
    public void OverrideCurrentTime(float newTime)
    {
        currentTime = newTime;
    }
}
