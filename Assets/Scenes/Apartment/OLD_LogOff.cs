using UnityEngine;

public class OLD_LogOff : MonoBehaviour
{
    public Camera mainCamera;
    public Vector3 targetPosition;
    public Vector3 targetRotationEuler;
    public float moveSpeed = 5f;
    private bool isMoving = false;
    private Vector3 startPosition;
    private Quaternion startRotation;
    private Quaternion targetRotation;
    private float journeyProgress = 0f;

    private MonoBehaviour gridScript; // Changed to generic MonoBehaviour reference

    void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null)
        {
            Debug.LogError("Main Camera not assigned and no Camera.main found!");
            return;
        }

        // Try to find the grid script component - using GetComponent without specifying type
        gridScript = mainCamera.GetComponent("StrictGridCameraMovement") as MonoBehaviour;
        targetRotation = Quaternion.Euler(targetRotationEuler);
    }

    // Public method to be called by the button
    public void MoveCamera()
    {
        if (!isMoving)
        {
            // Enable the grid movement script
            if (gridScript != null)
                gridScript.enabled = true;

            startPosition = mainCamera.transform.position;
            startRotation = mainCamera.transform.rotation;
            targetRotation = Quaternion.Euler(targetRotationEuler);
            isMoving = true;
        }
    }

    void Update()
    {
        if (isMoving)
        {
            journeyProgress += Time.deltaTime * moveSpeed;

            mainCamera.transform.position = Vector3.Lerp(startPosition, targetPosition, journeyProgress);
            mainCamera.transform.rotation = Quaternion.Slerp(startRotation, targetRotation, journeyProgress);

            if (journeyProgress >= 1f)
            {
                isMoving = false;
                journeyProgress = 0f;

                // Optionally keep the grid movement script enabled
                // gridScript.enabled = true; // Uncomment if you want to keep it enabled after moving
            }
        }
    }
}
