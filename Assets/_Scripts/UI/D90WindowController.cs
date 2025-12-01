using UnityEngine;
using float_oat.Desktop90;

public class D90WindowController : MonoBehaviour
{
    [Header("Target Window")]
    public GameObject targetWindow;
    
    [Header("Camera Control")]
    public bool moveCameraOnOpen = false;
    public bool moveCameraOnClose = false;
    public Transform cameraTarget;
    public bool useCustomCameraPosition = false;
    public Vector3 customCameraPosition;
    public Vector3 customCameraRotation;
    public float cameraMoveSpeed = 5f;
    
    [Header("Debug")]
    public bool logDebugMessages = true;
    
    // State tracking
    private bool isWindowOpen = false;
    private bool isProcessingAction = false;
    private Vector3 originalCameraPosition;
    private Quaternion originalCameraRotation;
    
    // Components
    private WindowController windowController;
    private Camera mainCamera;
    
    void Start()
    {
        // Find main camera
        mainCamera = Camera.main;
        if (mainCamera == null)
        {
            Debug.LogError("No main camera found in scene!", this);
        }
        
        // Store initial camera position
        if (mainCamera != null)
        {
            originalCameraPosition = mainCamera.transform.position;
            originalCameraRotation = mainCamera.transform.rotation;
        }
        
        // Get window controller
        if (targetWindow != null)
        {
            windowController = targetWindow.GetComponent<WindowController>();
            
            // Set initial state
            isWindowOpen = targetWindow.activeSelf;
            
            // Disable window initially
            if (isWindowOpen)
            {
                targetWindow.SetActive(false);
                isWindowOpen = false;
            }
        }
        else
        {
            Debug.LogError("No target window assigned!", this);
            enabled = false;
        }
    }
    
    /// <summary>
    /// Call this from UI buttons or object clicks to open the window
    /// </summary>
    public void OpenWindow()
    {
        if (isWindowOpen || isProcessingAction || targetWindow == null)
            return;
            
        isProcessingAction = true;
        
        // Save camera position
        if (mainCamera != null && moveCameraOnOpen)
        {
            originalCameraPosition = mainCamera.transform.position;
            originalCameraRotation = mainCamera.transform.rotation;
        }
        
        // First move camera if needed
        if (moveCameraOnOpen && mainCamera != null)
        {
            Vector3 targetPosition;
            Quaternion targetRotation;
            
            if (useCustomCameraPosition)
            {
                targetPosition = customCameraPosition;
                targetRotation = Quaternion.Euler(customCameraRotation);
            }
            else if (cameraTarget != null)
            {
                targetPosition = cameraTarget.position;
                targetRotation = cameraTarget.rotation;
            }
            else
            {
                targetPosition = mainCamera.transform.position;
                targetRotation = mainCamera.transform.rotation;
            }
            
            // Use a coroutine to smoothly move the camera
            StartCoroutine(MoveCameraCoroutine(targetPosition, targetRotation, true));
        }
        else
        {
            // Open window immediately
            OpenWindowImmediate();
        }
    }
    
    /// <summary>
    /// Call this from UI buttons to close the window
    /// </summary>
    public void CloseWindow()
    {
        if (!isWindowOpen || isProcessingAction || targetWindow == null)
            return;
            
        isProcessingAction = true;
        
        // First move camera if needed
        if (moveCameraOnClose && mainCamera != null)
        {
            // Use a coroutine to smoothly move the camera back
            StartCoroutine(MoveCameraCoroutine(originalCameraPosition, originalCameraRotation, false));
        }
        else
        {
            // Close window immediately
            CloseWindowImmediate();
        }
    }
    
    /// <summary>
    /// Toggle window state (open if closed, close if open)
    /// </summary>
    public void ToggleWindow()
    {
        if (isWindowOpen)
            CloseWindow();
        else
            OpenWindow();
    }
    
    // Internal methods
    
    private void OpenWindowImmediate()
    {
        if (windowController != null)
        {
            // First activate if needed
            if (!targetWindow.activeSelf)
            {
                targetWindow.SetActive(true);
            }
            
            // Then open with controller
            try
            {
                windowController.Open();
                if (logDebugMessages) Debug.Log("Window opened via WindowController: " + targetWindow.name);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"Error using WindowController.Open(): {ex.Message}", this);
            }
        }
        else
        {
            // Direct GameObject activation
            targetWindow.SetActive(true);
            if (logDebugMessages) Debug.Log("Window activated directly: " + targetWindow.name);
        }
        
        isWindowOpen = true;
        isProcessingAction = false;
    }
    
    private void CloseWindowImmediate()
    {
        if (windowController != null)
        {
            // Close with controller
            try
            {
                windowController.Close();
                if (logDebugMessages) Debug.Log("Window closed via WindowController: " + targetWindow.name);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"Error using WindowController.Close(): {ex.Message}", this);
                targetWindow.SetActive(false);
            }
        }
        else
        {
            // Direct GameObject deactivation
            targetWindow.SetActive(false);
            if (logDebugMessages) Debug.Log("Window deactivated directly: " + targetWindow.name);
        }
        
        isWindowOpen = false;
        isProcessingAction = false;
    }
    
    private System.Collections.IEnumerator MoveCameraCoroutine(Vector3 targetPosition, Quaternion targetRotation, bool openAfterMoving)
    {
        float startTime = Time.time;
        float journeyLength = Vector3.Distance(mainCamera.transform.position, targetPosition);
        float duration = journeyLength / cameraMoveSpeed;
        
        if (duration < 0.1f) duration = 0.1f; // Minimum duration
        
        Vector3 startPosition = mainCamera.transform.position;
        Quaternion startRotation = mainCamera.transform.rotation;
        
        float distanceThreshold = 0.01f;
        
        // Move camera over time
        while (Time.time - startTime < duration)
        {
            float t = (Time.time - startTime) / duration;
            
            // Smooth out the movement with easing
            float smoothT = Mathf.SmoothStep(0, 1, t);
            
            // Update position and rotation
            mainCamera.transform.position = Vector3.Lerp(startPosition, targetPosition, smoothT);
            mainCamera.transform.rotation = Quaternion.Slerp(startRotation, targetRotation, smoothT);
            
            // If we're close enough, break early
            if (Vector3.Distance(mainCamera.transform.position, targetPosition) < distanceThreshold)
                break;
                
            yield return null;
        }
        
        // Ensure final position is exact
        mainCamera.transform.position = targetPosition;
        mainCamera.transform.rotation = targetRotation;
        
        // Now open/close the window
        if (openAfterMoving)
            OpenWindowImmediate();
        else
            CloseWindowImmediate();
    }
}
