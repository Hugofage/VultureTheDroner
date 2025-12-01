using UnityEngine;
using UnityEngine.Events;

public class WindowOpenerTrigger : MonoBehaviour
{
    [Header("Target")]
    public D90WindowController targetWindowController;
    
    [Header("Trigger Settings")]
    [Tooltip("If true, will only trigger once")]
    public bool oneTimeUse = false;
    public float clickDelay = 0.2f;
    
    [Header("Events")]
    public UnityEvent onWindowOpened;
    public UnityEvent onWindowClosed;
    
    // State tracking
    private bool hasBeenUsed = false;
    private float lastClickTime = -10f;
    
    void OnMouseDown()
    {
        // Ignore if one-time use and already used
        if (oneTimeUse && hasBeenUsed)
            return;
            
        // Prevent rapid clicking
        if (Time.time - lastClickTime < clickDelay)
            return;
            
        lastClickTime = Time.time;
        
        // Open window if controller exists
        if (targetWindowController != null)
        {
            targetWindowController.OpenWindow();
            
            // Mark as used if one-time use
            if (oneTimeUse)
                hasBeenUsed = true;
                
            // Invoke event
            onWindowOpened?.Invoke();
        }
        else
        {
            Debug.LogError("No window controller assigned to WindowOpenerTrigger on " + gameObject.name, this);
        }
    }
    
    /// <summary>
    /// Reset the used state (can be called from other scripts)
    /// </summary>
    public void ResetUsedState()
    {
        hasBeenUsed = false;
    }
    
    /// <summary>
    /// Manually trigger window opening
    /// </summary>
    public void TriggerOpenWindow()
    {
        if (targetWindowController != null)
        {
            targetWindowController.OpenWindow();
            onWindowOpened?.Invoke();
        }
    }
    
    /// <summary>
    /// Manually trigger window closing
    /// </summary>
    public void TriggerCloseWindow()
    {
        if (targetWindowController != null)
        {
            targetWindowController.CloseWindow();
            onWindowClosed?.Invoke();
        }
    }
}
