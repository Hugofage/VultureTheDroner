using UnityEngine;

public class StrictGridCameraMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 10f;
    [Range(0f, 0.5f)] public float screenEdgeThreshold = 0.4f;
    public float positionTolerance = 0.05f;
    public float smoothing = 0.1f;

    [Header("Movement Boundaries")]
    public float minX = -15f;
    public float maxX = 15f;
    public float minY = -10f;
    public float maxY = 10f;

    private Vector3 targetPosition;
    private Vector3 velocity;
    private bool movingX; // True when moving on X axis, false when moving on Y

    void Start()
    {
        targetPosition = transform.position;
        movingX = Mathf.Abs(transform.position.x) > positionTolerance;
    }

    void Update()
    {
        Vector3 mousePos = Camera.main.ScreenToViewportPoint(Input.mousePosition);
        Vector2 inputDir = Vector2.zero;

        // Calculate if mouse is in any movement zone
        if (mousePos.x > 0.5f + screenEdgeThreshold) inputDir.x = 1f;
        else if (mousePos.x < 0.5f - screenEdgeThreshold) inputDir.x = -1f;
        
        if (mousePos.y > 0.5f + screenEdgeThreshold) inputDir.y = 1f;
        else if (mousePos.y < 0.5f - screenEdgeThreshold) inputDir.y = -1f;

        // Determine which axis has priority
        float currentX = transform.position.x;
        float currentY = transform.position.y;

        // If Y is at 0 (with tolerance), allow X movement
        if (Mathf.Abs(currentY) <= positionTolerance)
        {
            if (inputDir.x != 0)
            {
                targetPosition.x += inputDir.x * moveSpeed * Time.deltaTime;
                targetPosition.x = Mathf.Clamp(targetPosition.x, minX, maxX);
                targetPosition.y = 0; // Keep Y locked at 0 during X movement
                movingX = true;
            }
        }

        // If X is at 0 (with tolerance), allow Y movement
        if (Mathf.Abs(currentX) <= positionTolerance)
        {
            if (inputDir.y != 0)
            {
                targetPosition.y += inputDir.y * moveSpeed * Time.deltaTime;
                targetPosition.y = Mathf.Clamp(targetPosition.y, minY, maxY);
                targetPosition.x = 0; // Keep X locked at 0 during Y movement
                movingX = false;
            }
        }

        // Apply movement
        transform.position = Vector3.SmoothDamp(
            transform.position,
            targetPosition,
            ref velocity,
            smoothing
        );
    }

    void OnDrawGizmos()
    {
        // Draw center lines
        Gizmos.color = Color.white;
        Gizmos.DrawLine(new Vector3(minX, 0, 0), new Vector3(maxX, 0, 0));
        Gizmos.DrawLine(new Vector3(0, minY, 0), new Vector3(0, maxY, 0));
        
        // Draw movement boundaries
        Gizmos.color = Color.yellow;
        Vector3 center = new Vector3(
            Mathf.Lerp(minX, maxX, 0.5f),
            Mathf.Lerp(minY, maxY, 0.5f),
            transform.position.z
        );
        Vector3 size = new Vector3(maxX - minX, maxY - minY, 0.1f);
        Gizmos.DrawWireCube(center, size);

        // Draw mouse activation zones
        if (Camera.main != null)
        {
            Gizmos.color = new Color(1, 0, 0, 0.15f);
            float screenHeight = 2f * Camera.main.orthographicSize;
            float screenWidth = screenHeight * Camera.main.aspect;
            
            // Left/right zones
            Gizmos.DrawCube(
                new Vector3(-screenWidth * 0.5f * screenEdgeThreshold, 0, 0),
                new Vector3(screenWidth * screenEdgeThreshold, screenHeight, 0.1f)
            );
            Gizmos.DrawCube(
                new Vector3(screenWidth * 0.5f * screenEdgeThreshold, 0, 0),
                new Vector3(screenWidth * screenEdgeThreshold, screenHeight, 0.1f)
            );

            // Top/bottom zones
            Gizmos.DrawCube(
                new Vector3(0, -screenHeight * 0.5f * screenEdgeThreshold, 0),
                new Vector3(screenWidth, screenHeight * screenEdgeThreshold, 0.1f)
            );
            Gizmos.DrawCube(
                new Vector3(0, screenHeight * 0.5f * screenEdgeThreshold, 0),
                new Vector3(screenWidth, screenHeight * screenEdgeThreshold, 0.1f)
            );
        }
    }
}
