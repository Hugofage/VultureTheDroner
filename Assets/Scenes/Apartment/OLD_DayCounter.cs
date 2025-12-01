using UnityEngine;
using UnityEngine.UI;

public class OLD_DayCounter : MonoBehaviour
{
    [SerializeField] private OLD_TimeTracker timeTracker;
    [SerializeField] private GameObject dayCanvas;
    [SerializeField] private Text dayText;
    
    public int currentDay = 0;
    private float canvasTimer = 0f;
    private bool isCanvasActive = false;

    void OnEnable()
    {
        if (timeTracker != null)
            timeTracker.OnDayPassed += IncrementDay;
    }

    void OnDisable()
    {
        if (timeTracker != null)
            timeTracker.OnDayPassed -= IncrementDay;
    }

    void Update()
    {
        if (isCanvasActive)
        {
            canvasTimer += Time.unscaledDeltaTime;
            
            if (canvasTimer >= 13f)
            {
                HideCanvas();
            }
        }
    }

    private void IncrementDay()
    {
        currentDay++;
        ShowCanvas();
        Debug.Log($"New day: Day {currentDay}");
    }

    private void ShowCanvas()
    {
        dayCanvas.SetActive(true);
        UpdateDayText();
        if (timeTracker != null)
            timeTracker.enabled = false; // Pause TimeTracker
        isCanvasActive = true;
        canvasTimer = 0f;
    }

    private void HideCanvas()
    {
        dayCanvas.SetActive(false);
        if (timeTracker != null)
            timeTracker.enabled = true; // Resume TimeTracker
        isCanvasActive = false;
    }

    private void UpdateDayText()
    {
        dayText.text = $"Days Passed: {currentDay}";
    }
}
