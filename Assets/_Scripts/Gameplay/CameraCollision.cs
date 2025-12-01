using UnityEngine;

public class CameraCollision : MonoBehaviour
{
    public Transform target;               // The object camera follows
    public float defaultDistance = 3f;     // Normal distance behind the target
    public float cameraRadius = 0.3f;      // Thickness of collision check
    public LayerMask collisionLayers;      // Which layers block the camera
    public float smoothSpeed = 10f;        // How smoothly the camera follows

    private float currentDistance;

    void Start()
    {
        currentDistance = defaultDistance;
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 desiredPosition = target.position - target.forward * defaultDistance;

        // Check for wall between target and camera
        if (Physics.SphereCast(
            target.position,
            cameraRadius,
            -target.forward,
            out RaycastHit hit,
            defaultDistance,
            collisionLayers))
        {
            // Move camera to the hit point (slightly in front of it)
            currentDistance = hit.distance - 0.05f;
        }
        else
        {
            currentDistance = defaultDistance;
        }

        // Smoothly move camera
        Vector3 newPos = target.position - target.forward * currentDistance;
        transform.position = Vector3.Lerp(transform.position, newPos, Time.deltaTime * smoothSpeed);

        // Look at target
        transform.LookAt(target);
    }
}
