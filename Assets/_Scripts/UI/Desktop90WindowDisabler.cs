using UnityEngine;
using UnityEngine.UI;
using float_oat.Desktop90;

public class Desktop90WindowDisabler : MonoBehaviour
{
    public GameObject targetWindow; // Reference to the window you want to disable
    public Button disableButton; // Reference to the button that will disable the window
    
    [Header("Camera Control")]
    public bool moveCamera = false;
    public Transform cameraTarget;
    public float cameraMoveSpeed = 2.0f;
    [Tooltip("Specify exact camera position and rotation if not using a transform")]
    public bool useCustomCameraPosition = false;
    public Vector3 cameraPosition;
    public Vector3 cameraRotation;

    private WindowController windowController;
    private Camera mainCamera;
    private Vector3 originalCameraPosition;
    private Quaternion originalCameraRotation;
    private bool isCameraMoving = false;
    private bool isMovingBack = false;
    private bool pendingWindowClose = false;

    void Start()
    {
        // Get the main camera
        mainCamera = Camera.main;
        
        // Store original camera transform
        if (mainCamera != null)
        {
            originalCameraPosition = mainCamera.transform.position;
            originalCameraRotation = mainCamera.transform.rotation;
        }
        
        // Get the WindowController component
        if (targetWindow != null)
        {
            windowController = targetWindow.GetComponent<WindowController>();
            
            if (windowController == null)
            {
                Debug.LogWarning("Target window doesn't have a WindowController component! This script is designed for Desktop90_UI windows.", this);
            }
        }

        // Add listener to the button
        if (disableButton != null)
        {
            disableButton.onClick.AddListener(DisableWindow);
        }
    }
    
    void Update()
    {
        // Handle camera movement if requested
        if (isCameraMoving && mainCamera != null)
        {
            Vector3 targetPosition;
            Quaternion targetRotation;
            
            if (isMovingBack)
            {
                targetPosition = originalCameraPosition;
                targetRotation = originalCameraRotation;
            }
            else if (useCustomCameraPosition)
            {
                // Move to specified position and rotation
                targetPosition = cameraPosition;
                targetRotation = Quaternion.Euler(cameraRotation);
            }
            else if (cameraTarget != null)
            {
                // Move to target transform
                targetPosition = cameraTarget.position;
                targetRotation = cameraTarget.rotation;
            }
            else
            {
                // No valid target, stop moving
                isCameraMoving = false;
                return;
            }
            
            // Move camera towards target
            mainCamera.transform.position = Vector3.Lerp(
                mainCamera.transform.position, 
                targetPosition, 
                cameraMoveSpeed * Time.deltaTime
            );
            
            mainCamera.transform.rotation = Quaternion.Slerp(
                mainCamera.transform.rotation,
                targetRotation,
                cameraMoveSpeed * Time.deltaTime
            );
            
            // Check if close enough to stop moving
            if (Vector3.Distance(mainCamera.transform.position, targetPosition) < 0.01f)
            {
                isCameraMoving = false;
                
                // If we were moving back, we're done
                if (isMovingBack)
                {
                    isMovingBack = false;
                }
                
                // If we're done moving and have a pending window close, close it now
                if (pendingWindowClose)
                {
                    CloseWindowInternal();
                    pendingWindowClose = false;
                }
            }
        }
    }

    public void DisableWindow()
    {
        // If moving the camera, first move to original position
        if (moveCamera && mainCamera != null)
        {
            isMovingBack = true;
            isCameraMoving = true;
            pendingWindowClose = true;
        }
        else
        {
            // If not moving the camera, close the window right away
            CloseWindowInternal();
        }
    }
    
    private void CloseWindowInternal()
    {
        if (windowController != null)
        {
            // Use the WindowController's Close method
            windowController.Close();
            Debug.Log("Window closed using WindowController.");
        }
        else if (targetWindow != null)
        {
            // Fallback to directly disabling the GameObject
            targetWindow.SetActive(false);
            Debug.Log("Window disabled directly (no WindowController found).");
        }
        else
        {
            Debug.LogWarning("No target window assigned!", this);
        }
    }

    public void EnableWindow()
    {
        // Store camera position before moving
        if (moveCamera && mainCamera != null)
        {
            originalCameraPosition = mainCamera.transform.position;
            originalCameraRotation = mainCamera.transform.rotation;
            
            // Start moving camera right away (before opening window)
            isMovingBack = false;
            isCameraMoving = true;
        }
        
        // Open the window
        if (windowController != null)
        {
            // Use the WindowController's Open method
            windowController.Open();
            Debug.Log("Window opened using WindowController.");
        }
        else if (targetWindow != null)
        {
            // Fallback to directly enabling the GameObject
            targetWindow.SetActive(true);
            Debug.Log("Window enabled directly (no WindowController found).");
        }
        else
        {
            Debug.LogWarning("No target window assigned!", this);
        }
    }

    public void ToggleWindow()
    {
        if (targetWindow != null && targetWindow.activeSelf)
        {
            DisableWindow();
        }
        else
        {
            EnableWindow();
        }
    }
}
