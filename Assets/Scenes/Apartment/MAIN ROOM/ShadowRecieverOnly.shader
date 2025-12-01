using UnityEngine;

public class CameraMoveOnClick : MonoBehaviour
{
    public Camera mainCamera;                 // Reference to the main camera
    public Transform targetPosition;          // The new camera position and rotation
    public float moveSpeed = 2f;              // Speed of the camera movement
    public bool moveOnClick = true;           // To prevent repeated movement

    private bool isMoving = false;

    private Vector3 startPosition;
    private Quaternion startRotation;
    private float journeyProgress = 0f;

    void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (targetPosition == null)
            Debug.LogWarning("No target position assigned to CameraMoveOnClick.");
    }

    void OnMouseDown()
    {
        if (moveOnClick && !isMoving)
        {
            startPosition = mainCamera.transform.position;
            startRotation = mainCamera.transform.rotation;
            isMoving = true;
        }
    }

    void Update()
    {
        if (isMoving && targetPosition != null)
        {
            journeyProgress += Time.deltaTime * moveSpeed;

            mainCamera.transform.position = Vector3.Lerp(startPosition, targetPosition.position, journeyProgress);
            mainCamera.transform.rotation = Quaternion.Slerp(startRotation, targetPosition.rotation, journeyProgress);

            if (journeyProgress >= 1f)
            {
                isMoving = false;
                journeyProgress = 0f;
            }
        }
    }
}
